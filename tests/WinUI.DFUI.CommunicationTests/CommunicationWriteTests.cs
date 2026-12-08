using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationWriteTests
{
    private static CommunicationSessionId Session() => new("PLC", 1, Guid.NewGuid());
    private static CommunicationWriteRequest Request(params string[] points) => new(Session(), Guid.NewGuid(), "op", 7,
        points.Select(p => KeyValuePair.Create(p, CommunicationValue.FromInt64(1))));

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

    [TestMethod]
    public void BudgetIncludesMultibyteActorDevicePointNamesAndAllBinaryPoints()
    {
        var session = new CommunicationSessionId("甲", 1, Guid.NewGuid());
        var changes = new[] { KeyValuePair.Create("丙", CommunicationValue.FromBytes(new byte[4])), KeyValuePair.Create("D", CommunicationValue.FromBytes(new byte[4])) };
        var request = new CommunicationWriteRequest(session, Guid.NewGuid(), "乙", null, changes, new(2, 18));
        Assert.AreEqual(18, request.PayloadSizeBytes); // 3 + 3 + 3 + 4 + 1 + 4.
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationWriteRequest(session, Guid.NewGuid(), "乙", null, changes, new(2, 17)));
    }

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

    [TestMethod]
    public async Task SendAndCancelRaceHasExactlyOneWinnerWithoutPartialBatchSending()
    {
        for (var i = 0; i < 100; i++)
        {
            var request = Request("A", "B"); var attempt = new CommunicationWriteAttempt(request);
            using var barrier = new Barrier(2);
            var send = Task.Run(() => { if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); return attempt.TryBeginSend(request.Session, ["A", "B"]); });
            var cancel = Task.Run(() => { if (!barrier.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); return attempt.RejectUnsent(CommunicationWriteFailure.Cancelled); });
            await Task.WhenAll(send, cancel);
            Assert.AreEqual(send.Result ? 0 : 2, cancel.Result);
            var expected = send.Result ? CommunicationWriteStage.Sent : CommunicationWriteStage.RejectedBeforeSend;
            Assert.IsTrue(attempt.GetSnapshot().Values.All(p => p.Stage == expected));
        }
    }
}
