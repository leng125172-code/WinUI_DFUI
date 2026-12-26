// ============================================================================
// 文件名称 / File Name   : CommunicationDeliveredSampleLifetimeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 核对调用方放下读取结果后，空闲订阅能否释放已交付的样本。
//                          Check that idle subscriptions release delivered samples after the caller drops the result.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 验证缓冲读取、挂起读取和会话切换后的对象寿命及单读者约束。
//                          Verify object lifetime and single-reader ownership across buffered reads, waits and session changes.
// 关键约束 / Constraints : 只通过公开接口观察内存样本，回收检查前不再次读取或释放订阅。
//                          Observe in-memory samples through public APIs. Do not read again or dispose before collection.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 调用方不再持有的采样结果应可回收，尚未结束的读取仍由订阅负责。
/// <para>Discarded results should be collectible while the subscription still owns any unfinished read.</para>
/// </summary>
[TestClass]
public sealed class CommunicationDeliveredSampleLifetimeTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 检查订阅保留期间上一批的样本和值能否回收，随后验证原订阅仍能接收数据。
    /// <para>Check that both the sample and its value can be collected before reusing the same subscription.</para>
    /// </summary>
    /// <param name="waitFirst">先挂起读取再发布，或先入缓冲再读取。 / Start a waiting read or read an already buffered sample.</param>
    /// <param name="replaceSession">回收前是否原地切换到下一代连接。 / Whether to replace the connection in place before collection.</param>
    /// <returns>等待交付、回收检查和后续读取完成。 / Awaits delivery, collection checks and a follow-up read.</returns>
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public async Task IdleSubscriptionReleasesDiscardedDelivery(bool waitFirst, bool replaceSession)
    {
        await using var hub = new CommunicationSampleHub();
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var subscription = stream.TrySubscribe().Subscription!;
        var discarded = await DeliverAndForget(stream, subscription, session, waitFirst);
        if (replaceSession)
        {
            session = new("D", 2, Guid.NewGuid());
            Assert.AreEqual(CommunicationSampleSessionChange.Replaced, stream.TryReplaceSession(session));
        }

        // [AI-Note] 连续让出线程仍可能抢在发布线程退栈前完成所有检查。用计时器分隔五次回收，
        // 不触发新读取、快照、换代或释放。仅本测试主动回收，负载程序沿用自然回收。
        // [AI-Note] Consecutive yields can finish before the publisher unwinds. Space five collections with timers.
        // No new read, snapshot, reset or disposal intervenes. Only this test forces GC, never the load probe.
        for (int attempt = 0; attempt < 5; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10 << attempt)).ConfigureAwait(false);
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
            if (!Alive(discarded.Sample) && !Alive(discarded.Value)) break;
        }
        Assert.IsFalse(Alive(discarded.Sample), "The idle subscription retained a delivered sample.");
        Assert.IsFalse(Alive(discarded.Value), "The idle subscription retained the discarded binary value.");
        GC.KeepAlive(subscription);
        var idle = subscription.GetSnapshot();
        Assert.AreEqual(session, idle.Session);
        Assert.AreEqual(1L, idle.Delivered);
        Assert.AreEqual(0, idle.BufferedSamples);
        Assert.AreEqual(0L, idle.BufferedBytes);
        Assert.IsFalse(idle.Reading);
        Assert.AreEqual(1, hub.GetSnapshot().Subscriptions);

        var next = new CommunicationSample(session, "A", replaceSession ? 0 : 2, CommunicationQuality.Good,
            CommunicationValue.FromInt64(42), DateTimeOffset.UtcNow);
        Assert.AreEqual(1, stream.Publish(new(session, [next])).AcceptedSamples);
        var result = await subscription.ReadAsync().WaitAsync(Deadline);
        Assert.AreSame(next, result.Samples.Single());
        Assert.AreEqual(2L, result.Statistics.Delivered);
    }

    // [AI-Note] 样本、读取任务和返回结果都限制在独立方法内，调用方只拿到弱引用。
    // [AI-Note] Keep the sample, read task and result in a separate method. Only weak references escape.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<(WeakReference<CommunicationSample> Sample, WeakReference<CommunicationValue> Value)>
        DeliverAndForget(CommunicationSampleStream stream, CommunicationSampleSubscription subscription,
            CommunicationSessionId session, bool waitFirst)
    {
        var pending = waitFirst ? subscription.ReadAsync() : null;
        if (pending != null) Assert.IsFalse(pending.IsCompleted);
        var value = CommunicationValue.FromBytes(new byte[32 * 1024]);
        var sample = new CommunicationSample(session, "A", 1, CommunicationQuality.Good, value, DateTimeOffset.UtcNow);
        Assert.AreEqual(1, stream.Publish(new(session, [sample])).AcceptedSamples);
        var delivery = await (pending ?? subscription.ReadAsync()).WaitAsync(Deadline);
        Assert.AreSame(sample, delivery.Samples.Single());
        return (new(sample), new(value));
    }

    // [AI-Note] 在下一轮回收前退出取目标的方法，避免临时强引用跨越两轮回收。
    // [AI-Note] End the target lookup before another collection so its temporary strong reference cannot span passes.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool Alive<T>(WeakReference<T> reference) where T : class => reference.TryGetTarget(out _);

    /// <summary>
    /// 已完成和已取消的读取均不能解除下一位读者的独占权，停机应等待最后一次读取结束。
    /// <para>A previous delivery or cancellation cannot release a subsequent reader. Shutdown waits for the last read.</para>
    /// </summary>
    /// <returns>等待跨代取消、挂起读取及订阅资源释放。 / Awaits cancellation across generations, a pending read and reservation release.</returns>
    [TestMethod]
    public async Task CancelledReadAcrossSessionChangeDoesNotReleaseTheNextReader()
    {
        await using var hub = new CommunicationSampleHub();
        var first = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var stream = hub.TryCreateStream(first, ["A"]).Stream!;
        await using var subscription = stream.TrySubscribe().Subscription!;
        await DeliverAndForget(stream, subscription, first, waitFirst: true);
        using var cancel = new CancellationTokenSource();
        var pending = subscription.ReadAsync(cancellationToken: cancel.Token);
        var next = new CommunicationSessionId("D", 2, Guid.NewGuid());
        Assert.AreEqual(CommunicationSampleSessionChange.Replaced, stream.TryReplaceSession(next));
        Assert.ThrowsExactly<InvalidOperationException>(() => subscription.ReadAsync());
        cancel.Cancel();
        try
        {
            await pending.WaitAsync(Deadline);
            Assert.Fail("A cancelled cross-generation read delivered data.");
        }
        catch (OperationCanceledException error) when (error.CancellationToken == cancel.Token) { }

        var last = subscription.ReadAsync();
        Assert.IsFalse(last.IsCompleted);
        Assert.ThrowsExactly<InvalidOperationException>(() => subscription.ReadAsync());
        await hub.DisposeAsync().AsTask().WaitAsync(Deadline);
        Assert.IsTrue(last.IsCompletedSuccessfully);
        var terminal = await last;
        Assert.IsTrue(terminal.Completed);
        Assert.AreEqual(next, terminal.Session);
        Assert.AreEqual(0, terminal.Samples.Count);
        Assert.IsFalse(subscription.GetSnapshot().Reading);
        Assert.AreEqual(0, hub.GetSnapshot().Subscriptions);
        Assert.AreEqual(0L, hub.GetSnapshot().ReservedBufferBytes);
    }

    /// <summary>
    /// 取消与发布无论谁先完成，每个已接纳的样本都只能取走一次，后续读取仍能被唤醒。
    /// <para>Deliver each accepted sample exactly once and wake the next reader in both orders and in a race.</para>
    /// </summary>
    /// <param name="order">0 先取消，1 先交付，2 并发。 / Cancel first (0), deliver first (1), or race (2).</param>
    /// <returns>等待发布、取消和后续读取。 / Awaits publication, cancellation and the following read.</returns>
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task CancellationAndPublicationKeepOneDeliveryAndTheNextWake(int order)
    {
        await using var hub = new CommunicationSampleHub();
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var subscription = stream.TrySubscribe().Subscription!;
        for (var index = 0; index < 64; index++)
        {
            using var cancel = new CancellationTokenSource();
            var pending = subscription.ReadAsync(cancellationToken: cancel.Token);
            Assert.IsFalse(pending.IsCompleted);
            var first = new CommunicationSample(session, "A", 2 * index, CommunicationQuality.Good,
                CommunicationValue.FromInt64(index), DateTimeOffset.UtcNow);
            // [AI-Note] 每轮最多安排一个取消任务，完成后才开始下一轮。并发时允许任一方先到。
            // [AI-Note] Join the single cancellation task before the next round. Either side may win the race.
            if (order == 0) cancel.Cancel();
            var cancellation = order == 2 ? Task.Run(cancel.Cancel) : Task.CompletedTask;
            Assert.AreEqual(1, stream.Publish(new(session, [first])).AcceptedSamples);
            await cancellation.WaitAsync(Deadline);
            CommunicationSampleReadResult delivery;
            try
            {
                delivery = await pending.WaitAsync(Deadline);
                Assert.AreNotEqual(0, order);
            }
            catch (OperationCanceledException ex) when (ex.CancellationToken == cancel.Token)
            {
                Assert.AreNotEqual(1, order);
                delivery = await subscription.ReadAsync().WaitAsync(Deadline);
            }
            if (order == 1) cancel.Cancel();
            Assert.AreSame(first, delivery.Samples.Single());

            var next = subscription.ReadAsync();
            Assert.IsFalse(next.IsCompleted);
            var second = new CommunicationSample(session, "A", 2 * index + 1, CommunicationQuality.Good,
                CommunicationValue.FromInt64(-index), DateTimeOffset.UtcNow);
            Assert.AreEqual(1, stream.Publish(new(session, [second])).AcceptedSamples);
            Assert.AreSame(second, (await next.WaitAsync(Deadline)).Samples.Single());
            Assert.AreSame(first, delivery.Samples.Single());
            var state = subscription.GetSnapshot();
            Assert.AreEqual(2L * (index + 1), state.Offered);
            Assert.AreEqual(state.Offered, state.Delivered);
            Assert.AreEqual(0L, state.Coalesced + state.Dropped + state.BufferedSamples);
        }
    }
}
