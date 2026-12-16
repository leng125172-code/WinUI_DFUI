namespace WinUI.DFUI.Communication;

public enum CommunicationIoKind { Asynchronous, SynchronousFallback }
public enum CommunicationIoAdmission { Granted, WaitQueueFull, Stopping }
public sealed record CommunicationIoAcquisition(CommunicationIoAdmission Admission, CommunicationIoLease? Lease);
public sealed record CommunicationIoBudgetSnapshot(bool Stopping, int Active, int SynchronousActive,
    int Waiting, int PeakActive, int PeakSynchronousActive, long Rejected);

public sealed class CommunicationIoBudgetOptions
{
    public CommunicationIoBudgetOptions(int maximumConcurrent = 8, int maximumSynchronous = 2, int maximumWaiters = 256)
    {
        if (maximumConcurrent is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(maximumConcurrent));
        if (maximumSynchronous < 1 || maximumSynchronous > maximumConcurrent) throw new ArgumentOutOfRangeException(nameof(maximumSynchronous));
        if (maximumWaiters is < 0 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumWaiters));
        MaximumConcurrent = maximumConcurrent; MaximumSynchronous = maximumSynchronous; MaximumWaiters = maximumWaiters;
    }
    public int MaximumConcurrent { get; }
    public int MaximumSynchronous { get; }
    public int MaximumWaiters { get; }
}

/// <summary>
/// Host-local bounded admission primitive, not automatic interception of driver IO. A caller must
/// retain each lease until actual IO and cancellation callbacks finish. Stop closes admission and
/// waits for real lease returns; it never forcibly returns permits or opens/closes a transport.
/// </summary>
public sealed class CommunicationIoBudget : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationIoBudgetOptions _options;
    private readonly LinkedList<Waiter> _waiters = [];
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _stopping;
    private int _active, _sync, _peak, _peakSync;
    private long _rejected;

    public CommunicationIoBudget(CommunicationIoBudgetOptions? options = null) => _options = options ?? new();

    public CommunicationIoBudgetSnapshot GetSnapshot()
    { lock (_gate) return new(_stopping, _active, _sync, _waiters.Count, _peak, _peakSync, _rejected); }

    public ValueTask<CommunicationIoAcquisition> AcquireAsync(CommunicationIoKind kind, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        cancellationToken.ThrowIfCancellationRequested();
        Waiter waiter;
        lock (_gate)
        {
            if (_stopping) { _rejected++; return ValueTask.FromResult(new CommunicationIoAcquisition(CommunicationIoAdmission.Stopping, null)); }
            if (CanGrant(kind)) return ValueTask.FromResult(Grant(kind));
            if (_waiters.Count == _options.MaximumWaiters)
            { _rejected++; return ValueTask.FromResult(new CommunicationIoAcquisition(CommunicationIoAdmission.WaitQueueFull, null)); }
            waiter = new(kind, cancellationToken); waiter.Node = _waiters.AddLast(waiter);
        }
        return AwaitWaiterAsync(waiter);
    }

    private async ValueTask<CommunicationIoAcquisition> AwaitWaiterAsync(Waiter waiter)
    {
        // Never run caller/driver code under the budget lock. Grant can win a cancellation race;
        // in that case the caller owns the real lease and must return it, even if it skips IO.
        var registration = waiter.Token.UnsafeRegister(_ => Cancel(waiter), null);
        try { return await waiter.Signal.Task.ConfigureAwait(false); }
        finally { await registration.DisposeAsync().ConfigureAwait(false); }
    }

    private void Cancel(Waiter waiter)
    {
        lock (_gate)
        {
            if (waiter.Node is null) return;
            _waiters.Remove(waiter.Node); waiter.Node = null;
            waiter.Signal.TrySetCanceled(waiter.Token);
        }
    }

    private bool CanGrant(CommunicationIoKind kind) => _active < _options.MaximumConcurrent &&
        (kind != CommunicationIoKind.SynchronousFallback || _sync < _options.MaximumSynchronous);

    private CommunicationIoAcquisition Grant(CommunicationIoKind kind)
    {
        _active++; if (kind == CommunicationIoKind.SynchronousFallback) _sync++;
        _peak = Math.Max(_peak, _active); _peakSync = Math.Max(_peakSync, _sync);
        return new(CommunicationIoAdmission.Granted, new(this, kind));
    }

    internal void Release(CommunicationIoKind kind)
    {
        lock (_gate)
        {
            _active--; if (kind == CommunicationIoKind.SynchronousFallback) _sync--;
            if (!_stopping)
            {
                var node = _waiters.First;
                while (node is not null)
                {
                    var next = node.Next; var waiter = node.Value;
                    if (CanGrant(waiter.Kind))
                    { _waiters.Remove(node); waiter.Node = null; waiter.Signal.TrySetResult(Grant(waiter.Kind)); }
                    node = next;
                }
            }
            if (_stopping && _active == 0) _drained.TrySetResult();
        }
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _stopping = true;
            foreach (var waiter in _waiters)
            { waiter.Node = null; _rejected++; waiter.Signal.TrySetResult(new(CommunicationIoAdmission.Stopping, null)); }
            _waiters.Clear();
            if (_active == 0) _drained.TrySetResult();
        }
        return _drained.Task.WaitAsync(cancellationToken);
    }
    public ValueTask DisposeAsync() => new(StopAsync());

    private sealed class Waiter(CommunicationIoKind kind, CancellationToken token)
    {
        public CommunicationIoKind Kind { get; } = kind;
        public CancellationToken Token { get; } = token;
        public TaskCompletionSource<CommunicationIoAcquisition> Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public LinkedListNode<Waiter>? Node;
    }
}

public sealed class CommunicationIoLease : IDisposable
{
    private readonly CommunicationIoBudget _owner;
    private readonly CommunicationIoKind _kind;
    private int _released;
    internal CommunicationIoLease(CommunicationIoBudget owner, CommunicationIoKind kind) { _owner = owner; _kind = kind; }
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _owner.Release(_kind); }
}
