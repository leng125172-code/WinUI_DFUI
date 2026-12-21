// ============================================================================
// 文件名称 / File Name   : CommunicationMessageInboxTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationMessageInbox 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationMessageInbox.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 通过独立用例核对消息接收和投递。
//                          Checks message reception and delivery using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationMessageInbox 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationMessageInbox.</para>
/// </summary>
[TestClass]
public sealed class CommunicationMessageInboxTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, string route, long sequence,
        int payloadBytes = 1) => new(session, route, sequence, new byte[payloadBytes], Received);

    /// <summary>
    /// 在 CommunicationMessageInbox 场景下核对 <c>snapshot.RejectedCapacity</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Full Buffer Rejects Newest Without Overwriting Or Advancing Its Route Sequence by comparing <c>snapshot.RejectedCapacity</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FullBufferRejectsNewestWithoutOverwritingOrAdvancingItsRouteSequence()
    {
        var session = Session();
        await using var inbox = new CommunicationMessageInbox(session, new(maximumMessages: 1));
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "events", 1)));
        Assert.AreEqual(CommunicationMessageAdmission.BufferFull, inbox.TryOffer(Message(session, "events", 2)));
        var first = await inbox.ReadAsync();
        Assert.AreEqual(1L, first.Messages.Single().Sequence);
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "events", 2)));
        Assert.AreEqual(2L, (await inbox.ReadAsync()).Messages.Single().Sequence);
        var snapshot = inbox.GetSnapshot();
        Assert.AreEqual(2L, snapshot.Accepted);
        Assert.AreEqual(2L, snapshot.Delivered);
        Assert.AreEqual(1L, snapshot.RejectedCapacity);
    }

    /// <summary>
    /// 验证 CommunicationMessageInboxTests 的场景 ByteBudgetAndRouteCapacityAreIndependentAndReleaseBufferBytesOnRead，核对触发条件和可观察结果。
    /// <para>Checks that byte Budget And Route Capacity Are Independent And Release Buffer Bytes On Read.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ByteBudgetAndRouteCapacityAreIndependentAndReleaseBufferBytesOnRead()
    {
        var session = Session();
        var first = Message(session, "a", 0, 2);
        await using var inbox = new CommunicationMessageInbox(session,
            new(maximumMessages: 4, maximumBufferedBytes: (int)first.PayloadSizeBytes, maximumRoutes: 1));
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(first));
        Assert.AreEqual(CommunicationMessageAdmission.BufferFull, inbox.TryOffer(Message(session, "a", 1, 2)));
        Assert.AreEqual(CommunicationMessageAdmission.RouteCapacityFull, inbox.TryOffer(Message(session, "b", 0)));
        Assert.AreEqual(CommunicationMessageAdmission.MessageTooLarge, inbox.TryOffer(Message(session, "a", 1, 3)));
        Assert.AreEqual(first.PayloadSizeBytes, inbox.GetSnapshot().BufferedBytes);
        Assert.AreEqual(1, (await inbox.ReadAsync()).Messages.Count);
        Assert.AreEqual(0L, inbox.GetSnapshot().BufferedBytes);
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "a", 1, 2)));
    }

    /// <summary>
    /// 在 CommunicationMessageInbox 场景下核对 <c>inbox.GetSnapshot().RejectedOldSequence</c>，期望结果为 <c>2L</c>。
    /// <para>Checks that Old Or Other Generation Messages Cannot Pollute The Current Session by comparing <c>inbox.GetSnapshot().RejectedOldSequence</c> with <c>2L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OldOrOtherGenerationMessagesCannotPolluteTheCurrentSession()
    {
        var session = Session();
        var other = new CommunicationSessionId(session.DeviceId, session.Generation + 1, Guid.NewGuid());
        await using var inbox = new CommunicationMessageInbox(session);
        Assert.AreEqual(CommunicationMessageAdmission.WrongSession, inbox.TryOffer(Message(other, "events", 1)));
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "events", 1)));
        Assert.AreEqual(CommunicationMessageAdmission.OldSequence, inbox.TryOffer(Message(session, "events", 1)));
        Assert.AreEqual(CommunicationMessageAdmission.OldSequence, inbox.TryOffer(Message(session, "events", 0)));
        Assert.AreEqual(1L, (await inbox.ReadAsync()).Messages.Single().Sequence);
        Assert.AreEqual(1L, inbox.GetSnapshot().RejectedWrongSession);
        Assert.AreEqual(2L, inbox.GetSnapshot().RejectedOldSequence);
    }

    /// <summary>
    /// 在 CommunicationMessageInbox 场景下核对 <c>inbox.GetSnapshot().UndeliveredOnDispose</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Complete Preserves Accepted Backlog Then Ends The Reader by comparing <c>inbox.GetSnapshot().UndeliveredOnDispose</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CompletePreservesAcceptedBacklogThenEndsTheReader()
    {
        var session = Session();
        await using var inbox = new CommunicationMessageInbox(session);
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "events", 0)));
        inbox.Complete();
        Assert.AreEqual(CommunicationMessageAdmission.Closed, inbox.TryOffer(Message(session, "events", 1)));
        var batch = await inbox.ReadAsync();
        Assert.IsFalse(batch.Completed);
        Assert.AreEqual(1, batch.Messages.Count);
        Assert.IsTrue((await inbox.ReadAsync()).Completed);
        Assert.AreEqual(0L, inbox.GetSnapshot().UndeliveredOnDispose);
    }

    /// <summary>
    /// 验证 CommunicationMessageInboxTests 的场景 DisposeWakesBlockedReaderAndAccountsForUndeliveredMessages，核对触发条件和可观察结果。
    /// <para>Checks that dispose Wakes Blocked Reader And Accounts For Undelivered Messages.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisposeWakesBlockedReaderAndAccountsForUndeliveredMessages()
    {
        var session = Session();
        var inbox = new CommunicationMessageInbox(session);
        var reader = inbox.ReadAsync();
        Assert.IsFalse(reader.IsCompleted);
        await inbox.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue((await reader).Completed);
        Assert.AreEqual(0, inbox.GetSnapshot().BufferedMessages);

        var second = new CommunicationMessageInbox(session);
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, second.TryOffer(Message(session, "events", 0)));
        await second.DisposeAsync();
        Assert.AreEqual(1L, second.GetSnapshot().UndeliveredOnDispose);
        Assert.AreEqual(CommunicationMessageAdmission.Closed, second.TryOffer(Message(session, "events", 1)));
    }

    /// <summary>
    /// 在 CommunicationMessageInbox 场景下核对 <c>(await inbox.ReadAsync()).Messages.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Cancelled Read Releases Single Reader Slot Without Discarding Messages by comparing <c>(await inbox.ReadAsync()).Messages.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelledReadReleasesSingleReaderSlotWithoutDiscardingMessages()
    {
        var session = Session();
        await using var inbox = new CommunicationMessageInbox(session);
        using var cancellation = new CancellationTokenSource();
        var read = inbox.ReadAsync(cancellationToken: cancellation.Token);
        Assert.ThrowsExactly<InvalidOperationException>(() => inbox.ReadAsync());
        await cancellation.CancelAsync();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(async () => await read);
        Assert.AreEqual(CommunicationMessageAdmission.Accepted, inbox.TryOffer(Message(session, "events", 0)));
        Assert.AreEqual(1, (await inbox.ReadAsync()).Messages.Count);
    }

    /// <summary>
    /// 验证 CommunicationMessageInboxTests 的场景 ConcurrentOfferAndDisposeAccountForEveryAcceptedMessage，核对触发条件和可观察结果。
    /// <para>Checks that concurrent Offer And Dispose Account For Every Accepted Message.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConcurrentOfferAndDisposeAccountForEveryAcceptedMessage()
    {
        for (var index = 0; index < 100; index++)
        {
            var session = Session();
            var inbox = new CommunicationMessageInbox(session);
            using var ready = new ManualResetEventSlim(false);
            var offer = Task.Run(() => { ready.Wait(); return inbox.TryOffer(Message(session, "events", 0)); });
            var dispose = Task.Run(async () => { ready.Wait(); await inbox.DisposeAsync(); });
            ready.Set();
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(offer, dispose);
            var snapshot = inbox.GetSnapshot();
            Assert.AreEqual(0, snapshot.BufferedMessages);
            Assert.AreEqual(snapshot.Accepted, snapshot.Delivered + snapshot.UndeliveredOnDispose);
            Assert.AreEqual(offer.Result == CommunicationMessageAdmission.Accepted ? 1L : 0L, snapshot.Accepted);
            Assert.AreEqual(CommunicationMessageAdmission.Closed, inbox.TryOffer(Message(session, "events", 1)));
        }
    }
}
