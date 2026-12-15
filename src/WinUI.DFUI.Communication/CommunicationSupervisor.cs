using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationSupervisorState { Created, Disabled, Starting, Running, Stopping, Stopped, Faulted, Reconnecting, Degraded }
public enum CommunicationSupervisorFailure { LeaseConflict, FactoryResolutionFailed, StartupFailed, SessionFailed, ScopeDisposeFailed, ControlFailed, ReconnectExhausted }
public enum CommunicationManagedSessionState { Created, Starting, Online, Draining, Backoff, Stopped, Faulted }
public sealed class CommunicationSupervisorException(CommunicationSupervisorFailure failure)
    : Exception($"Communication supervisor failed ({failure}).")
{ public CommunicationSupervisorFailure Failure { get; } = failure; }
public sealed record CommunicationManagedSessionSnapshot(string DeviceId, CommunicationSessionId Session,
    bool HasScope, bool HasLease, bool ScopeDisposalAttempted, CommunicationSessionSnapshot? Owner)
{
    public CommunicationCommandQueueSnapshot? Commands { get; init; }
    public CommunicationPollingSnapshot? Polling { get; init; }
    public CommunicationMessageInboxSnapshot? Messages { get; init; }
    public CommunicationPublishQueueSnapshot? Publishing { get; init; }
    public CommunicationManagedSessionState State { get; init; }
    public int RetriesUsed { get; init; }
    public CommunicationReconnectPlan? LastReconnectPlan { get; init; }
    public IReadOnlyList<CommunicationSessionFault> LastFaults { get; init; } = Array.Empty<CommunicationSessionFault>();
    public int RememberedOperations { get; init; }
    public int RememberedPublishedOperations { get; init; }
    public CommunicationDeviceRequirement Requirement { get; init; }
}
public sealed record CommunicationSupervisorSnapshot(CommunicationSupervisorState State, int ActiveStarts,
    int PeakConcurrentStarts, IReadOnlyList<CommunicationManagedSessionSnapshot> Devices,
    IReadOnlyList<CommunicationSupervisorFailure> Failures)
{
    public CommunicationCommandCapacitySnapshot? CommandCapacity { get; init; }
    public CommunicationSampleHubSnapshot? Samples { get; init; }
}

/// <summary>
/// Host-local required/optional-device supervision, configured polling, commands and message roles.
/// Startup has a separate bound; active read/write/publish IO participates in the borrowed shared IO budget.
/// Device IO dependencies must be scoped or session-owned; a child scope cannot retain arbitrary
/// root singleton SDK handles. Unknown resource release retains the scope and lease, never retries.
/// </summary>
public sealed class CommunicationSupervisor : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CommunicationResourceLeases _leases;
    private readonly TimeProvider _clock;
    private readonly ILoggerFactory _loggers;
    private readonly IReadOnlyDictionary<string, CommunicationSessionRegistration> _registrations;
    private readonly Entry[] _entries;
    private readonly IReadOnlyDictionary<string, Entry> _devices;
    private readonly CommunicationIoBudget _ioBudget;
    private readonly CommunicationCommandCapacity _commandCapacity;
    private readonly CommunicationSampleHub _sampleHub;
    private readonly CommunicationReconnectPolicy _reconnect;
    private readonly SemaphoreSlim _startSlots;
    // Wake notifications only; device state lives under _gate, never in a lossy channel.
    private readonly Channel<bool> _changed = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _stop = Signal();
    private readonly TaskCompletionSource _ready = Signal();
    private readonly TaskCompletionSource _completion = Signal();
    private readonly TaskCompletionSource _released = Signal();
    private readonly List<CommunicationSupervisorFailure> _failures = [];
    private readonly Lazy<Task> _cancel;
    private readonly Lazy<Task> _dispose;
    private Task? _worker;
    private CancellationTokenRegistration _startupCancellation;
    private CommunicationSupervisorState _state;
    private bool _started, _disposing;
    private int _activeStarts, _peakStarts;

    internal CommunicationSupervisor(CommunicationConfiguration configuration, IServiceScopeFactory scopeFactory,
        CommunicationResourceLeases leases, TimeProvider clock, ILoggerFactory loggers,
        IEnumerable<CommunicationSessionRegistration> registrations, CommunicationIoBudget ioBudget,
        CommunicationCommandCapacity commandCapacity, CommunicationSampleHub sampleHub)
    {
        _configuration = configuration; _scopeFactory = scopeFactory; _leases = leases; _clock = clock; _loggers = loggers;
        _registrations = registrations.ToDictionary(r => r.Capability.Id, StringComparer.Ordinal);
        _entries = configuration.Devices.Values.Select(d => new Entry(d, new(d.DeviceId, 1, Guid.NewGuid()),
            configuration.DevicePolicies.TryGetValue(d.DeviceId, out var policy) ? policy.Requirement : CommunicationDeviceRequirement.Required)).ToArray();
        _devices = _entries.ToDictionary(e => e.Definition.DeviceId, StringComparer.Ordinal); _ioBudget = ioBudget;
        _commandCapacity = commandCapacity;
        _sampleHub = sampleHub;
        _reconnect = new(configuration.Reconnect);
        _startSlots = new(configuration.MaximumConcurrentStarts, configuration.MaximumConcurrentStarts);
        _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        Observe(_ready.Task); Observe(_completion.Task); Observe(_released.Task);
    }

    public Task Ready => _ready.Task;
    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    public Task ResourcesReleased => _released.Task;

    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSessionId session, CommunicationSampleSubscriptionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (!_configuration.EnablePolling) return new(CommunicationSampleSubscriptionAdmission.PollingDisabled, null);
            if (!_devices.TryGetValue(session.DeviceId, out var entry) || entry.Identity != session)
                return new(CommunicationSampleSubscriptionAdmission.WrongSession, null);
            if (!_configuration.Polling.ContainsKey(session.DeviceId)) return new(CommunicationSampleSubscriptionAdmission.NotSupported, null);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry)) return new(CommunicationSampleSubscriptionAdmission.NotReady, null);
            return entry.Owner?.TrySubscribe(options) ?? new(CommunicationSampleSubscriptionAdmission.NotReady, null);
        }
    }

    public Task<CommunicationMessageReadResult> ReadMessagesAsync(CommunicationSessionId session,
        int maximumMessages = 128, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted || !_configuration.EnableMessages ||
                !_devices.TryGetValue(session.DeviceId, out var entry) || entry.Identity != session ||
                !_configuration.Messages.ContainsKey(session.DeviceId) ||
                !_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry) || entry.Owner is null)
                throw new InvalidOperationException("A message receiver is not ready for this session.");
            return entry.Owner.ReadMessagesAsync(maximumMessages, cancellationToken);
        }
    }

    public CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.Stopping);
            if (!_configuration.EnableWrites) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WritesDisabled);
            if (!_devices.TryGetValue(request.Session.DeviceId, out var entry) || entry.Identity != request.Session)
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WrongSession);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry)) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            if (entry.Operations.Contains(request.OperationId) || entry.PublishOperations.Contains(request.OperationId))
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.DuplicateOperation);
            if (entry.Operations.Count == _configuration.CommandQueue.MaximumRememberedOperations)
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.DeduplicationCapacityReached);
            OperationHistory.ReserveNext(entry.Operations, _configuration.CommandQueue.MaximumRememberedOperations);
            var submission = entry.Owner?.TryEnqueue(request, cancellationToken) ?? CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            if (submission.Admission == CommunicationCommandAdmission.Accepted) entry.Operations.Add(request.OperationId);
            return submission;
        }
    }

    public CommunicationPublishSubmission TryPublish(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.Stopping);
            if (!_configuration.EnablePublishing)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.PublishingDisabled);
            if (!_devices.TryGetValue(request.Session.DeviceId, out var entry) || entry.Identity != request.Session)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.WrongSession);
            if (!_configuration.Publishers.ContainsKey(request.Session.DeviceId))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotSupported);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
            if (entry.Operations.Contains(request.OperationId) || entry.PublishOperations.Contains(request.OperationId))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.DuplicateOperation);
            if (entry.PublishOperations.Count == _configuration.Publishers[request.Session.DeviceId].Options.MaximumRememberedOperations)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.DeduplicationCapacityReached);
            OperationHistory.ReserveNext(entry.PublishOperations, _configuration.Publishers[request.Session.DeviceId].Options.MaximumRememberedOperations);
            var submission = entry.Owner?.TryPublish(request, cancellationToken)
                ?? CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
            if (submission.Admission == CommunicationPublishAdmission.Accepted)
                entry.PublishOperations.Add(request.OperationId);
            return submission;
        }
    }

    public CommunicationSupervisorSnapshot GetSnapshot()
    {
        Entry[] entries; CommunicationSupervisorState state; int active, peak;
        CommunicationSupervisorFailure[] failures;
        lock (_gate) { entries = _entries.ToArray(); state = _state; active = _activeStarts; peak = _peakStarts; failures = _failures.ToArray(); }
        var devices = entries.Select(e =>
        {
            CommunicationSessionOwner? owner; CommunicationSessionId identity; bool scope, lease, attempted;
            CommunicationManagedSessionState phase; int retries, operations, publishedOperations; CommunicationReconnectPlan? plan; IReadOnlyList<CommunicationSessionFault> faults;
            lock (_gate)
            {
                owner = e.Owner; identity = e.Identity; scope = e.Scope.HasValue; lease = e.Leases.Count != 0; attempted = e.ScopeDisposalAttempted;
                phase = e.State; retries = e.RetriesUsed; plan = e.LastReconnectPlan; faults = e.LastFaults;
                operations = e.Operations.Count;
                publishedOperations = e.PublishOperations.Count;
            }
            return new CommunicationManagedSessionSnapshot(e.Definition.DeviceId, identity, scope, lease, attempted, owner?.GetSnapshot())
            { Commands = owner?.GetCommandSnapshot(), Polling = owner?.GetPollingSnapshot(), Messages = owner?.GetMessageSnapshot(), Publishing = owner?.GetPublishSnapshot(), State = phase, RetriesUsed = retries, LastReconnectPlan = plan, LastFaults = faults, RememberedOperations = operations, RememberedPublishedOperations = publishedOperations, Requirement = e.Requirement };
        }).ToArray();
        return new(state, active, peak, Array.AsReadOnly(devices), Array.AsReadOnly(failures))
        { CommandCapacity = _commandCapacity.GetSnapshot(), Samples = _sampleHub.GetSnapshot() };
    }

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposing || _stop.Task.IsCompleted) throw new InvalidOperationException("A stopped communication supervisor cannot restart.");
            if (_started) return Task.CompletedTask;
            _started = true;
            if (!_configuration.EnableConnections) { _state = CommunicationSupervisorState.Disabled; _ready.TrySetResult(); return Task.CompletedTask; }
            _state = CommunicationSupervisorState.Starting;
            _startupCancellation = cancellationToken.UnsafeRegister(static state => ((CommunicationSupervisor)state!).RequestStop(true), this);
            _worker = Task.Run(RunObservedAsync); Observe(_worker);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    { RequestStop(); return Completion.WaitAsync(cancellationToken); }
    public ValueTask DisposeAsync() => new(_dispose.Value);

    private void RequestStop(bool startupOnly = false)
    {
        CommunicationSessionOwner[] owners; bool noWorker;
        lock (_gate)
        {
            if (startupOnly && _ready.Task.IsCompletedSuccessfully) return;
            if (_stop.Task.IsCompleted) return;
            _stop.TrySetResult(); _ready.TrySetCanceled();
            noWorker = _worker is null;
            if (!_completion.Task.IsCompleted) _state = CommunicationSupervisorState.Stopping;
            owners = _entries.Where(e => e.Owner is not null).Select(e => e.Owner!).ToArray();
            _changed.Writer.TryWrite(true);
        }
        _ = _cancel.Value; // Retained and observed by the actual worker.
        foreach (var owner in owners) _ = owner.StopAsync(); // Same owner-owned completion, observed by its pump.
        if (noWorker)
        {
            lock (_gate) _state = CommunicationSupervisorState.Stopped;
            _released.TrySetResult(); _completion.TrySetResult();
        }
    }

    private async Task CancelAsync()
    {
        try { await _lifetime.CancelAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
    }

    private static bool IsOnline(Entry entry) => entry.State == CommunicationManagedSessionState.Online &&
        entry.Owner is { } owner && owner.Ready.IsCompletedSuccessfully && !owner.FailureObserved.IsCompleted && !owner.Completion.IsCompleted;
    private bool AllRequiredOnline() => _entries.All(e => e.Requirement == CommunicationDeviceRequirement.Optional || IsOnline(e));
    private CommunicationSupervisorState OnlineState() => !AllRequiredOnline() ? CommunicationSupervisorState.Reconnecting :
        _entries.All(IsOnline) ? CommunicationSupervisorState.Running : CommunicationSupervisorState.Degraded;

    private void SetState(Entry entry, CommunicationManagedSessionState state)
    {
        lock (_gate)
        {
            entry.State = state;
            if (!_stop.Task.IsCompleted && _ready.Task.IsCompletedSuccessfully)
                _state = OnlineState();
            _changed.Writer.TryWrite(true);
        }
    }

    private async Task RunObservedAsync()
    {
        Task[] devices = [];
        try
        {
            // One fixed asynchronous loop per configured device. Only admitted attempts may
            // construct a scope/factory; the shared startup slots bound real handshakes.
            Task predecessor = Task.CompletedTask;
            devices = _entries.OrderBy(e => e.Requirement).Select(entry =>
            {
                var admitted = Signal(); var previous = predecessor; predecessor = admitted.Task;
                return Task.Run(() => RunDeviceAsync(entry, previous, admitted));
            }).ToArray();
            while (!_stop.Task.IsCompleted)
            {
                var becameReady = false;
                lock (_gate)
                    if (!_stop.Task.IsCompleted && _failures.Count == 0 && AllRequiredOnline())
                    { _state = OnlineState(); becameReady = _ready.TrySetResult(); }
                if (becameReady) _startupCancellation.Dispose();
                await _changed.Reader.ReadAsync().ConfigureAwait(false);
            }
        }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); }
        finally
        {
            RequestStop();
            try { await Task.WhenAll(devices).ConfigureAwait(false); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
            await _cancel.Value.ConfigureAwait(false);
            _startupCancellation.Dispose();
            CommunicationSupervisorFailure? failure; bool released;
            lock (_gate)
            {
                failure = _failures.Count == 0 ? null : _failures[0];
                released = _entries.All(e => e.Scope is null && e.Leases.Count == 0 &&
                    (e.Owner is null || e.Owner.ResourcesReleased.IsCompletedSuccessfully));
                foreach (var entry in _entries)
                    entry.State = entry.Scope is null && entry.Leases.Count == 0 &&
                        (entry.Owner is null || entry.Owner.ResourcesReleased.IsCompletedSuccessfully)
                        ? CommunicationManagedSessionState.Stopped : CommunicationManagedSessionState.Faulted;
                if (!released && failure is null)
                { failure = CommunicationSupervisorFailure.ControlFailed; _failures.Add(failure.Value); }
                _state = failure is null && released ? CommunicationSupervisorState.Stopped : CommunicationSupervisorState.Faulted;
            }
            if (released) _released.TrySetResult();
            else _released.TrySetException(new CommunicationSupervisorException(failure ?? CommunicationSupervisorFailure.ControlFailed));
            if (failure is { } reason) _completion.TrySetException(new CommunicationSupervisorException(reason));
            else _completion.TrySetResult();
        }
        await _completion.Task.ConfigureAwait(false);
    }

    private async Task RunDeviceAsync(Entry entry, Task predecessor, TaskCompletionSource initialQueued)
    {
        var first = true;
        while (first || !_stop.Task.IsCompleted)
        {
            CommunicationSessionOwner? owner = null;
            var slot = false; var cleanupAttempted = false; var released = false;
            try
            {
                if (first)
                {
                    // Preserve configuration-order initial admission even if ThreadPool starts
                    // the fixed device tasks out of order. Signal successors once queued, not
                    // once opened, so independent handshakes can still use all startup slots.
                    await predecessor.ConfigureAwait(false);
                    Task waiting;
                    try { waiting = _startSlots.WaitAsync(_lifetime.Token); }
                    finally { first = false; initialQueued.TrySetResult(); }
                    await waiting.ConfigureAwait(false);
                }
                else await _startSlots.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                slot = true;
                lock (_gate) { _activeStarts++; _peakStarts = Math.Max(_peakStarts, _activeStarts); }
                if (_stop.Task.IsCompleted) return;
                SetState(entry, CommunicationManagedSessionState.Starting);
                if (!_leases.TryAcquireAll(entry.Definition.Resources, entry.Identity, out var leases))
                { Fail(CommunicationSupervisorFailure.LeaseConflict); RequestStop(); return; }
                lock (_gate) entry.Leases = leases;
                var scope = _scopeFactory.CreateAsyncScope();
                lock (_gate) { entry.Scope = scope; entry.ScopeDisposalAttempted = false; }
                ICommunicationSessionFactory factory;
                try { factory = (ICommunicationSessionFactory)scope.ServiceProvider.GetRequiredService(_registrations[entry.Definition.CapabilityId].FactoryType); }
                catch { Fail(CommunicationSupervisorFailure.FactoryResolutionFailed); RequestStop(); return; }
                if (_stop.Task.IsCompleted) return;
                var commands = _configuration.EnableWrites ? new CommunicationCommandExecution(_ioBudget, _configuration.CommandQueue,
                    _registrations[entry.Definition.CapabilityId].CommandIoKind, _commandCapacity) : null;
                var pollingExecution = _configuration.EnablePolling && _configuration.Polling.TryGetValue(entry.Definition.DeviceId, out var polling)
                    ? new CommunicationPollingExecution(polling.Plan, _ioBudget, _sampleHub, polling.Options,
                        _registrations[entry.Definition.CapabilityId].ReadIoKind) : null;
                var messageExecution = _configuration.EnableMessages && _configuration.Messages.TryGetValue(entry.Definition.DeviceId, out var message)
                    ? new CommunicationMessageExecution(message.InboxOptions) : null;
                var publishExecution = _configuration.EnablePublishing && _configuration.Publishers.TryGetValue(entry.Definition.DeviceId, out var publisher)
                    ? new CommunicationPublishExecution(_ioBudget, publisher.Options, publisher.IoKind) : null;
                owner = messageExecution is not null || publishExecution is not null
                    ? CommunicationSessionOwner.CreateWithRoles(factory, entry.Definition, entry.Identity,
                        _configuration.SessionOptions, _clock, _loggers.CreateLogger<CommunicationSessionOwner>(),
                        commands, pollingExecution, messageExecution, publishExecution)
                    : new CommunicationSessionOwner(factory, entry.Definition, entry.Identity,
                        _configuration.SessionOptions, _clock, _loggers.CreateLogger<CommunicationSessionOwner>(),
                        commands, pollingExecution);
                Task starting;
                lock (_gate)
                {
                    // Publish and queue startup atomically with global Stop. StartAsync only
                    // schedules this library's fixed workers; no driver method executes inline.
                    entry.Owner = owner;
                    starting = _stop.Task.IsCompleted ? owner.StopAsync() : owner.StartAsync(_lifetime.Token);
                }
                try { await starting.ConfigureAwait(false); }
                catch (OperationCanceledException) when (_stop.Task.IsCompleted) { _ = owner.StopAsync(); }
                if (_stop.Task.IsCompleted) _ = owner.StopAsync();
                var online = false;
                try { await owner.Ready.ConfigureAwait(false); online = true; }
                catch { /* Readiness failure is classified below; it is never physical release. */ }
                if (online && !_stop.Task.IsCompleted)
                {
                    SetState(entry, CommunicationManagedSessionState.Online);
                    ReleaseStartSlot(); slot = false;
                    await Task.WhenAny(owner.Completion, owner.FailureObserved).ConfigureAwait(false);
                }
                SetState(entry, CommunicationManagedSessionState.Draining);
                // A terminal first fault rolls back siblings promptly. An eligible first fault
                // only defers that decision: final evidence can still contain a late denial.
                if (!_stop.Task.IsCompleted)
                {
                    var preliminary = _reconnect.Evaluate(owner.GetSnapshot().Faults, entry.RetriesUsed);
                    if (preliminary.Decision != CommunicationReconnectDecision.RetryEligible)
                    {
                        lock (_gate) entry.LastReconnectPlan = preliminary;
                        if (entry.Requirement == CommunicationDeviceRequirement.Required || owner.GetSnapshot().Faults.Any(CommunicationReconnectPolicy.IsUnsafeLifecycle))
                        { Fail(RetryFailure(preliminary)); RequestStop(); }
                    }
                }
                cleanupAttempted = true;
                released = await FinishAttemptAsync(entry, owner).ConfigureAwait(false);
            }
            catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token) { }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); }
            finally
            {
                // This fixed loop is the only owner of cleanup. No separate old pump can race
                // a replacement attempt and dispose its new scope/lease.
                if (!cleanupAttempted)
                {
                    if (owner is not null)
                    { _ = owner.StopAsync(); released = await FinishAttemptAsync(entry, owner).ConfigureAwait(false); }
                    else released = await ReleaseScopeAsync(entry).ConfigureAwait(false);
                }
                if (slot) ReleaseStartSlot();
            }
            if (!released || _stop.Task.IsCompleted || owner is null)
            { SetState(entry, released ? CommunicationManagedSessionState.Stopped : CommunicationManagedSessionState.Faulted); return; }
            var faults = owner.GetSnapshot().Faults;
            CommunicationReconnectPlan plan;
            try { plan = _reconnect.Evaluate(faults, entry.RetriesUsed, Random.Shared.NextDouble()); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return; }
            lock (_gate) { entry.LastFaults = faults; entry.LastReconnectPlan = plan; }
            if (plan.Decision != CommunicationReconnectDecision.RetryEligible)
            {
                if (entry.Requirement == CommunicationDeviceRequirement.Required) { Fail(RetryFailure(plan)); RequestStop(); }
                SetState(entry, CommunicationManagedSessionState.Faulted); return;
            }
            lock (_gate) entry.RetriesUsed = plan.RetryNumber;
            SetState(entry, CommunicationManagedSessionState.Backoff);
            try { await Task.Delay(plan.Delay, _clock, _lifetime.Token).ConfigureAwait(false); }
            catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token)
            { SetState(entry, CommunicationManagedSessionState.Stopped); return; }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return; }
            lock (_gate)
            {
                if (_stop.Task.IsCompleted) { entry.State = CommunicationManagedSessionState.Stopped; return; }
                entry.Identity = new(entry.Definition.DeviceId, checked(entry.Identity.Generation + 1), Guid.NewGuid());
                entry.Owner = null;
                entry.ScopeDisposalAttempted = false;
                entry.State = CommunicationManagedSessionState.Starting;
                _changed.Writer.TryWrite(true);
            }
        }
    }

    private static CommunicationSupervisorFailure RetryFailure(CommunicationReconnectPlan plan) =>
        plan.Decision == CommunicationReconnectDecision.RetryLimitReached ? CommunicationSupervisorFailure.ReconnectExhausted : CommunicationSupervisorFailure.SessionFailed;

    private void ReleaseStartSlot()
    { lock (_gate) _activeStarts--; _startSlots.Release(); }

    private async Task<bool> FinishAttemptAsync(Entry entry, CommunicationSessionOwner owner)
    {
        try { await owner.Completion.ConfigureAwait(false); }
        catch { /* Full sanitized evidence is retained on this owner, not inferred from this exception. */ }
        lock (_gate) entry.LastFaults = owner.GetSnapshot().Faults;
        if (entry.Requirement == CommunicationDeviceRequirement.Optional && owner.GetSnapshot().Faults.Any(CommunicationReconnectPolicy.IsUnsafeLifecycle))
        { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); }
        if (!owner.ResourcesReleased.IsCompletedSuccessfully)
        { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); return false; }
        try { await owner.DisposeAsync().ConfigureAwait(false); }
        catch (CommunicationSessionLifecycleException) { /* Error retained; actual release is independently confirmed. */ }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return false; }
        return await ReleaseScopeAsync(entry).ConfigureAwait(false);
    }

    private async Task<bool> ReleaseScopeAsync(Entry entry)
    {
        AsyncServiceScope? scope;
        lock (_gate)
        {
            if (entry.Owner is { } owner && (!owner.Completion.IsCompleted || !owner.ResourcesReleased.IsCompletedSuccessfully)) return false;
            if (entry.ScopeDisposalAttempted) return entry.Scope is null && entry.Leases.Count == 0;
            entry.ScopeDisposalAttempted = true; scope = entry.Scope;
        }
        try { if (scope is { } owned) await owned.DisposeAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSupervisorFailure.ScopeDisposeFailed); RequestStop(); return false; }
        IReadOnlyList<CommunicationResourceLease> leases;
        lock (_gate) { entry.Scope = null; leases = entry.Leases; entry.Leases = []; }
        foreach (var lease in leases) lease.Dispose();
        return true;
    }

    private void Fail(CommunicationSupervisorFailure failure)
    {
        lock (_gate)
        {
            _failures.Add(failure);
            _ready.TrySetException(new CommunicationSupervisorException(failure));
        }
    }

    private async Task DisposeCoreAsync()
    {
        lock (_gate) _disposing = true;
        try { await StopAsync().ConfigureAwait(false); }
        finally { _lifetime.Dispose(); _startSlots.Dispose(); }
    }

    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void Observe(Task task) => _ = task.ContinueWith(static t => { _ = t.Exception; }, CancellationToken.None,
        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    private sealed class Entry(CommunicationDeviceDefinition definition, CommunicationSessionId identity, CommunicationDeviceRequirement requirement)
    {
        public CommunicationDeviceDefinition Definition { get; } = definition;
        public CommunicationDeviceRequirement Requirement { get; } = requirement;
        public CommunicationSessionId Identity = identity;
        public AsyncServiceScope? Scope;
        public IReadOnlyList<CommunicationResourceLease> Leases = [];
        public CommunicationSessionOwner? Owner;
        public CommunicationManagedSessionState State;
        public int RetriesUsed;
        public CommunicationReconnectPlan? LastReconnectPlan;
        public IReadOnlyList<CommunicationSessionFault> LastFaults = Array.Empty<CommunicationSessionFault>();
        public readonly HashSet<Guid> Operations = [];
        public readonly HashSet<Guid> PublishOperations = [];
        public bool ScopeDisposalAttempted;
    }
}

internal sealed class CommunicationHostedService(CommunicationSupervisor supervisor) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => supervisor.StartAsync(cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken) => supervisor.StopAsync(cancellationToken);
}
