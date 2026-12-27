// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedPollingTests.Watchdog.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 新增轮询读取计时器测试 / Added read deadline timer tests
// 功能说明 / Description : 核对每次读取的计时器、超时通知和异步释放顺序。
//                          Checks how each poll arms, fires and drains its deadline timer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 验证迟到回调不会干扰下次读取，计时器故障会阻止发布。
//                          Verifies that stale callbacks cannot affect later reads and timer failures block publication.
// 关键约束 / Constraints : 手动推进时钟，观察驱动调用和额度，不依赖真实设备或系统调度时序。
//                          Advances a manual clock and observes driver calls and permits without field equipment or timing assumptions.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 通过会话、驱动和订阅端核对单次轮询的超时边界。
/// <para>Exercises read deadlines through the session, driver and subscription interfaces.</para>
/// </summary>
public sealed partial class CommunicationOwnedPollingTests
{
    /// <summary>
    /// 驱动开始前应设好单次时限，订阅者收到结果时计时器应已完成异步释放。
    /// <para>Arms a one-shot deadline before the driver starts and drains it before delivery.</para>
    /// </summary>
    /// <returns>在读数交付且额度归还后完成。 / Completes after delivery and release of the permit.</returns>
    [TestMethod]
    public async Task SuccessfulReadDrainsItsOneShotTimerBeforeDelivery()
    {
        var clock = new WatchdogClock();
        await using var h = new Harness(timeProvider: clock);
        await h.Start();
        var sub = h.Subscribe();
        await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var timer = clock.Timers.Single();
        Assert.AreEqual(ReadTimeout, timer.Due);
        Assert.AreEqual(Timeout.InfiniteTimeSpan, timer.Period);
        Assert.AreEqual(0, timer.AsyncDisposals);

        h.Driver.ReadGate.Release();
        Assert.AreEqual(0L, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Sequence);
        Assert.AreEqual(1, timer.AsyncDisposals);
        Assert.AreEqual(0, timer.SyncDisposals);
        Assert.IsTrue(timer.Drained);
        await WaitUntil(() => h.Budget.GetSnapshot().Active == 0);
        Assert.IsFalse(h.Owner.FailureObserved.IsCompleted);
    }

    /// <summary>
    /// 第二次读取已进入驱动后再触发上一次的计时回调，不能取消新调用或丢弃读数。
    /// <para>Dispatches a retired callback during the next read and checks cancellation and delivery.</para>
    /// </summary>
    /// <returns>在两次读数按序交付后完成。 / Completes once both readings arrive in sequence.</returns>
    [TestMethod]
    public async Task DisarmedDeadlineCannotCancelTheNextRead()
    {
        var clock = new WatchdogClock();
        await using var h = new Harness(timeProvider: clock);
        var second = new Gate();
        h.Driver.SecondReadGate = second;
        await h.Start();
        var sub = h.Subscribe();
        h.Driver.ReadGate.Release();
        Assert.AreEqual(0L, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Sequence);
        var retired = clock.Timers.Single();
        Assert.IsTrue(retired.Drained);

        clock.Time.Advance(Interval);
        await second.Reached.WaitAsync(Deadline);
        Assert.AreEqual(2, clock.Creations);
        retired.Fire();
        Assert.IsFalse(h.Driver.SecondReadToken.IsCancellationRequested);
        Assert.IsFalse(h.Owner.FailureObserved.IsCompleted);
        second.Release();
        Assert.AreEqual(1L, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Sequence);
        Assert.IsTrue(clock.Timers.Last().Drained);
        Assert.IsFalse(h.Owner.FailureObserved.IsCompleted);
    }

    /// <summary>
    /// 无法建立时限时禁止调用驱动，停止后必须归还读取额度。
    /// <para>Fails closed without invoking the driver if the timer cannot be created.</para>
    /// </summary>
    /// <returns>在故障停止且资源释放后完成。 / Completes when the failed session has released its resources.</returns>
    [TestMethod]
    public async Task TimerCreationFailureStopsBeforeDriverEntry()
    {
        var clock = new WatchdogClock(failCreation: true);
        await AssertWatchdogFailure(clock, CommunicationSessionFailure.ReadFailed, 0);
        Assert.AreEqual(0, clock.Timers.Count);
    }

    /// <summary>
    /// 计时器尚未退出时，即使已到下个轮询周期，也要保留额度并暂缓交付。
    /// <para>Retains the permit and withholds the sample across a poll tick while disposal is pending.</para>
    /// </summary>
    /// <returns>在计时器退出且下一次读取恢复后完成。 / Completes after the timer drains and polling resumes.</returns>
    [TestMethod]
    public async Task PendingTimerDisposalHoldsPermitDeliveryAndNextPoll()
    {
        var drain = new Gate();
        var clock = new WatchdogClock(holdDrain: drain);
        await using var h = new Harness(timeProvider: clock);
        var second = new Gate();
        h.Driver.SecondReadGate = second;
        await h.Start();
        var sub = h.Subscribe();
        var pending = sub.ReadAsync();
        try
        {
            h.Driver.ReadGate.Release();
            await Task.WhenAny(drain.Reached, pending).WaitAsync(Deadline);
            Assert.IsTrue(drain.Reached.IsCompletedSuccessfully);
            clock.Time.Advance(Interval);
            Assert.IsFalse(pending.IsCompleted);
            Assert.IsFalse(second.Reached.IsCompleted);
            Assert.AreEqual(1, h.Driver.Reads);
            Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
            Assert.IsTrue(h.Owner.GetPollingSnapshot() is { Reading: true, Attempts: 1, PublishedSamples: 0 });
        }
        finally { drain.Release(); }

        Assert.AreEqual(0L, (await pending.WaitAsync(Deadline)).Samples.Single().Sequence);
        await second.Reached.WaitAsync(Deadline);
        second.Release();
        Assert.AreEqual(1L, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Sequence);
        await WaitUntil(() => h.Budget.GetSnapshot().Active == 0);
    }

    /// <summary>
    /// 创建计时器时同步触发的超时通知也必须在驱动调用前生效。
    /// <para>Honors expiry dispatched inline by the timer factory before driver entry.</para>
    /// </summary>
    /// <returns>在超时计时器和会话都退出后完成。 / Completes after both the expired timer and session drain.</returns>
    [TestMethod]
    public async Task DeadlineFiredInsideCreateTimerPreventsDriverEntry()
    {
        var clock = new WatchdogClock(fireOnCreate: true);
        await AssertWatchdogFailure(clock, CommunicationSessionFailure.ReadTimedOut, 0);
        Assert.IsTrue(clock.Timers.Single().Drained);
    }

    /// <summary>
    /// 驱动已返回有效值时，计时器释放失败仍要丢弃读数并停止会话。
    /// <para>Discards a valid driver result and stops the session if async timer disposal fails.</para>
    /// </summary>
    /// <returns>在验证读取退出且没有发布后完成。 / Completes after checking that the read ended without delivery.</returns>
    [TestMethod]
    public async Task TimerDisposalFailureDiscardsResultAndReleasesPermit()
    {
        var clock = new WatchdogClock(failDisposal: true);
        await AssertWatchdogFailure(clock, CommunicationSessionFailure.ReadFailed, 1);
        Assert.AreEqual(1, clock.Timers.Single().AsyncDisposals);
    }

    private static async Task AssertWatchdogFailure(WatchdogClock clock, CommunicationSessionFailure reason, int expectedReads)
    {
        await using var h = new Harness(timeProvider: clock);
        // [AI-Note] 即使实现错误地调用驱动，也让它返回，通过调用计数定位错误，避免等待门闩超时。
        // [AI-Note] An unexpected driver call must return so the count exposes it without a gate timeout.
        h.Driver.ReadGate.Release();
        await h.Owner.StartAsync();
        Assert.AreEqual(reason, await h.Owner.FailureObserved.WaitAsync(Deadline));
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(reason, error.Failure);
        Assert.AreEqual(1, clock.Creations);
        Assert.AreEqual(expectedReads, h.Driver.Reads);
        Assert.IsTrue(h.Owner.GetPollingSnapshot() is { Reading: false, PublishedBatches: 0, PublishedSamples: 0 });
        Assert.IsTrue(h.Budget.GetSnapshot() is { Active: 0, SynchronousActive: 0, Waiting: 0 });
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.IsFalse(h.Driver.UnsafeDispose);
    }

    private sealed class WatchdogClock(bool failCreation = false, bool fireOnCreate = false,
        bool failDisposal = false, Gate? holdDrain = null) : TimeProvider
    {
        private int _creations;
        internal ManualCommunicationTimeProvider Time { get; } = new();
        internal ConcurrentQueue<WatchdogTimer> Timers { get; } = new();
        internal int Creations => Volatile.Read(ref _creations);

        /// <inheritdoc />
        public override long TimestampFrequency => Time.TimestampFrequency;

        /// <inheritdoc />
        public override long GetTimestamp() => Time.GetTimestamp();

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => Time.GetUtcNow();

        /// <inheritdoc />
        /// <remarks>
        /// 仅拦截读取时限，轮询节拍与会话启停仍由同一个手动时钟调度。
        /// <para>Only read deadlines are intercepted. The same manual clock schedules polling and lifecycle timers.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">模拟读取计时器创建失败。 / Simulates failure to create a read timer.</exception>
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            if (dueTime != ReadTimeout) return Time.CreateTimer(callback, state, dueTime, period);
            Interlocked.Increment(ref _creations);
            if (failCreation) throw new InvalidOperationException("Read timer unavailable.");
            var timer = new WatchdogTimer(Time.CreateTimer(callback, state, dueTime, period),
                callback, state, dueTime, period, holdDrain, failDisposal);
            Timers.Enqueue(timer);
            if (fireOnCreate) timer.Fire();
            return timer;
        }
    }

    private sealed class WatchdogTimer(ITimer inner, TimerCallback callback, object? state,
        TimeSpan due, TimeSpan period, Gate? holdDrain, bool failDisposal) : ITimer
    {
        private int _syncDisposals, _asyncDisposals;
        internal TimeSpan Due { get; } = due;
        internal TimeSpan Period { get; } = period;
        internal int SyncDisposals => Volatile.Read(ref _syncDisposals);
        internal int AsyncDisposals => Volatile.Read(ref _asyncDisposals);
        internal bool Drained { get; private set; }

        // [AI-Note] 模拟时钟已将回调排入队列，释放后仍可能收到这个回调。
        // [AI-Note] Replay a callback that the clock could have queued before disposal.
        internal void Fire() => callback(state);

        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period) => inner.Change(dueTime, period);

        /// <inheritdoc />
        public void Dispose()
        {
            Interlocked.Increment(ref _syncDisposals);
            inner.Dispose();
        }

        /// <inheritdoc />
        /// <remarks>
        /// 手动时钟停止调度后，可暂停模拟回调退出，使测试能检查额度和交付顺序。
        /// <para>After disarming the manual timer, hold the drain to inspect permit ownership and delivery.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">模拟异步释放失败。 / Simulates an asynchronous disposal failure.</exception>
        public async ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref _asyncDisposals);
            await inner.DisposeAsync();
            if (holdDrain is not null) await holdDrain.WaitAsync(CancellationToken.None);
            if (failDisposal) throw new InvalidOperationException("Read timer failed to drain.");
            Drained = true;
        }
    }
}
