namespace WinUI.DFUI.Communication.TestKit;

/// <summary>Explicit clock advancement for contract deadlines only, not real-time soak evidence.</summary>
public sealed class ManualCommunicationTimeProvider : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<ManualTimer> _timers = [];
    private long _ticks;
    private int _creations;
    private readonly List<(int Minimum, TaskCompletionSource Signal)> _waiters = [];
    private readonly List<(TimeSpan Due, TaskCompletionSource Signal)> _dueWaiters = [];
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    public override long GetTimestamp() { lock (_gate) return _ticks; }
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(GetTimestamp());
    public int PendingTimers { get { lock (_gate) return _timers.Count(t => t.Due is not null); } }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var timer = new ManualTimer(this, callback, state);
        lock (_gate)
        {
            timer.Change(dueTime, period); _timers.Add(timer); _creations++;
            foreach (var waiter in _waiters.Where(w => w.Minimum <= _creations).ToArray())
            { _waiters.Remove(waiter); waiter.Signal.TrySetResult(); }
            foreach (var waiter in _dueWaiters.Where(w => w.Due == dueTime).ToArray())
            { _dueWaiters.Remove(waiter); waiter.Signal.TrySetResult(); }
        }
        return timer;
    }

    public Task WaitForTimerScheduledAsync(TimeSpan dueTime, CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_timers.Any(timer => timer.Due == _ticks + dueTime.Ticks)) return Task.CompletedTask;
            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _dueWaiters.Add((dueTime, signal));
            return signal.Task.WaitAsync(cancellationToken);
        }
    }

    public Task WaitForTimerCreationsAsync(int minimum, CancellationToken cancellationToken = default)
    {
        if (minimum < 1) throw new ArgumentOutOfRangeException(nameof(minimum));
        lock (_gate)
        {
            if (_creations >= minimum) return Task.CompletedTask;
            var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.Add((minimum, signal));
            return signal.Task.WaitAsync(cancellationToken);
        }
    }

    public void Advance(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        var callbacks = new List<(TimerCallback Callback, object? State)>();
        lock (_gate)
        {
            _ticks = checked(_ticks + elapsed.Ticks);
            foreach (var timer in _timers)
                while (timer.Due is { } due && due <= _ticks)
                {
                    callbacks.Add((timer.Callback, timer.State));
                    timer.Due = timer.Period is { } period ? checked(due + period) : null;
                }
        }
        foreach (var callback in callbacks) callback.Callback(callback.State);
    }

    /// <summary>Models timer dispatch lag; elapsed deadlines must not become successful startup.</summary>
    public void ElapseWithoutRunningTimers(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(elapsed));
        lock (_gate) _ticks = checked(_ticks + elapsed.Ticks);
    }

    private sealed class ManualTimer(ManualCommunicationTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        private bool _disposed;
        internal TimerCallback Callback { get; } = callback;
        internal object? State { get; } = state;
        internal long? Due { get; set; }
        internal long? Period { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            if (dueTime < TimeSpan.Zero && dueTime != Timeout.InfiniteTimeSpan) throw new ArgumentOutOfRangeException(nameof(dueTime));
            if (period < TimeSpan.Zero && period != Timeout.InfiniteTimeSpan) throw new ArgumentOutOfRangeException(nameof(period));
            lock (owner._gate)
            {
                if (_disposed) return false;
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : checked(owner._ticks + dueTime.Ticks);
                Period = period <= TimeSpan.Zero ? null : period.Ticks;
                return true;
            }
        }
        public void Dispose() { lock (owner._gate) { _disposed = true; Due = null; owner._timers.Remove(this); } }
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}
