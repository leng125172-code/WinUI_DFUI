using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>Cold factory for explicitly simulated point clients; no ports, vendor SDK or UI.</summary>
public sealed class SimulatorSessionFactory : ICommunicationSessionFactory
{
    private readonly SimulatorCatalog _catalog;
    private readonly TimeProvider _clock;
    public SimulatorSessionFactory(SimulatorCatalog catalog, TimeProvider? timeProvider = null)
    { ArgumentNullException.ThrowIfNull(catalog); _catalog = catalog; _clock = timeProvider ?? TimeProvider.System; }
    public const string CapabilityId = "simulator:points";
    public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
    {
        ArgumentNullException.ThrowIfNull(definition); ArgumentNullException.ThrowIfNull(session);
        if (definition.DeviceId != session.DeviceId || definition.CapabilityId != CapabilityId || definition.Parameters.Count != 0)
            throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
        return new SimulatorSession(_catalog.State(definition.DeviceId), session, _clock);
    }
}

public sealed record SimulatorSessionSnapshot(bool Online, bool Stopping, bool Disposed, bool ActiveOperation, int AbortRequests)
{ public bool IsSimulation => true; }

/// <summary>Single active operation, with owned delay/cancellation and actual stopping. Not a wire protocol.</summary>
public sealed class SimulatorSession : ICommunicationSessionLifetime, ICommunicationSessionFaultSource, ICommunicationReadExecutor, ICommunicationWriteExecutor
{
    private readonly object _gate = new();
    private readonly SimulatorDeviceState _device;
    private readonly TimeProvider _clock;
    private readonly CancellationTokenSource _stopCancellation = new(), _abortCancellation = new();
    private readonly Lazy<Task> _cancelStop, _cancelAbort, _stop, _dispose;
    private readonly TaskCompletionSource _stopped = Signal();
    private readonly TaskCompletionSource<CommunicationFailureKind> _failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _idle = Completed();
    private bool _opened, _online, _stopping, _disposed, _active, _faulted, _closingAbort;
    private long _sequence;
    private int _aborts;
    internal SimulatorSession(SimulatorDeviceState device, CommunicationSessionId session, TimeProvider clock)
    {
        _device = device; Session = session; _clock = clock;
        _cancelStop = new(() => _stopCancellation.CancelAsync(), LazyThreadSafetyMode.ExecutionAndPublication);
        _cancelAbort = new(() => _abortCancellation.CancelAsync(), LazyThreadSafetyMode.ExecutionAndPublication);
        _stop = new(StopCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication); _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
    }
    public CommunicationSessionId Session { get; }
    public Task Stopped => _stopped.Task;
    public Task<CommunicationFailureKind> Failure => _failure.Task;
    public SimulatorSessionSnapshot GetSnapshot() { lock (_gate) return new(_online, _stopping, _disposed, _active, _aborts); }

    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        Enter(opening: true);
        try
        {
            _device.Claim(this); var step = _device.BeginCall(SimulatorOperation.Open);
            await DelayAsync(step, cancellationToken).ConfigureAwait(false); CheckCancellation(cancellationToken); FailBefore(step);
            lock (_gate) { if (_stopping || _faulted) throw new CommunicationTransportException(CommunicationFailureKind.TransientTransport); _online = true; }
        }
        finally { Exit(); }
    }

    public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan); if (session != Session) throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
        Enter();
        try
        {
            var step = _device.BeginCall(SimulatorOperation.Read);
            await DelayAsync(step, cancellationToken).ConfigureAwait(false); CheckCancellation(cancellationToken); FailBefore(step);
            if (_sequence == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            return _device.Read(Session, plan, _sequence++, _clock.GetUtcNow(), step?.ReadQuality);
        }
        finally { Exit(); }
    }

    public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (attempt.Request.Session != Session) { attempt.RejectUnsent(CommunicationWriteFailure.WrongSession); return; }
        Enter();
        try
        {
            var step = _device.BeginCall(SimulatorOperation.Write);
            if (step?.WriteDelayPosition is null or SimulatorWriteDelayPosition.BeforeSend) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken); FailBefore(step);
            var points = attempt.Request.Changes.Keys.Order(StringComparer.Ordinal).ToArray();
            if (!_device.ValidateAndFence(attempt, points, step)) return;
            if (step?.WriteDelayPosition == SimulatorWriteDelayPosition.AfterSend) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken);
            _device.Apply(attempt.Request, points, step?.ApplyPoints ?? points.Length);
            if (step?.DisconnectAfterWrite is { } kind) { ReportFailure(kind); throw new CommunicationTransportException(kind); }
            if (step?.WriteDelayPosition == SimulatorWriteDelayPosition.AfterApply) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken);
            foreach (var point in points.Take(step?.AcknowledgePoints ?? points.Length)) attempt.TryAcknowledge(Session, point);
        }
        finally { Exit(); }
    }

    internal void ReportFailure(CommunicationFailureKind kind)
    {
        lock (_gate)
        {
            if (_stopping || _disposed) return;
            _faulted = true; _online = false; _failure.TrySetResult(kind);
        }
    }
    public void RequestAbort()
    {
        lock (_gate)
        {
            if (_disposed || _closingAbort) return;
            if (_aborts < int.MaxValue) _aborts++;
            _online = false; _faulted = true;
            _ = _cancelAbort.Value; // Publish under the same fence used by Stop/Dispose.
        }
    }
    public Task StopAsync(CancellationToken cancellationToken) => _stop.Value.WaitAsync(cancellationToken);
    public ValueTask DisposeAsync() => new(_dispose.Value);
    private async Task StopCoreAsync()
    {
        Task idle;
        lock (_gate) { _stopping = true; _online = false; idle = _idle.Task; }
        await _cancelStop.Value.ConfigureAwait(false); await idle.ConfigureAwait(false);
        Task abort;
        lock (_gate) { _closingAbort = true; abort = _cancelAbort.IsValueCreated ? _cancelAbort.Value : Task.CompletedTask; }
        await abort.ConfigureAwait(false);
        _device.Release(this); _stopped.TrySetResult();
    }
    private async Task DisposeCoreAsync()
    {
        await _stop.Value.ConfigureAwait(false);
        lock (_gate) _disposed = true;
        _stopCancellation.Dispose(); _abortCancellation.Dispose();
    }
    private void Enter(bool opening = false)
    {
        lock (_gate)
        {
            // An operation racing a reported disconnect must keep that cause. Replacing a
            // transient disconnect with ResourceFailure would incorrectly block reconnect.
            if (_disposed)
                throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            if (_faulted && _failure.Task.IsCompletedSuccessfully)
                throw new CommunicationTransportException(_failure.Task.Result);
            if (_stopping || _faulted || _active || (opening ? _opened : !_online))
                throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            if (opening) _opened = true;
            _active = true; _idle = Signal();
        }
    }
    private void Exit() { lock (_gate) { _active = false; _idle.TrySetResult(); } }
    private void FailBefore(SimulatorFault? step)
    { if (step?.FailureBefore is { } kind) { ReportFailure(kind); throw new CommunicationTransportException(kind); } }
    private void CheckCancellation(CancellationToken caller)
    {
        caller.ThrowIfCancellationRequested();
        lock (_gate) if (_stopping || _faulted) throw new CommunicationTransportException(CommunicationFailureKind.TransientTransport);
    }
    private async Task DelayAsync(SimulatorFault? step, CancellationToken caller)
    {
        if (step is null || step.Delay == TimeSpan.Zero) return;
        if (step.Cancellation == SimulatorDelayCancellation.Uninterruptible)
        { await Task.Delay(step.Delay, _clock, CancellationToken.None).ConfigureAwait(false); return; }
        using var linked = step.Cancellation == SimulatorDelayCancellation.UntilAbort
            ? CancellationTokenSource.CreateLinkedTokenSource(_abortCancellation.Token)
            : CancellationTokenSource.CreateLinkedTokenSource(caller, _stopCancellation.Token, _abortCancellation.Token);
        try { await Task.Delay(step.Delay, _clock, linked.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (caller.IsCancellationRequested) { throw new OperationCanceledException(caller); }
    }
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static TaskCompletionSource Completed() { var signal = Signal(); signal.SetResult(); return signal; }
}
