using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

[Flags]
public enum ControlledSessionFaults { None = 0, Open = 1, Stop = 2, Abort = 4, Dispose = 8, StoppedSignal = 16, CancellationCallback = 32 }

public sealed record ControlledSessionSettings
{
    public bool HoldOpen { get; init; }
    public bool HoldStop { get; init; }
    public bool HoldStoppedSignal { get; init; }
    public bool HoldAbort { get; init; }
    public bool HoldDispose { get; init; }
    public bool HonorOpenCancellation { get; init; }
    public bool HoldCancellationCallback { get; init; }
    public ControlledSessionFaults Faults { get; init; }
}

/// <summary>Adversarial in-memory lifetime fixture; no sockets, SDK, authorization or real device IO.</summary>
public sealed class ControlledSessionLifetime : ICommunicationSessionLifetime
{
    private readonly ControlledSessionSettings _settings;
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentQueue<string> _events = new();
    private readonly TaskCompletionSource _openFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _opens, _stops, _aborts, _disposes, _activeOpen, _activeStop, _activeAbort, _activeDispose;
    private int _activeCancellationCallbacks;
    private CancellationTokenRegistration _registration;

    public ControlledSessionLifetime(ControlledSessionSettings? settings = null)
    {
        _settings = settings ?? new();
        if (!_settings.HoldOpen) OpenGate.Release();
        if (!_settings.HoldStop) StopGate.Release();
        if (!_settings.HoldAbort) AbortGate.Release();
        if (!_settings.HoldDispose) DisposeGate.Release();
        if (!_settings.HoldCancellationCallback) CancellationGate.Release();
    }

    public CommunicationScenarioGate OpenGate { get; } = new();
    public CommunicationScenarioGate StopGate { get; } = new();
    public CommunicationScenarioGate AbortGate { get; } = new();
    public CommunicationScenarioGate DisposeGate { get; } = new();
    public CommunicationScenarioGate CancellationGate { get; } = new();
    public Task Stopped => _stopped.Task;
    public Task OpenFinished => _openFinished.Task;
    public Task StopFinished => _stopFinished.Task;
    public int OpenCalls => Volatile.Read(ref _opens);
    public int StopCalls => Volatile.Read(ref _stops);
    public int AbortCalls => Volatile.Read(ref _aborts);
    public int DisposeCalls => Volatile.Read(ref _disposes);
    public int ActiveOpenCalls => Volatile.Read(ref _activeOpen);
    public int ActiveStopCalls => Volatile.Read(ref _activeStop);
    public int ActiveAbortCalls => Volatile.Read(ref _activeAbort);
    public int ActiveDisposeCalls => Volatile.Read(ref _activeDispose);
    public int ActiveCancellationCallbacks => Volatile.Read(ref _activeCancellationCallbacks);
    public IReadOnlyList<string> Events => Array.AsReadOnly(_events.ToArray());

    public void ConfirmStopped() => _stopped.TrySetResult();
    public void FailStopped() => _stopped.TrySetException(new InvalidOperationException("fixture-sensitive-driver-detail"));

    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _opens); Interlocked.Increment(ref _activeOpen); _events.Enqueue("open-enter");
        try
        {
            if (_settings.HoldCancellationCallback || _settings.Faults.HasFlag(ControlledSessionFaults.CancellationCallback))
                _registration = cancellationToken.UnsafeRegister(static state => ((ControlledSessionLifetime)state!).CancellationCallback(), this);
            await OpenGate.WaitAsync(_settings.HonorOpenCancellation ? cancellationToken : CancellationToken.None).ConfigureAwait(false);
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Open)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeOpen); _events.Enqueue("open-exit"); _openFinished.TrySetResult(); }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _stops); Interlocked.Increment(ref _activeStop); _events.Enqueue("stop-enter");
        try
        {
            await StopGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            if (_settings.Faults.HasFlag(ControlledSessionFaults.StoppedSignal)) FailStopped();
            else if (!_settings.HoldStoppedSignal) ConfirmStopped();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Stop)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeStop); _events.Enqueue("stop-exit"); _stopFinished.TrySetResult(); }
    }

    public void RequestAbort()
    {
        Interlocked.Increment(ref _aborts); Interlocked.Increment(ref _activeAbort); _events.Enqueue("abort-enter");
        try
        {
            // Deliberately tests a broken blocking interrupt implementation when HoldAbort is set.
            AbortGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Abort)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeAbort); _events.Enqueue("abort-exit"); }
    }

    public async ValueTask DisposeAsync()
    {
        Interlocked.Increment(ref _disposes); Interlocked.Increment(ref _activeDispose); _events.Enqueue("dispose-enter");
        try
        {
            await DisposeGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            _registration.Dispose();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Dispose)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeDispose); _events.Enqueue("dispose-exit"); }
    }

    private void CancellationCallback()
    {
        Interlocked.Increment(ref _activeCancellationCallbacks);
        try
        {
            CancellationGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.CancellationCallback))
                throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeCancellationCallbacks); }
    }
}

public sealed class ControlledSessionFactory(Func<CommunicationDeviceDefinition, CommunicationSessionId, ICommunicationSessionLifetime> create)
    : ICommunicationSessionFactory
{
    private int _calls;
    public int CreateCalls => Volatile.Read(ref _calls);
    public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
    { Interlocked.Increment(ref _calls); return create(definition, session); }
}
