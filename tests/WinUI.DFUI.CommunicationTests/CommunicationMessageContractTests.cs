using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationMessageContractTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());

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
