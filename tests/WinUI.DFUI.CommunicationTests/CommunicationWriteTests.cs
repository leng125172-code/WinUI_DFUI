// ============================================================================
// 文件名称 / File Name   : CommunicationWriteTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationWrite 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationWrite.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 将 CommunicationTests 的实际输出与场景预期比对。
//                          Compare the observed CommunicationTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationWrite 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationWrite.</para>
/// </summary>
[TestClass]
public sealed class CommunicationWriteTests
{
    private static CommunicationSessionId Session() => new("PLC", 1, Guid.NewGuid());
    private static CommunicationWriteRequest Request(params string[] points) => new(Session(), Guid.NewGuid(), "op", 7,
        points.Select(p => KeyValuePair.Create(p, CommunicationValue.FromInt64(1))));

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Request Keeps Correlation Precondition And An Immutable Snapshot by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void RequestKeepsCorrelationPreconditionAndAnImmutableSnapshot()
    {
        byte[] bytes = [1, 2];
        var source = new Dictionary<string, CommunicationValue> { ["A"] = CommunicationValue.FromBytes(bytes) };
        var session = Session(); var id = Guid.NewGuid();
        var request = new CommunicationWriteRequest(session, id, "operator-甲", 9, source);
        source.Clear(); bytes[0] = 9;
        var snapshot = (byte[])request.Changes["A"].ToObject(); snapshot[1] = 9;
        CollectionAssert.AreEqual(new byte[] { 1, 2 }, (byte[])request.Changes["A"].ToObject());
        Assert.AreEqual(session, request.Session);
        Assert.AreEqual(id, request.OperationId);
        Assert.AreEqual("operator-甲", request.Actor);
        Assert.AreEqual(9L, request.ExpectedRevision);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationValue>)request.Changes).Clear());
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Count And Utf8 Budgets Are Inclusive And Independent by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void CountAndUtf8BudgetsAreInclusiveAndIndependent()
    {
        var changes = new[] { KeyValuePair.Create("A", CommunicationValue.FromText("中😀")) };
        // PLC(3) + op(2) + A(1) + 中(3) + supplementary character(4).
        var request = new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, changes, new(1, 13));
        Assert.AreEqual(13, request.PayloadSizeBytes);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, changes, new(1, 12)));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null,
            new[] { changes[0], KeyValuePair.Create("B", CommunicationValue.FromBoolean(true)) }, new(1, 100)));
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Budget Includes Multibyte Actor Device Point Names And All Binary Points by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void BudgetIncludesMultibyteActorDevicePointNamesAndAllBinaryPoints()
    {
        var session = new CommunicationSessionId("甲", 1, Guid.NewGuid());
        var changes = new[] { KeyValuePair.Create("丙", CommunicationValue.FromBytes(new byte[4])), KeyValuePair.Create("D", CommunicationValue.FromBytes(new byte[4])) };
        var request = new CommunicationWriteRequest(session, Guid.NewGuid(), "乙", null, changes, new(2, 18));
        Assert.AreEqual(18, request.PayloadSizeBytes); // 3 + 3 + 3 + 4 + 1 + 4.
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(session, Guid.NewGuid(), "乙", null, changes, new(2, 17)));
    }

    /// <summary>
    /// 在 CommunicationWrite 场景下核对 <c>request.PayloadSizeBytes</c>，期望结果为 <c>7</c>。
    /// <para>Checks that Empty Typed Values Are Valid But Malformed Unicode Is Never Silently Replaced by comparing <c>request.PayloadSizeBytes</c> with <c>7</c>.</para>
    /// </summary>
    [TestMethod]
    public void EmptyTypedValuesAreValidButMalformedUnicodeIsNeverSilentlyReplaced()
    {
        var request = new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null,
            new[] { KeyValuePair.Create("A", CommunicationValue.FromText("")), KeyValuePair.Create("B", CommunicationValue.FromBytes([])) });
        Assert.AreEqual(7, request.PayloadSizeBytes);
        foreach (var text in new[] { "\ud800", "\udc00" })
        {
            Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null,
                new[] { KeyValuePair.Create("A", CommunicationValue.FromText(text)) }));
            Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), text, null,
                new[] { KeyValuePair.Create("A", CommunicationValue.FromBoolean(true)) }));
        }
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Ambiguous Or Invalid Write Intents Cannot Be Constructed by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void AmbiguousOrInvalidWriteIntentsCannotBeConstructed()
    {
        var value = CommunicationValue.FromBoolean(true);
        var change = new[] { KeyValuePair.Create("A", value) };
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.Empty, "op", null, change));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), " op", null, change));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", -1, change));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, []));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, [change[0], change[0]]));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, [KeyValuePair.Create(" A", value)]));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CommunicationWriteRequest(Session(), Guid.NewGuid(), "op", null, [KeyValuePair.Create("A", (CommunicationValue)null!)]));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationWriteLimits(0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationWriteLimits(4097));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationWriteLimits(1, int.MaxValue));
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 的场景 CancellationWinningTheFencePreventsTheSendAndAcknowledgement，核对触发条件和可观察结果。
    /// <para>Checks that cancellation Winning The Fence Prevents The Send And Acknowledgement.</para>
    /// </summary>
    [TestMethod]
    public void CancellationWinningTheFencePreventsTheSendAndAcknowledgement()
    {
        var request = Request("A", "B"); var attempt = new CommunicationWriteAttempt(request);
        var calls = 0;
        Assert.AreEqual(2, attempt.RejectUnsent(CommunicationWriteFailure.Cancelled));
        if (attempt.TryBeginSend(request.Session, ["A", "B"])) calls++;
        Assert.AreEqual(0, calls);
        Assert.IsFalse(attempt.TryAcknowledge(request.Session, "A"));
        Assert.IsTrue(attempt.GetSnapshot().Values.All(p => p.Stage == CommunicationWriteStage.RejectedBeforeSend && p.Failure == CommunicationWriteFailure.Cancelled));
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 的场景 CancellationAfterTheFenceDoesNotTurnExternalEffectsIntoUnsentWrites，核对触发条件和可观察结果。
    /// <para>Checks that cancellation After The Fence Does Not Turn External Effects Into Unsent Writes.</para>
    /// </summary>
    [TestMethod]
    public void CancellationAfterTheFenceDoesNotTurnExternalEffectsIntoUnsentWrites()
    {
        var request = Request("A"); var attempt = new CommunicationWriteAttempt(request);
        Assert.IsTrue(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.AreEqual(0, attempt.RejectUnsent(CommunicationWriteFailure.Cancelled));
        Assert.IsTrue(attempt.TryMarkIndeterminate(request.Session, "A", CommunicationWriteFailure.Cancelled));
        Assert.IsFalse(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.IsFalse(attempt.TryAcknowledge(request.Session, "A"));
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, attempt.GetSnapshot()["A"].Stage);
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 的场景 AckWithoutReadbackRemainsProtocolAcknowledgementAndCannotBeReplayed，核对触发条件和可观察结果。
    /// <para>Checks that ack Without Readback Remains Protocol Acknowledgement And Cannot Be Replayed.</para>
    /// </summary>
    [TestMethod]
    public void AckWithoutReadbackRemainsProtocolAcknowledgementAndCannotBeReplayed()
    {
        var request = Request("A"); var attempt = new CommunicationWriteAttempt(request);
        Assert.IsFalse(attempt.TryAcknowledge(request.Session, "A"));
        Assert.IsTrue(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.IsTrue(attempt.TryAcknowledge(request.Session, "A"));
        Assert.IsFalse(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.IsFalse(attempt.TryMarkIndeterminate(request.Session, "A", CommunicationWriteFailure.TimedOut));
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, attempt.GetSnapshot()["A"].Stage);
        Assert.IsFalse(Enum.GetNames<CommunicationWriteStage>().Contains("Applied"));
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Partial Write Retains Ack Unknown And Unsent Points Separately by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void PartialWriteRetainsAckUnknownAndUnsentPointsSeparately()
    {
        var request = Request("A", "B", "C"); var attempt = new CommunicationWriteAttempt(request);
        var earlier = attempt.GetSnapshot();
        Assert.IsTrue(attempt.TryBeginSend(request.Session, ["A", "B"]));
        Assert.IsTrue(attempt.TryAcknowledge(request.Session, "A"));
        Assert.IsTrue(attempt.TryMarkIndeterminate(request.Session, "B", CommunicationWriteFailure.TransportFailure));
        Assert.AreEqual(1, attempt.RejectUnsent(CommunicationWriteFailure.Stopping));
        var result = attempt.GetSnapshot();
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, result["A"].Stage);
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, result["B"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, result["C"].Stage);
        Assert.IsTrue(earlier.Values.All(p => p.Stage == CommunicationWriteStage.PendingSend));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationPointWriteProgress>)result).Clear());
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 的场景 StaleOwnerCannotSendOrCompleteAnotherConnectionsWrite，核对触发条件和可观察结果。
    /// <para>Checks that stale Owner Cannot Send Or Complete Another Connections Write.</para>
    /// </summary>
    [TestMethod]
    public void StaleOwnerCannotSendOrCompleteAnotherConnectionsWrite()
    {
        var request = Request("A"); var attempt = new CommunicationWriteAttempt(request);
        var otherHost = new CommunicationSessionId(request.Session.DeviceId, request.Session.Generation, Guid.NewGuid());
        var nextGeneration = new CommunicationSessionId(request.Session.DeviceId, 2, Guid.NewGuid());
        Assert.IsFalse(attempt.TryBeginSend(otherHost, ["A"]));
        Assert.IsTrue(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.IsFalse(attempt.TryAcknowledge(nextGeneration, "A"));
        Assert.IsFalse(attempt.TryMarkIndeterminate(otherHost, "A", CommunicationWriteFailure.TransportFailure));
        Assert.AreEqual(CommunicationWriteStage.Sent, attempt.GetSnapshot()["A"].Stage);
    }

    /// <summary>
    /// 验证 CommunicationWriteTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Batch Fence Is All Or Nothing And Unknown Duplicate Or Empty Points Cannot Pass by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void BatchFenceIsAllOrNothingAndUnknownDuplicateOrEmptyPointsCannotPass()
    {
        var request = Request("A", "B"); var attempt = new CommunicationWriteAttempt(request);
        Assert.ThrowsExactly<ArgumentException>(() => attempt.TryBeginSend(request.Session, ["A", "X"]));
        Assert.ThrowsExactly<ArgumentException>(() => attempt.TryBeginSend(request.Session, ["A", "A"]));
        Assert.ThrowsExactly<ArgumentException>(() => attempt.TryBeginSend(request.Session, []));
        Assert.IsTrue(attempt.GetSnapshot().Values.All(p => p.Stage == CommunicationWriteStage.PendingSend));
        Assert.IsTrue(attempt.TryBeginSend(request.Session, ["A"]));
        Assert.IsFalse(attempt.TryBeginSend(request.Session, ["A", "B"]));
        Assert.AreEqual(CommunicationWriteStage.PendingSend, attempt.GetSnapshot()["B"].Stage);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => attempt.RejectUnsent(CommunicationWriteFailure.None));
    }

    /// <summary>
    /// 检查 CommunicationWrite 场景结束时 <c>attempt.GetSnapshot().Values.All(p =&gt; p.Stage == expected)</c> 为真。
    /// <para>Checks that Send And Cancel Race Has Exactly One Winner Without Partial Batch Sending. The final condition <c>attempt.GetSnapshot().Values.All(p =&gt; p.Stage == expected)</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="TimeoutException">不满足调用要求，触发条件包括 <c>!barrier.SignalAndWait(TimeSpan.FromSeconds(5))</c>。 / Rejected when a guard holds, including <c>!barrier.SignalAndWait(TimeSpan.FromSeconds(5))</c>.</exception>
    [TestMethod]
    public async Task SendAndCancelRaceHasExactlyOneWinnerWithoutPartialBatchSending()
    {
        for (var i = 0; i < 100; i++)
        {
            var request = Request("A", "B"); var attempt = new CommunicationWriteAttempt(request);
            using var barrier = new Barrier(2);
            var send = Task.Run(() => { if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); return attempt.TryBeginSend(request.Session, ["A", "B"]); });
            var cancel = Task.Run(() => { if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); return attempt.RejectUnsent(CommunicationWriteFailure.Cancelled); });
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(send, cancel);
            Assert.AreEqual(send.Result ? 0 : 2, cancel.Result);
            var expected = send.Result ? CommunicationWriteStage.Sent : CommunicationWriteStage.RejectedBeforeSend;
            Assert.IsTrue(attempt.GetSnapshot().Values.All(p => p.Stage == expected));
        }
    }
}
