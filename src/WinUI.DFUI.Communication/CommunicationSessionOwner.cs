using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationSessionState { Created, Creating, Opening, Online, Stopping, Aborting, Stopped, Faulted }
public enum CommunicationSessionFailure
{
    FactoryFailed, FactoryTimedOut, OpenFailed, OpenTimedOut, StopFailed, StoppedSignalFailed,
    AbortFailed, DisposeFailed, CancellationCallbackFailed, ControlFailed, TransportStoppedUnexpectedly, CommandDrainFailed,
    ReadNotSupported, ReadStreamUnavailable, ReadFailed, ReadTimedOut, ReadEvidenceInvalid, ReadBudgetUnavailable,
    ReadCancellationCallbackFailed, ReadDrainFailed, TransportReportedFailure,
    MessageNotSupported, MessageReceiveFailed, MessageBufferRejected, MessageStreamEndedUnexpectedly,
    MessageCancellationCallbackFailed, MessageDrainFailed, PublisherNotSupported, PublishDrainFailed
}

public sealed class CommunicationSessionOwnerOptions
{
    public CommunicationSessionOwnerOptions(TimeSpan? openTimeout = null, TimeSpan? stopGracePeriod = null, TimeSpan? factoryTimeout = null)
    {
        FactoryTimeout = factoryTimeout ?? TimeSpan.FromSeconds(10);
        if (FactoryTimeout <= TimeSpan.Zero || FactoryTimeout > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(factoryTimeout));
        OpenTimeout = openTimeout ?? TimeSpan.FromSeconds(10);
        StopGracePeriod = stopGracePeriod ?? TimeSpan.FromSeconds(2);
        if (OpenTimeout <= TimeSpan.Zero || OpenTimeout > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(openTimeout));
        if (StopGracePeriod < TimeSpan.Zero || StopGracePeriod > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(stopGracePeriod));
    }
    public TimeSpan FactoryTimeout { get; }
    public TimeSpan OpenTimeout { get; }
    public TimeSpan StopGracePeriod { get; }
}

/// <summary>A sanitized lifecycle error. Vendor exception messages/inner exceptions are not copied.</summary>
public sealed class CommunicationSessionLifecycleException : Exception
{
    public CommunicationSessionLifecycleException(CommunicationSessionFailure failure) : this(failure, CommunicationSessionFault.DefaultKind(failure)) { }
    public CommunicationSessionLifecycleException(CommunicationSessionFailure failure, CommunicationFailureKind kind)
        : base($"Communication session lifecycle failed ({failure}).")
    {
        if (!Enum.IsDefined(failure)) throw new ArgumentOutOfRangeException(nameof(failure));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Failure = failure; Kind = kind;
    }
    public CommunicationSessionFailure Failure { get; }
    public CommunicationFailureKind Kind { get; }
}

public sealed record CommunicationSessionSnapshot(CommunicationSessionId Session, CommunicationSessionState State,
    bool StopRequested, bool HasOwnedSession, int ActiveLifecycleCalls, int ActiveAbortCalls,
    int CreateCalls, int OpenCalls, int StopCalls, int AbortCalls, int DisposeAttempts,
    IReadOnlyList<CommunicationSessionFailure> Failures, int DiagnosticFailures)
{ public IReadOnlyList<CommunicationSessionFault> Faults { get; init; } = Array.Empty<CommunicationSessionFault>(); }

/// <summary>
/// Single-use, explicit per-device lifetime owner. Not a Host supervisor, endpoint lease registry,
/// Host polling configuration or global concurrency limiter. The caller retains factory dependencies until
/// Completion settles AND ResourcesReleased succeeds. Two fixed background tasks per started
/// owner keep driver lifecycle and interrupt control off the caller thread. Explicit write opt-in
/// adds one fixed command worker; explicit polling adds one fixed acquisition worker. Explicit
/// message receive and publishing add their own bounded workers. Managed read/write/publish IO
/// shares a serial gate and drains original IO/callbacks before session Stop/Dispose.
/// </summary>
public sealed class CommunicationSessionOwner : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly ICommunicationSessionFactory _factory;
    private readonly CommunicationDeviceDefinition _definition;
    private readonly CommunicationSessionOwnerOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<CommunicationSessionOwner> _logger;
    private readonly CommunicationCommandExecution? _commandExecution;
    private CommunicationCommandQueue? _commands;
    private readonly CommunicationPollingExecution? _pollingExecution;
    private readonly CommunicationMessageExecution? _messageExecution;
    private readonly CommunicationPublishExecution? _publishExecution;
    private readonly SemaphoreSlim _ioSerial = new(1, 1);
    private CommunicationPollingLoop? _polling;
    private CommunicationSampleStream? _samples;
    private CommunicationMessageLoop? _messageLoop;
    private CommunicationMessageInbox? _messageInbox;
    private CommunicationPublishQueue? _publishQueue;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _ready = NewSignal();
    private readonly TaskCompletionSource _completion = NewSignal();
    private readonly TaskCompletionSource _released = NewSignal();
    private readonly TaskCompletionSource<CommunicationSessionFailure> _failureObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stop = NewSignal();
    private readonly TaskCompletionSource _creationStarted = NewSignal();
    private readonly TaskCompletionSource _openStarted = NewSignal();
    private readonly TaskCompletionSource _openFinished = NewSignal();
    private readonly TaskCompletionSource _shutdownChecksFinished = NewSignal();
    private readonly TaskCompletionSource<ICommunicationSessionLifetime?> _attached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<CommunicationSessionFailure> _failures = [];
    private readonly List<CommunicationSessionFault> _faults = [];
    private readonly Lazy<Task> _cancel;
    private readonly Lazy<Task> _dispose;
    private long _creationTimestamp, _openTimestamp;
    private Task? _worker;
    private Task? _control;
    private CancellationTokenRegistration _startupCancellation;
    private CommunicationSessionState _state;
    private bool _started;
    private bool _disposeRequested;
    private bool _ownsSession;
    private bool _factoryTimedOut, _openTimedOut;
    private int _activeCalls, _activeAbort, _creates, _opens, _stops, _aborts, _disposes, _diagnosticFailures;

    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options,
        TimeProvider? timeProvider, ILogger<CommunicationSessionOwner>? logger)
        : this(factory, definition, session, options, timeProvider, logger, null) { }

    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options,
        TimeProvider? timeProvider, ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution)
        : this(factory, definition, session, options, timeProvider, logger, commandExecution, null) { }

    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options = null,
        TimeProvider? timeProvider = null, ILogger<CommunicationSessionOwner>? logger = null, CommunicationCommandExecution? commandExecution = null,
        CommunicationPollingExecution? pollingExecution = null)
        : this(factory, definition, session, options, timeProvider, logger, commandExecution, pollingExecution, null, null) { }

    public static CommunicationSessionOwner CreateWithMessages(ICommunicationSessionFactory factory,
        CommunicationDeviceDefinition definition, CommunicationSessionId session,
        CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution messageExecution)
    {
        ArgumentNullException.ThrowIfNull(messageExecution);
        return new(factory, definition, session, options, timeProvider, logger, commandExecution,
            pollingExecution, messageExecution, null);
    }

    public static CommunicationSessionOwner CreateWithRoles(ICommunicationSessionFactory factory,
        CommunicationDeviceDefinition definition, CommunicationSessionId session,
        CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution? messageExecution,
        CommunicationPublishExecution? publishExecution)
    {
        if (messageExecution is null && publishExecution is null)
            throw new ArgumentException("At least one message role must be configured.", nameof(messageExecution));
        return new(factory, definition, session, options, timeProvider, logger, commandExecution,
            pollingExecution, messageExecution, publishExecution);
    }

    private CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution? messageExecution,
        CommunicationPublishExecution? publishExecution)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(session);
        if (definition.DeviceId != session.DeviceId) throw new ArgumentException("Session and device identities differ.", nameof(session));
        if (commandExecution is not null && pollingExecution is not null && commandExecution.Budget != pollingExecution.Budget)
            throw new ArgumentException("Read and write execution must share one IO budget.", nameof(pollingExecution));
        if (publishExecution is not null &&
            (commandExecution is not null && commandExecution.Budget != publishExecution.Budget ||
             pollingExecution is not null && pollingExecution.Budget != publishExecution.Budget))
            throw new ArgumentException("Publisher and read/write execution must share one IO budget.", nameof(publishExecution));
        _factory = factory; _definition = definition; Session = session;
        _options = options ?? new(); _clock = timeProvider ?? TimeProvider.System;
        _logger = logger ?? NullLogger<CommunicationSessionOwner>.Instance;
        _commandExecution = commandExecution;
        _pollingExecution = pollingExecution;
        _messageExecution = messageExecution;
        _publishExecution = publishExecution;
        _cancel = new(CancelLifetimeAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        ObserveFault(_ready.Task); ObserveFault(_completion.Task); ObserveFault(_released.Task);
    }

    public CommunicationSessionId Session { get; }
    public Task Ready => _ready.Task;
    /// <summary>All owned tasks have actually ended. Lifecycle errors fault this task.</summary>
    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    /// <summary>Successful only when owned IO is ended and session disposal succeeded.</summary>
    public Task ResourcesReleased => _released.Task;
    /// <summary>First observed lifecycle failure; completion of this signal is NOT physical release.</summary>
    public Task<CommunicationSessionFailure> FailureObserved => _failureObserved.Task;

    public CommunicationPollingSnapshot? GetPollingSnapshot()
    { CommunicationPollingLoop? polling; lock (_gate) polling = _polling; return polling?.Snapshot(); }

    public CommunicationMessageInboxSnapshot? GetMessageSnapshot()
    { CommunicationMessageInbox? inbox; lock (_gate) inbox = _messageInbox; return inbox?.GetSnapshot(); }

    public CommunicationPublishQueueSnapshot? GetPublishSnapshot()
    { CommunicationPublishQueue? queue; lock (_gate) queue = _publishQueue; return queue?.GetSnapshot(); }

    public CommunicationPublishSubmission TryPublish(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (request.Session != Session) return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.WrongSession);
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.Stopping);
            if (_publishExecution is null)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.PublishingDisabled);
            if (!_ready.Task.IsCompletedSuccessfully)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
            return _publishQueue?.TryEnqueue(request, cancellationToken)
                ?? CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotSupported);
        }
    }

    public Task<CommunicationMessageReadResult> ReadMessagesAsync(int maximumMessages = 128,
        CancellationToken cancellationToken = default)
    {
        CommunicationMessageInbox? inbox;
        lock (_gate)
        {
            if (!_ready.Task.IsCompletedSuccessfully || _messageInbox is null)
                throw new InvalidOperationException("A message receiver is not ready for this session.");
            inbox = _messageInbox;
        }
        return inbox.ReadAsync(maximumMessages, cancellationToken);
    }

    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSampleSubscriptionOptions? options = null)
    {
        lock (_gate)
        {
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (!_ready.Task.IsCompletedSuccessfully) return new(CommunicationSampleSubscriptionAdmission.NotReady, null);
            return _samples?.TrySubscribe(options) ?? new(CommunicationSampleSubscriptionAdmission.Closed, null);
        }
    }

    public CommunicationCommandQueueSnapshot? GetCommandSnapshot()
    {
        CommunicationCommandQueue? commands;
        lock (_gate) commands = _commands;
        return commands?.GetSnapshot();
    }

    public CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (request.Session != Session) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WrongSession);
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.Stopping);
            if (_commandExecution is null) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WritesDisabled);
            if (!_ready.Task.IsCompletedSuccessfully) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            return _commands?.TryEnqueue(request, cancellationToken) ?? CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotSupported);
        }
    }

    public CommunicationSessionSnapshot GetSnapshot()
    {
        lock (_gate) return new(Session, _state, _stop.Task.IsCompleted, _ownsSession, _activeCalls, _activeAbort,
            _creates, _opens, _stops, _aborts, _disposes, Array.AsReadOnly(_failures.ToArray()), _diagnosticFailures)
            { Faults = Array.AsReadOnly(_faults.ToArray()) };
    }

    /// <summary>Queues startup without waiting for Ready. This token cancels pending startup only;
    /// after Ready it cannot stop the online lifetime. Use StopAsync for that.</summary>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposeRequested || _stop.Task.IsCompleted) throw new InvalidOperationException("A stopped owner cannot restart; retain its ownership until resources are released.");
            if (_started) return Task.CompletedTask;
            _started = true; _state = CommunicationSessionState.Creating;
            _startupCancellation = cancellationToken.UnsafeRegister(static state => ((CommunicationSessionOwner)state!).RequestStop(onlyWhileStarting: true), this);
            _control = Task.Run(ControlAsync);
            _worker = Task.Run(RunObservedAsync);
            ObserveFault(_worker);
        }
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        RequestStop(); // Request persists even when the caller cancels only its own wait.
        return Completion.WaitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => new(_dispose.Value);

    private void RequestStop(bool onlyWhileStarting = false)
    {
        bool notStarted; CommunicationCommandQueue? commands; CommunicationPollingLoop? polling;
        CommunicationMessageLoop? messages; CommunicationPublishQueue? publisher;
        lock (_gate)
        {
            if (onlyWhileStarting && _ready.Task.IsCompletedSuccessfully) return;
            _stop.TrySetResult();
            _ready.TrySetCanceled();
            notStarted = !_started;
            commands = _commands;
            polling = _polling;
            messages = _messageLoop;
            publisher = _publishQueue;
            if (!_completion.Task.IsCompleted) _state = CommunicationSessionState.Stopping;
        }
        // Admission is already closed at the owner gate; queue cancellation does no SDK work inline.
        if (commands is not null) _ = commands.StopAsync();
        if (polling is not null) _ = polling.StopAsync();
        if (messages is not null) _ = messages.StopAsync();
        if (publisher is not null) _ = publisher.StopAsync();
        // CancelAsync never runs arbitrary SDK cancellation callbacks inline on the UI caller.
        // Lazy retains the task; RunAsync observes it before disposal.
        _ = _cancel.Value;
        if (notStarted)
        {
            _ready.TrySetCanceled();
            lock (_gate) _state = CommunicationSessionState.Stopped;
            _released.TrySetResult(); _completion.TrySetResult();
        }
    }

    private async Task CancelLifetimeAsync()
    {
        try { await _lifetime.CancelAsync().ConfigureAwait(false); }
        catch { RecordFailure(CommunicationSessionFailure.CancellationCallbackFailed); }
    }

    private async Task RunObservedAsync()
    {
        try { await RunAsync().ConfigureAwait(false); }
        catch
        {
            RecordFailure(CommunicationSessionFailure.ControlFailed);
            var error = new CommunicationSessionLifecycleException(CommunicationSessionFailure.ControlFailed);
            _ready.TrySetException(error); _released.TrySetException(error); _completion.TrySetException(error);
        }
        await _completion.Task.ConfigureAwait(false);
    }

    private async Task RunAsync()
    {
        ICommunicationSessionLifetime? session = null;
        Task<CommunicationFailureKind>? transportFailure = null;
        var transportFailureObserved = false;
        bool safeToDispose = false, disposalSucceeded = false, commandsDrained = true, commandDrainAttempted = false;
        bool readsDrained = true, readDrainAttempted = false;
        bool messagesDrained = true, messageDrainAttempted = false;
        bool publishesDrained = true, publishDrainAttempted = false;
        try
        {
            if (!_stop.Task.IsCompleted)
            {
                EnterCall(CommunicationSessionState.Creating);
                try
                {
                    lock (_gate) _creates++;
                    _creationTimestamp = _clock.GetTimestamp();
                    _creationStarted.TrySetResult();
                    session = _factory.Create(_definition, Session)
                        ?? throw new InvalidOperationException("The factory returned no session.");
                    lock (_gate) _ownsSession = true;
                    if (!_stop.Task.IsCompleted && _clock.GetElapsedTime(_creationTimestamp) >= _options.FactoryTimeout)
                        ReportTimeout(CommunicationSessionFailure.FactoryTimedOut);
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.FactoryFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            _attached.TrySetResult(session);
            if (session is not null && !_stop.Task.IsCompleted)
            {
                EnterCall(CommunicationSessionState.Opening);
                try
                {
                    lock (_gate) _opens++;
                    _openTimestamp = _clock.GetTimestamp();
                    _openStarted.TrySetResult();
                    await session.OpenAsync(_lifetime.Token).ConfigureAwait(false);
                    if (session is ICommunicationSessionFaultSource source)
                        transportFailure = source.Failure ?? throw new InvalidOperationException("The fault source returned no task.");
                    if (!_stop.Task.IsCompleted && _clock.GetElapsedTime(_openTimestamp) >= _options.OpenTimeout)
                        ReportTimeout(CommunicationSessionFailure.OpenTimedOut);
                    if (!_stop.Task.IsCompleted && transportFailure?.IsCompleted == true)
                    {
                        transportFailureObserved = true;
                        await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false);
                    }
                    else if (!_stop.Task.IsCompleted && session.Stopped.IsCompleted)
                    { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                    ICommunicationMessageStartupGate? messageStartupGate = null;
                    lock (_gate)
                    {
                        if (!_stop.Task.IsCompleted)
                        {
                            if (_pollingExecution is { } acquisition)
                            {
                                if (session is not ICommunicationReadExecutor reader)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadNotSupported);
                                var registration = acquisition.Hub.TryCreateStream(Session, acquisition.Plan.Points.Keys);
                                if (registration.Stream is null)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadStreamUnavailable);
                                _samples = registration.Stream;
                                _polling = new(Session, reader, acquisition, _samples, _ioSerial, _clock,
                                    (reason, kind) => { RecordFailure(reason, kind); RequestStop(); });
                                readsDrained = false;
                            }
                            if (_commandExecution is { } execution && session is ICommunicationWriteExecutor writer)
                            {
                                _commands = new(Session, writer, execution.Budget, execution.QueueOptions, execution.Kind, execution.Capacity, _ioSerial);
                                commandsDrained = false;
                                _commands.Start();
                            }
                            if (_messageExecution is { } messageExecution)
                            {
                                var receiver = session as ICommunicationMessageReceiver;
                                var admissionReceiver = session as ICommunicationMessageAdmissionReceiver;
                                if (receiver is null && admissionReceiver is null)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.MessageNotSupported);
                                _messageInbox = new(Session, messageExecution.InboxOptions);
                                _messageLoop = new(Session, receiver, admissionReceiver, _messageInbox,
                                    (reason, kind) => { RecordFailure(reason, kind); RequestStop(); });
                                messagesDrained = false;
                            }
                            if (_publishExecution is { } publishExecution)
                            {
                                if (session is not ICommunicationMessagePublisher publisher)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.PublisherNotSupported);
                                _publishQueue = new(Session, publisher, publishExecution.Budget,
                                    publishExecution.Options, publishExecution.Kind, _ioSerial);
                                publishesDrained = false;
                            }
                            if (_messageLoop is not null && session is ICommunicationMessageStartupGate gate)
                            {
                                messageStartupGate = gate;
                                // The bounded inbox must own a PUBLISH that arrives before SUBACK.
                                _messageLoop.Start();
                            }
                        }
                    }
                    if (messageStartupGate is not null && !_stop.Task.IsCompleted)
                    {
                        var startup = messageStartupGate.WaitForMessageReadyAsync(_lifetime.Token)
                            ?? throw new InvalidOperationException("The message startup gate returned no task.");
                        await startup.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                    }
                    var faultDuringMessageStartup = false;
                    var stoppedDuringMessageStartup = false;
                    lock (_gate)
                    {
                        if (!_stop.Task.IsCompleted)
                        {
                            // The optional protocol gate can wait after Open; recheck the
                            // transport before publishing readiness from that later point.
                            faultDuringMessageStartup = messageStartupGate is not null &&
                                transportFailure?.IsCompleted == true;
                            stoppedDuringMessageStartup = messageStartupGate is not null &&
                                session.Stopped.IsCompleted;
                            if (!faultDuringMessageStartup && !stoppedDuringMessageStartup)
                            {
                                _state = CommunicationSessionState.Online; _ready.TrySetResult();
                                _polling?.Start();
                                _messageLoop?.Start();
                                _publishQueue?.Start();
                            }
                        }
                    }
                    if (faultDuringMessageStartup)
                    {
                        transportFailureObserved = true;
                        await ReportTransportFailureAsync(transportFailure!).ConfigureAwait(false);
                    }
                    else if (stoppedDuringMessageStartup)
                    { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                    if (_ready.Task.IsCompletedSuccessfully) _startupCancellation.Dispose();
                }
                catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token) { }
                catch (CommunicationSessionLifecycleException error) { RecordFailure(error.Failure, error.Kind); }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.OpenFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            _openFinished.TrySetResult();
            if (!_ready.Task.IsCompleted)
            {
                CommunicationSessionFault? failure;
                lock (_gate) failure = _faults.Count == 0 ? null : _faults[0];
                if (failure is { } reason) _ready.TrySetException(new CommunicationSessionLifecycleException(reason.Failure, reason.Kind));
                else _ready.TrySetCanceled();
                RequestStop();
            }
            if (session is not null)
            {
                if (transportFailure is null) await Task.WhenAny(_stop.Task, session.Stopped).ConfigureAwait(false);
                else await Task.WhenAny(_stop.Task, session.Stopped, transportFailure).ConfigureAwait(false);
                if (!_stop.Task.IsCompleted)
                {
                    if (transportFailure?.IsCompleted == true)
                    { transportFailureObserved = true; await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false); }
                    else { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                }
            }
            await _stop.Task.ConfigureAwait(false);
            if (_polling is { } polling)
            {
                readDrainAttempted = true;
                readsDrained = await DrainReadsAsync(polling).ConfigureAwait(false);
            }
            if (_commands is { } commands)
            {
                commandDrainAttempted = true;
                commandsDrained = await DrainCommandsAsync(commands).ConfigureAwait(false);
            }
            if (_messageLoop is { } messageLoop)
            {
                messageDrainAttempted = true;
                messagesDrained = await DrainMessagesAsync(messageLoop).ConfigureAwait(false);
            }
            if (_publishQueue is { } publishQueue)
            {
                publishDrainAttempted = true;
                publishesDrained = await DrainPublishesAsync(publishQueue).ConfigureAwait(false);
            }
            if (session is not null && commandsDrained && readsDrained && messagesDrained && publishesDrained)
            {
                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    lock (_gate) _stops++;
                    await session.StopAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.StopFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }

                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    await session.Stopped.ConfigureAwait(false);
                    safeToDispose = true;
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.StoppedSignalFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
        }
        catch { RecordFailure(CommunicationSessionFailure.ControlFailed); RequestStop(); }
        finally
        {
            _attached.TrySetResult(session);
            _openFinished.TrySetResult();
            RequestStop();
            if (_polling is { } polling && !readDrainAttempted)
                readsDrained = await DrainReadsAsync(polling).ConfigureAwait(false);
            // An unexpected lifecycle exception must also close/drain an already-published queue.
            if (_commands is { } commands && !commandDrainAttempted)
                commandsDrained = await DrainCommandsAsync(commands).ConfigureAwait(false);
            if (_messageLoop is { } messageLoop && !messageDrainAttempted)
                messagesDrained = await DrainMessagesAsync(messageLoop).ConfigureAwait(false);
            if (_publishQueue is { } publishQueue && !publishDrainAttempted)
                publishesDrained = await DrainPublishesAsync(publishQueue).ConfigureAwait(false);
            await _cancel.Value.ConfigureAwait(false);
            _shutdownChecksFinished.TrySetResult();
            if (_control is not null) await _control.ConfigureAwait(false);
            if (readsDrained && commandsDrained && _samples is { } samples)
                await samples.DisposeAsync().ConfigureAwait(false);
            if (messagesDrained && _messageInbox is { } inbox)
                await inbox.DisposeAsync().ConfigureAwait(false);
            if (session is not null && safeToDispose)
            {
                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    lock (_gate) _disposes++;
                    await session.DisposeAsync().ConfigureAwait(false);
                    disposalSucceeded = true;
                    lock (_gate) _ownsSession = false;
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.DisposeFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            // A read timeout/failure may have initiated Stop before this notification arrived.
            // Preserve completed late evidence after real drain; never wait for a healthy source
            // that legitimately has no failure notification on normal shutdown.
            if (!transportFailureObserved && transportFailure?.IsCompleted == true)
                await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false);
            _startupCancellation.Dispose();
            CommunicationSessionFault? failure;
            lock (_gate)
            {
                failure = _faults.Count == 0 ? null : _faults[0];
                _state = failure is null ? CommunicationSessionState.Stopped : CommunicationSessionState.Faulted;
            }
            if (session is null || disposalSucceeded) _released.TrySetResult();
            else _released.TrySetException(new CommunicationSessionLifecycleException(
                    !commandsDrained ? CommunicationSessionFailure.CommandDrainFailed :
                    !readsDrained ? CommunicationSessionFailure.ReadDrainFailed :
                    !messagesDrained ? CommunicationSessionFailure.MessageDrainFailed :
                    !publishesDrained ? CommunicationSessionFailure.PublishDrainFailed :
                    safeToDispose ? CommunicationSessionFailure.DisposeFailed : CommunicationSessionFailure.StoppedSignalFailed));
            if (failure is { } reason) _completion.TrySetException(new CommunicationSessionLifecycleException(reason.Failure, reason.Kind));
            else _completion.TrySetResult();
        }
    }

    private async Task<bool> DrainCommandsAsync(CommunicationCommandQueue commands)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await commands.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.CommandDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task<bool> DrainMessagesAsync(CommunicationMessageLoop messages)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await messages.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.MessageDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task<bool> DrainPublishesAsync(CommunicationPublishQueue publisher)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await publisher.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.PublishDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task ReportTransportFailureAsync(Task<CommunicationFailureKind> signal)
    {
        var kind = CommunicationFailureKind.Unknown;
        try { var reported = await signal.ConfigureAwait(false); if (Enum.IsDefined(reported)) kind = reported; }
        catch { /* A broken notification is unknown, never inferred to be a network fault. */ }
        RecordFailure(CommunicationSessionFailure.TransportReportedFailure, kind);
        RequestStop();
    }

    private async Task<bool> DrainReadsAsync(CommunicationPollingLoop polling)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await polling.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.ReadDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task ControlAsync()
    {
        try
        {
            bool timedOut = false;
            await Task.WhenAny(_creationStarted.Task, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
            if (_creationStarted.Task.IsCompleted && await DeadlineExpiredAsync(_attached.Task, _creationTimestamp,
                    _options.FactoryTimeout, false).ConfigureAwait(false))
            {
                timedOut = true;
                ReportTimeout(CommunicationSessionFailure.FactoryTimedOut);
            }
            if (!timedOut && !_stop.Task.IsCompleted)
            {
                await Task.WhenAny(_openStarted.Task, _openFinished.Task, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
                if (_openStarted.Task.IsCompleted && await DeadlineExpiredAsync(_openFinished.Task, _openTimestamp,
                        _options.OpenTimeout, true).ConfigureAwait(false))
                {
                    timedOut = true;
                    ReportTimeout(CommunicationSessionFailure.OpenTimedOut);
                }
            }
            if (!timedOut)
                await Task.WhenAny(_stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
            if (_shutdownChecksFinished.Task.IsCompleted) return;
            lock (_gate) timedOut |= _factoryTimedOut || _openTimedOut;

            using var graceCancellation = new CancellationTokenSource();
            var grace = Task.Delay(timedOut ? TimeSpan.Zero : _options.StopGracePeriod, _clock, graceCancellation.Token);
            await Task.WhenAny(grace, _shutdownChecksFinished.Task).ConfigureAwait(false);
            await graceCancellation.CancelAsync().ConfigureAwait(false);
            if (_shutdownChecksFinished.Task.IsCompleted) return;
            if (await Task.WhenAny(_attached.Task, _shutdownChecksFinished.Task).ConfigureAwait(false) != _attached.Task) return;
            var session = await _attached.Task.ConfigureAwait(false);
            if (session is null || _shutdownChecksFinished.Task.IsCompleted) return;
            lock (_gate) { _state = CommunicationSessionState.Aborting; _activeAbort++; _aborts++; }
            try { session.RequestAbort(); }
            catch { RecordFailure(CommunicationSessionFailure.AbortFailed); }
            finally { lock (_gate) _activeAbort--; }
        }
        catch
        {
            RecordFailure(CommunicationSessionFailure.ControlFailed);
            RequestStop();
        }
    }

    private async Task<bool> DeadlineExpiredAsync(Task phaseFinished, long startedAt, TimeSpan budget, bool opening)
    {
        if (phaseFinished.IsCompleted || _stop.Task.IsCompleted || _shutdownChecksFinished.Task.IsCompleted ||
            (opening && _ready.Task.IsCompletedSuccessfully)) return false;
        var remaining = budget - _clock.GetElapsedTime(startedAt);
        using var cancellation = new CancellationTokenSource();
        var deadline = Task.Delay(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero, _clock, cancellation.Token);
        var first = await Task.WhenAny(deadline, phaseFinished, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
        await cancellation.CancelAsync().ConfigureAwait(false);
        return first == deadline && !phaseFinished.IsCompleted && !_stop.Task.IsCompleted &&
            !_shutdownChecksFinished.Task.IsCompleted && !(opening && _ready.Task.IsCompletedSuccessfully);
    }

    private async Task DisposeCoreAsync()
    {
        lock (_gate) _disposeRequested = true;
        try { await StopAsync().ConfigureAwait(false); }
        finally { _lifetime.Dispose(); if (ResourcesReleased.IsCompletedSuccessfully) _ioSerial.Dispose(); }
    }

    private void EnterCall(CommunicationSessionState state)
    { lock (_gate) { _state = state; _activeCalls++; } }
    private void LeaveCall() { lock (_gate) _activeCalls--; }

    private void RecordFailure(CommunicationSessionFailure failure, CommunicationFailureKind? kind = null)
    {
        var category = kind ?? CommunicationSessionFault.DefaultKind(failure);
        var fault = new CommunicationSessionFault(failure, category);
        lock (_gate) { _failures.Add(failure); _faults.Add(fault); _failureObserved.TrySetResult(failure); }
        LogFailure(failure, category);
    }

    private void ReportTimeout(CommunicationSessionFailure failure)
    {
        lock (_gate)
        {
            if (failure == CommunicationSessionFailure.FactoryTimedOut)
            { if (_factoryTimedOut) return; _factoryTimedOut = true; }
            else
            { if (_openTimedOut) return; _openTimedOut = true; }
            _failures.Add(failure);
            _faults.Add(new(failure, CommunicationSessionFault.DefaultKind(failure)));
            _failureObserved.TrySetResult(failure);
            _ready.TrySetException(new CommunicationSessionLifecycleException(failure));
            _stop.TrySetResult();
            _state = CommunicationSessionState.Stopping;
        }
        _ = _cancel.Value;
        LogFailure(failure, CommunicationSessionFault.DefaultKind(failure));
    }

    private void LogFailure(CommunicationSessionFailure failure, CommunicationFailureKind kind)
    {
        try { _logger.LogWarning("Communication device {DeviceId} lifecycle failure {Failure}, category {Kind}.", Session.DeviceId, failure, kind); }
        catch { lock (_gate) _diagnosticFailures++; }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void ObserveFault(Task task)
        => _ = task.ContinueWith(static finished => { _ = finished.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
