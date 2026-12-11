using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

public sealed record ControlledWriteSessionSettings
{
    public ControlledSessionSettings? Lifetime { get; init; }
    public bool HoldWrite { get; init; }
    public bool HoldWriteCancellationCallback { get; init; }
    public bool ReleaseWriteOnAbort { get; init; }
    public bool ReleaseCallbackOnAbort { get; init; }
    public bool FailWrite { get; init; }
    public bool FailWriteCancellationCallback { get; init; }
}

/// <summary>In-memory lifetime + write fixture. Counters/ACKs are simulated, not device evidence.</summary>
public sealed class ControlledWriteSession : ICommunicationSessionLifetime, ICommunicationWriteExecutor
{
    private readonly ControlledWriteSessionSettings _settings;
    private readonly ConcurrentQueue<string> _events = new();
    private readonly TaskCompletionSource _writeFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _writes, _activeWrites, _activeCallbacks, _unsafeStop, _unsafeDispose, _abortRequested;

    public ControlledWriteSession(ControlledWriteSessionSettings? settings = null)
    {
        _settings = settings ?? new(); Lifetime = new(_settings.Lifetime);
        if (!_settings.HoldWrite) WriteGate.Release();
        if (!_settings.HoldWriteCancellationCallback) WriteCancellationGate.Release();
    }
    public ControlledSessionLifetime Lifetime { get; }
    public CommunicationScenarioGate WriteGate { get; } = new();
    public CommunicationScenarioGate WriteCancellationGate { get; } = new();
    public Task WriteFinished => _writeFinished.Task;
    public int Writes => Volatile.Read(ref _writes);
    public int ActiveWrites => Volatile.Read(ref _activeWrites);
    public int ActiveWriteCallbacks => Volatile.Read(ref _activeCallbacks);
    public bool StopOverlappedWrite => Volatile.Read(ref _unsafeStop) != 0;
    public bool DisposeOverlappedWrite => Volatile.Read(ref _unsafeDispose) != 0;
    public IReadOnlyList<string> Events => Array.AsReadOnly(_events.ToArray());
    public Task Stopped => Lifetime.Stopped;
    public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
    public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _writes); Interlocked.Increment(ref _activeWrites); _events.Enqueue("write-enter");
        try
        {
            if (_settings.HoldWriteCancellationCallback || _settings.FailWriteCancellationCallback)
                cancellationToken.UnsafeRegister(static state => ((ControlledWriteSession)state!).WriteCancelled(), this);
            if (!attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys)) return;
            await WriteGate.WaitAsync(CancellationToken.None).ConfigureAwait(false); // Deliberately ignore cancellation until released.
            // An abort may release the controlled call, but that release is not a device ACK.
            if (Volatile.Read(ref _abortRequested) != 0) return;
            if (_settings.FailWrite) throw new InvalidOperationException("fixture-sensitive-write-detail");
            foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
        }
        finally { Interlocked.Decrement(ref _activeWrites); _events.Enqueue("write-exit"); _writeFinished.TrySetResult(); }
    }
    public void RequestAbort()
    {
        _events.Enqueue("abort"); Volatile.Write(ref _abortRequested, 1); Lifetime.RequestAbort();
        if (_settings.ReleaseWriteOnAbort) WriteGate.Release();
        if (_settings.ReleaseCallbackOnAbort) WriteCancellationGate.Release();
    }
    public async Task StopAsync(CancellationToken token)
    {
        if (ActiveWrites != 0 || ActiveWriteCallbacks != 0) Interlocked.Exchange(ref _unsafeStop, 1);
        _events.Enqueue("stop-enter"); await Lifetime.StopAsync(token).ConfigureAwait(false); _events.Enqueue("stop-exit");
    }
    public async ValueTask DisposeAsync()
    {
        if (ActiveWrites != 0 || ActiveWriteCallbacks != 0) Interlocked.Exchange(ref _unsafeDispose, 1);
        _events.Enqueue("dispose"); await Lifetime.DisposeAsync().ConfigureAwait(false);
    }
    private void WriteCancelled()
    {
        Interlocked.Increment(ref _activeCallbacks); _events.Enqueue("callback-enter");
        try
        {
            WriteCancellationGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.FailWriteCancellationCallback) throw new InvalidOperationException("fixture-sensitive-write-callback");
        }
        finally { Interlocked.Decrement(ref _activeCallbacks); _events.Enqueue("callback-exit"); }
    }
}
