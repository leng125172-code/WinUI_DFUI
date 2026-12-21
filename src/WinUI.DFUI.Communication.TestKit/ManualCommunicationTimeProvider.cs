// ============================================================================
// 文件名称 / File Name   : ManualCommunicationTimeProvider.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ManualCommunicationTimeProvider 中的测试时钟。
//                          Handles test time control in ManualCommunicationTimeProvider.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ManualCommunicationTimeProvider 的数据边界。
//                          Coordinates data exchanged with ManualCommunicationTimeProvider in TestKit.
// 关键约束 / Constraints : 手动推进时间时保持定时回调的执行顺序可核对。
//                          Keep callback order observable when advancing virtual time.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ManualCommunicationTimeProvider 中的测试时钟。
/// <para>Explicit clock advancement for contract deadlines only, not real-time soak evidence.</para>
/// </summary>
public sealed class ManualCommunicationTimeProvider : TimeProvider
{
    private readonly object _gate = new();
    private readonly List<ManualTimer> _timers = [];
    private long _ticks;
    private int _creations;
    private readonly List<(int Minimum, TaskCompletionSource Signal)> _waiters = [];
    private readonly List<(TimeSpan Due, TaskCompletionSource Signal)> _dueWaiters = [];
    /// <inheritdoc />
    /// <remarks>
    /// 由当前实例的 <c>TimeSpan.TicksPerSecond</c> 计算，读取时以 ManualCommunicationTimeProvider 的状态为准。
    /// <para>Derived from <c>TimeSpan.TicksPerSecond</c> in the current ManualCommunicationTimeProvider context.</para>
    /// </remarks>
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 在 ManualCommunicationTimeProvider 中核对 Get Timestamp 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the get timestamp scenario in ManualCommunicationTimeProvider within the supplied test conditions.</para>
    /// </remarks>
    public override long GetTimestamp() { lock (_gate) return _ticks; }
    /// <inheritdoc />
    /// <remarks>
    /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
    /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
    /// </remarks>
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(GetTimestamp());
    /// <summary>
    /// 由当前实例的 <c>t.Due is not null); } }</c> 计算，读取时以 ManualCommunicationTimeProvider 的状态为准。
    /// <para>Derived from <c>t.Due is not null); } }</c> in the current ManualCommunicationTimeProvider context.</para>
    /// </summary>
    public int PendingTimers { get { lock (_gate) return _timers.Count(t => t.Due is not null); } }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 在 ManualCommunicationTimeProvider 中核对 Create Timer 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the create timer scenario in ManualCommunicationTimeProvider within the supplied test conditions.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 ManualCommunicationTimeProvider 中核对 Wait For Timer Scheduled 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the wait for timer scheduled scenario in ManualCommunicationTimeProvider within the supplied test conditions.</para>
    /// </summary>
    /// <param name="dueTime">本次处理的 dueTime 字节区间，不得超出可用长度。 / Byte range for due time, bounded by the available length.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 ManualCommunicationTimeProvider 中核对 Wait For Timer Creations 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the wait for timer creations scenario in ManualCommunicationTimeProvider within the supplied test conditions.</para>
    /// </summary>
    /// <param name="minimum">传给 WaitForTimerCreationsAsync 的 int 输入。 / int input to WaitForTimerCreationsAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>minimum &lt; 1</c>。 / Rejected when a guard holds, including <c>minimum &lt; 1</c>.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 ManualCommunicationTimeProvider 中核对 Advance 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the advance scenario in ManualCommunicationTimeProvider within the supplied test conditions.</para>
    /// </summary>
    /// <param name="elapsed">本次处理的 elapsed 字节区间，不得超出可用长度。 / Byte range for elapsed, bounded by the available length.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>elapsed &lt; TimeSpan.Zero</c>。 / Rejected when a guard holds, including <c>elapsed &lt; TimeSpan.Zero</c>.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 ManualCommunicationTimeProvider 中核对 Elapse Without Running Timers 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Models timer dispatch lag; elapsed deadlines must not become successful startup.</para>
    /// </summary>
    /// <param name="elapsed">本次处理的 elapsed 字节区间，不得超出可用长度。 / Byte range for elapsed, bounded by the available length.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>elapsed &lt; TimeSpan.Zero</c>。 / Rejected when a guard holds, including <c>elapsed &lt; TimeSpan.Zero</c>.</exception>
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

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 ManualTimer 中核对 Change 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the change scenario in ManualTimer within the supplied test conditions.</para>
        /// </summary>
        /// <param name="dueTime">本次处理的 dueTime 字节区间，不得超出可用长度。 / Byte range for due time, bounded by the available length.</param>
        /// <param name="period">本次处理的 period 字节区间，不得超出可用长度。 / Byte range for period, bounded by the available length.</param>
        /// <returns>满足 Change 判定条件时为真。 / True when the change condition holds.</returns>
        /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>dueTime &lt; TimeSpan.Zero &amp;&amp; dueTime != Timeout.InfiniteTimeSpan</c>, <c>period &lt; TimeSpan.Zero &amp;&amp; period != Timeout.InfiniteTimeSpan</c>。 / Rejected when a guard holds, including <c>dueTime &lt; TimeSpan.Zero &amp;&amp; dueTime != Timeout.InfiniteTimeSpan</c>, <c>period &lt; TimeSpan.Zero &amp;&amp; period != Timeout.InfiniteTimeSpan</c>.</exception>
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
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() { lock (owner._gate) { _disposed = true; Due = null; owner._timers.Remove(this); } }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    }
}
