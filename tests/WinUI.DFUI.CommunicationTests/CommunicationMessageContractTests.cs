// ============================================================================
// 文件名称 / File Name   : CommunicationMessageContractTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationMessageContract 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationMessageContract.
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
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationMessageContract 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationMessageContract.</para>
/// </summary>
[TestClass]
public sealed class CommunicationMessageContractTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());

    /// <summary>
    /// 验证 CommunicationMessageContractTests 的场景 IncomingMessageCopiesPayloadInBothDirectionsAndKeepsItsSession，核对触发条件和可观察结果。
    /// <para>Checks that incoming Message Copies Payload In Both Directions And Keeps Its Session.</para>
    /// </summary>
    [TestMethod]
    public void IncomingMessageCopiesPayloadInBothDirectionsAndKeepsItsSession()
    {
        var session = Session();
        byte[] original = [1, 2, 3];
        var message = new CommunicationMessageEnvelope(session, "alarm-events", 7, original, Received);
        original[0] = 9;
        var exposed = message.GetPayloadCopy(); exposed[1] = 9;
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, message.GetPayloadCopy());
        Assert.AreEqual(session, message.Session);
        Assert.AreEqual(7L, message.Sequence);
        Assert.AreEqual(Received, message.ReceivedAt);
        Assert.AreEqual(3, message.PayloadLength);
        Assert.AreEqual("message-device"u8.Length + "alarm-events"u8.Length + 3, message.PayloadSizeBytes);
    }

    /// <summary>
    /// 在 CommunicationMessageContract 场景下核对 <c>empty.PayloadLength</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Empty Messages Are Valid And Route Budget Can Be Raised Without AProtocol Wide Cap by comparing <c>empty.PayloadLength</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void EmptyMessagesAreValidAndRouteBudgetCanBeRaisedWithoutAProtocolWideCap()
    {
        var session = Session();
        var empty = new CommunicationMessageEnvelope(session, "events", 0, [], Received, maximumPayloadBytes: 0);
        Assert.AreEqual(0, empty.PayloadLength);
        var large = new byte[65_537];
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new CommunicationMessageEnvelope(session, "events", 1, large, Received));
        Assert.AreEqual(large.Length,
            new CommunicationMessageEnvelope(session, "events", 1, large, Received,
                maximumPayloadBytes: large.Length).PayloadLength);
    }

    /// <summary>
    /// 验证 CommunicationMessageContractTests 拒绝不符合约束的输入，预期抛出 ArgumentNullException。
    /// <para>Checks that Invalid Route Sequence Or Unicode And Missing Payload Are Rejected by requiring ArgumentNullException.</para>
    /// </summary>
    [TestMethod]
    public void InvalidRouteSequenceOrUnicodeAndMissingPayloadAreRejected()
    {
        var session = Session();
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageEnvelope(session, " route", 0, [], Received));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageEnvelope(session, "bad\ud800", 0, [], Received));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationMessageEnvelope(session, "route", -1, [], Received));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CommunicationMessageEnvelope(session, "route", 0, null!, Received));
        var malformedSession = new CommunicationSessionId("bad\ud800", 1, Guid.NewGuid());
        Assert.ThrowsExactly<ArgumentException>(() =>
            new CommunicationMessageEnvelope(malformedSession, "route", 0, [], Received));
    }

    /// <summary>
    /// 在 CommunicationMessageContract 场景下核对 <c>request.PayloadLength</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Publish Request Copies Payload And Requires Actor Operation And Bounded Route by comparing <c>request.PayloadLength</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod]
    public void PublishRequestCopiesPayloadAndRequiresActorOperationAndBoundedRoute()
    {
        var session = Session();
        byte[] original = [4, 5];
        var request = new CommunicationPublishRequest(session, Guid.NewGuid(), "operator-1", "commands", original);
        original[0] = 9;
        var exposed = request.GetPayloadCopy(); exposed[1] = 9;
        CollectionAssert.AreEqual(new byte[] { 4, 5 }, request.GetPayloadCopy());
        Assert.AreEqual(2, request.PayloadLength);
        Assert.ThrowsExactly<ArgumentException>(() =>
            new CommunicationPublishRequest(session, Guid.Empty, "operator-1", "commands", []));
        Assert.ThrowsExactly<ArgumentException>(() =>
            new CommunicationPublishRequest(session, Guid.NewGuid(), "bad\ud800", "commands", []));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            new CommunicationPublishRequest(session, Guid.NewGuid(), "operator-1", "commands", new byte[2], 1));
    }

    /// <summary>
    /// 检查 CommunicationMessageContract 场景结束时 <c>attempt.TryAcknowledgeProtocol(session)</c> 为假。
    /// <para>Checks that Sending Fence Is Monotonic And Cannot Invent An Unsent Cancellation. The final condition <c>attempt.TryAcknowledgeProtocol(session)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void SendingFenceIsMonotonicAndCannotInventAnUnsentCancellation()
    {
        var session = Session();
        var attempt = new CommunicationPublishAttempt(new CommunicationPublishRequest(
            session, Guid.NewGuid(), "operator-1", "commands", []));
        Assert.AreEqual(CommunicationPublishStage.PendingSend, attempt.GetSnapshot().Stage);
        Assert.IsFalse(attempt.TryBeginSend(new CommunicationSessionId(session.DeviceId, session.Generation, Guid.NewGuid())));
        Assert.IsTrue(attempt.TryBeginSend(session));
        Assert.IsFalse(attempt.TryRejectBeforeSend(CommunicationPublishFailure.Cancelled));
        Assert.IsTrue(attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.TimedOut));
        Assert.IsFalse(attempt.TryAcknowledgeProtocol(session));
        Assert.AreEqual(new CommunicationPublishProgress(CommunicationPublishStage.Indeterminate,
            CommunicationPublishFailure.TimedOut), attempt.GetSnapshot());
    }

    /// <summary>
    /// 检查 CommunicationMessageContract 场景结束时 <c>attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.TransportFailure)</c> 为假。
    /// <para>Checks that Protocol Acknowledgement Cannot Be Recorded By Another Generation. The final condition <c>attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.TransportFailure)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ProtocolAcknowledgementCannotBeRecordedByAnotherGeneration()
    {
        var session = Session();
        var other = new CommunicationSessionId(session.DeviceId, session.Generation + 1, Guid.NewGuid());
        var attempt = new CommunicationPublishAttempt(new CommunicationPublishRequest(
            session, Guid.NewGuid(), "operator-1", "commands", [42]));
        Assert.IsTrue(attempt.TryBeginSend(session));
        Assert.IsFalse(attempt.TryAcknowledgeProtocol(other));
        Assert.IsTrue(attempt.TryAcknowledgeProtocol(session));
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged, attempt.GetSnapshot().Stage);
        Assert.IsFalse(attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.TransportFailure));
    }

    /// <summary>
    /// 检查 CommunicationMessageContract 场景结束时 <c>attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.IncompleteEvidence)</c> 为假。
    /// <para>Checks that Local Transport Acceptance Is Terminal But Never Claims Protocol Acknowledgement. The final condition <c>attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.IncompleteEvidence)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void LocalTransportAcceptanceIsTerminalButNeverClaimsProtocolAcknowledgement()
    {
        var session = Session();
        var other = new CommunicationSessionId(session.DeviceId, session.Generation + 1, Guid.NewGuid());
        var attempt = new CommunicationPublishAttempt(new CommunicationPublishRequest(
            session, Guid.NewGuid(), "operator-1", "commands", [42]));
        Assert.AreEqual(5, (int)CommunicationPublishStage.TransportAccepted);
        Assert.IsFalse(attempt.TryAcceptTransport(session));
        Assert.IsTrue(attempt.TryBeginSend(session));
        Assert.IsFalse(attempt.TryAcceptTransport(other));
        Assert.IsTrue(attempt.TryAcceptTransport(session));
        Assert.AreEqual(new CommunicationPublishProgress(CommunicationPublishStage.TransportAccepted,
            CommunicationPublishFailure.None), attempt.GetSnapshot());
        Assert.IsFalse(attempt.TryAcknowledgeProtocol(session));
        Assert.IsFalse(attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.IncompleteEvidence));
    }

    /// <summary>
    /// 验证 CommunicationMessageContractTests 的场景 CompetingSendAndRejectionYieldExactlyOneStage，核对触发条件和可观察结果。
    /// <para>Checks that competing Send And Rejection Yield Exactly One Stage.</para>
    /// </summary>
    [TestMethod]
    public void CompetingSendAndRejectionYieldExactlyOneStage()
    {
        for (var index = 0; index < 100; index++)
        {
            var session = Session();
            var attempt = new CommunicationPublishAttempt(new CommunicationPublishRequest(
                session, Guid.NewGuid(), "actor", "route", []));
            using var ready = new ManualResetEventSlim(false);
            var send = Task.Run(() => { ready.Wait(); return attempt.TryBeginSend(session); });
            var reject = Task.Run(() => { ready.Wait(); return attempt.TryRejectBeforeSend(CommunicationPublishFailure.Stopping); });
            ready.Set();
            Task.WaitAll(send, reject);
            Assert.AreNotEqual(send.Result, reject.Result);
            Assert.AreEqual(send.Result ? CommunicationPublishStage.Sent : CommunicationPublishStage.RejectedBeforeSend,
                attempt.GetSnapshot().Stage);
        }
    }

    /// <summary>
    /// 在 CommunicationMessageContract 场景下核对 <c>attempt.GetSnapshot().Stage</c>，期望结果为 <c>CommunicationPublishStage.Sent</c>。
    /// <para>Checks that Invalid Failure Cannot Become ARejection Or An Indeterminate Result by comparing <c>attempt.GetSnapshot().Stage</c> with <c>CommunicationPublishStage.Sent</c>.</para>
    /// </summary>
    [TestMethod]
    public void InvalidFailureCannotBecomeARejectionOrAnIndeterminateResult()
    {
        var session = Session();
        var attempt = new CommunicationPublishAttempt(new CommunicationPublishRequest(
            session, Guid.NewGuid(), "actor", "route", []));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => attempt.TryRejectBeforeSend(CommunicationPublishFailure.None));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => attempt.TryRejectBeforeSend((CommunicationPublishFailure)1000));
        Assert.IsTrue(attempt.TryBeginSend(session));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => attempt.TryMarkIndeterminate(session, CommunicationPublishFailure.None));
        Assert.AreEqual(CommunicationPublishStage.Sent, attempt.GetSnapshot().Stage);
    }
}
