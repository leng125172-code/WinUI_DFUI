using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationSupervisorState { Created, Disabled, Starting, Running, Stopping, Stopped, Faulted }
public enum CommunicationSupervisorFailure { LeaseConflict, FactoryResolutionFailed, StartupFailed, SessionFailed, ScopeDisposeFailed, ControlFailed }
public sealed class CommunicationSupervisorException(CommunicationSupervisorFailure failure)
    : Exception($"Communication supervisor failed ({failure}).")
{ public CommunicationSupervisorFailure Failure { get; } = failure; }
public sealed record CommunicationManagedSessionSnapshot(string DeviceId, CommunicationSessionId Session,
    bool HasScope, bool HasLease, bool ScopeDisposalAttempted, CommunicationSessionSnapshot? Owner)
{
    public CommunicationCommandQueueSnapshot? Commands { get; init; }
    public CommunicationPollingSnapshot? Polling { get; init; }
}
public sealed record CommunicationSupervisorSnapshot(CommunicationSupervisorState State, int ActiveStarts,
    int PeakConcurrentStarts, IReadOnlyList<CommunicationManagedSessionSnapshot> Devices,
    IReadOnlyList<CommunicationSupervisorFailure> Failures)
{
    public CommunicationCommandCapacitySnapshot? CommandCapacity { get; init; }
    public CommunicationSampleHubSnapshot? Samples { get; init; }
}

/// <summary>
/// Host-local required-device supervision, configured polling and commands. Startup has a separate
/// bound; active read/write IO participates in the borrowed shared IO budget.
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
    private int _next, _activeStarts, _peakStarts;

    internal CommunicationSupervisor(CommunicationConfiguration configuration, IServiceScopeFactory scopeFactory,
        CommunicationResourceLeases leases, TimeProvider clock, ILoggerFactory loggers,
        IEnumerable<CommunicationSessionRegistration> registrations, CommunicationIoBudget ioBudget,
        CommunicationCommandCapacity commandCapacity, CommunicationSampleHub sampleHub)
    {
        _configuration = configuration; _scopeFactory = scopeFactory; _leases = leases; _clock = clock; _loggers = loggers;
        _registrations = registrations.ToDictionary(r => r.Capability.Id, StringComparer.Ordinal);
        _entries = configuration.Devices.Values.Select(d => new Entry(d, new(d.DeviceId, 1, Guid.NewGuid()))).ToArray();
        _devices = _entries.ToDictionary(e => e.Definition.DeviceId, StringComparer.Ordinal); _ioBudget = ioBudget;
        _commandCapacity = commandCapacity;
        _sampleHub = sampleHub;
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
            if (!_ready.Task.IsCompletedSuccessfully) return new(CommunicationSampleSubscriptionAdmission.NotReady, null);
            return entry.Owner?.TrySubscribe(options) ?? new(CommunicationSampleSubscriptionAdmission.NotReady, null);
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
            if (!_ready.Task.IsCompletedSuccessfully) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            return entry.Owner?.TryEnqueue(request, cancellationToken) ?? CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
        }
    }

    public CommunicationSupervisorSnapshot GetSnapshot()
    {
        Entry[] entries; CommunicationSupervisorState state; int active, peak;
        CommunicationSupervisorFailure[] failures;
        lock (_gate) { entries = _entries.ToArray(); state = _state; active = _activeStarts; peak = _peakStarts; failures = _failures.ToArray(); }
        var devices = entries.Select(e =>
        {
            CommunicationSessionOwner? owner; bool scope, lease, attempted;
            lock (_gate) { owner = e.Owner; scope = e.Scope.HasValue; lease = e.Leases.Count != 0; attempted = e.ScopeDisposalAttempted; }
            return new CommunicationManagedSessionSnapshot(e.Definition.DeviceId, e.Identity, scope, lease, attempted, owner?.GetSnapshot())
            { Commands = owner?.GetCommandSnapshot(), Polling = owner?.GetPollingSnapshot() };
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
            _stop.TrySetResult(); _ready.TrySetCanceled();
            noWorker = _worker is null;
            if (!_completion.Task.IsCompleted) _state = CommunicationSupervisorState.Stopping;
            owners = _entries.Where(e => e.Owner is not null).Select(e => e.Owner!).ToArray();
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

    private async Task RunObservedAsync()
    {
        Task[] starters = [];
        try
        {
            var count = Math.Min(_configuration.MaximumConcurrentStarts, _entries.Length);
            starters = Enumerable.Range(0, count).Select(_ => Task.Run(StartupWorkerAsync)).ToArray();
            await Task.WhenAll(starters).ConfigureAwait(false);
            lock (_gate)
                if (!_stop.Task.IsCompleted && _failures.Count == 0)
                { _state = CommunicationSupervisorState.Running; _ready.TrySetResult(); }
            if (_ready.Task.IsCompletedSuccessfully) _startupCancellation.Dispose();
            await _stop.Task.ConfigureAwait(false);
        }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); }
        finally
        {
            // Failure cannot bypass actual startup/pump/cancellation drain. A starter may still
            // publish an owner while another starter fails; take the pump snapshot only afterward.
            RequestStop();
            try { await Task.WhenAll(starters).ConfigureAwait(false); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
            Task[] pumps; lock (_gate) pumps = _entries.Where(e => e.Pump is not null).Select(e => e.Pump!).ToArray();
            try { await Task.WhenAll(pumps).ConfigureAwait(false); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
            await _cancel.Value.ConfigureAwait(false);
            _startupCancellation.Dispose();
            CommunicationSupervisorFailure? failure; bool released;
            lock (_gate)
            {
                failure = _failures.Count == 0 ? null : _failures[0];
                released = _entries.All(e => e.Scope is null && e.Leases.Count == 0 &&
                    (e.Owner is null || e.Owner.ResourcesReleased.IsCompletedSuccessfully));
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

    private async Task StartupWorkerAsync()
    {
        while (!_stop.Task.IsCompleted)
        {
            var index = Interlocked.Increment(ref _next) - 1;
            if (index >= _entries.Length) return;
            var entry = _entries[index];
            lock (_gate) { _activeStarts++; _peakStarts = Math.Max(_peakStarts, _activeStarts); }
            try
            {
                if (_stop.Task.IsCompleted) return;
                if (!_leases.TryAcquireAll(entry.Definition.Resources, entry.Identity, out var leases))
                { Fail(CommunicationSupervisorFailure.LeaseConflict); RequestStop(); return; }
                lock (_gate) entry.Leases = leases;
                var scope = _scopeFactory.CreateAsyncScope();
                lock (_gate) entry.Scope = scope;
                ICommunicationSessionFactory factory;
                try { factory = (ICommunicationSessionFactory)scope.ServiceProvider.GetRequiredService(_registrations[entry.Definition.CapabilityId].FactoryType); }
                catch { Fail(CommunicationSupervisorFailure.FactoryResolutionFailed); RequestStop(); await ReleaseScopeAsync(entry).ConfigureAwait(false); return; }
                if (_stop.Task.IsCompleted) { await ReleaseScopeAsync(entry).ConfigureAwait(false); return; }
                var owner = new CommunicationSessionOwner(factory, entry.Definition, entry.Identity,
                    _configuration.SessionOptions, _clock, _loggers.CreateLogger<CommunicationSessionOwner>(),
                    _configuration.EnableWrites ? new CommunicationCommandExecution(_ioBudget, _configuration.CommandQueue,
                        _registrations[entry.Definition.CapabilityId].CommandIoKind, _commandCapacity) : null,
                    _configuration.EnablePolling && _configuration.Polling.TryGetValue(entry.Definition.DeviceId, out var polling)
                        ? new CommunicationPollingExecution(polling.Plan, _ioBudget, _sampleHub, polling.Options,
                            _registrations[entry.Definition.CapabilityId].ReadIoKind) : null);
                try { await owner.StartAsync(_lifetime.Token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (_stop.Task.IsCompleted) { _ = owner.StopAsync(); }
                lock (_gate) entry.Owner = owner;
                var pump = ObserveOwnerAsync(entry, owner);
                lock (_gate) entry.Pump = pump;
                if (_stop.Task.IsCompleted) _ = owner.StopAsync();
                try { await owner.Ready.ConfigureAwait(false); }
                catch
                {
                    if (!_stop.Task.IsCompleted) Fail(CommunicationSupervisorFailure.StartupFailed);
                    RequestStop();
                    // A failed Ready does not free the startup slot while its original IO is live.
                    await pump.ConfigureAwait(false);
                    return;
                }
            }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); await ReleaseScopeAsync(entry).ConfigureAwait(false); return; }
            finally { lock (_gate) _activeStarts--; }
        }
    }

    private async Task ObserveOwnerAsync(Entry entry, CommunicationSessionOwner owner)
    {
        // Propagate a required-device failure even if that device's actual shutdown is blocked.
        // Completion/ResourcesReleased still independently gate scope and lease release below.
        await Task.WhenAny(owner.Completion, owner.FailureObserved).ConfigureAwait(false);
        var reported = owner.FailureObserved.IsCompletedSuccessfully;
        if (reported) { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); }
        try { await owner.Completion.ConfigureAwait(false); }
        catch { if (!reported) { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); } }
        if (!owner.ResourcesReleased.IsCompletedSuccessfully) return; // Keep scope + lease in quarantine.
        try { await owner.DisposeAsync().ConfigureAwait(false); }
        catch (CommunicationSessionLifecycleException) { /* Lifecycle error already retained; physical release is independently confirmed. */ }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); return; }
        await ReleaseScopeAsync(entry).ConfigureAwait(false);
    }

    private async Task ReleaseScopeAsync(Entry entry)
    {
        AsyncServiceScope? scope;
        lock (_gate)
        {
            if (entry.Owner is { } owner && (!owner.Completion.IsCompleted || !owner.ResourcesReleased.IsCompletedSuccessfully)) return;
            if (entry.ScopeDisposalAttempted) return;
            entry.ScopeDisposalAttempted = true; scope = entry.Scope;
        }
        try { if (scope is { } owned) await owned.DisposeAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSupervisorFailure.ScopeDisposeFailed); RequestStop(); return; }
        IReadOnlyList<CommunicationResourceLease> leases;
        lock (_gate) { entry.Scope = null; leases = entry.Leases; entry.Leases = []; }
        foreach (var lease in leases) lease.Dispose();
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
        finally { _lifetime.Dispose(); }
    }

    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void Observe(Task task) => _ = task.ContinueWith(static t => { _ = t.Exception; }, CancellationToken.None,
        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    private sealed class Entry(CommunicationDeviceDefinition definition, CommunicationSessionId identity)
    {
        public CommunicationDeviceDefinition Definition { get; } = definition;
        public CommunicationSessionId Identity { get; } = identity;
        public AsyncServiceScope? Scope;
        public IReadOnlyList<CommunicationResourceLease> Leases = [];
        public CommunicationSessionOwner? Owner;
        public Task? Pump;
        public bool ScopeDisposalAttempted;
    }
}

internal sealed class CommunicationHostedService(CommunicationSupervisor supervisor) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => supervisor.StartAsync(cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken) => supervisor.StopAsync(cancellationToken);
}
