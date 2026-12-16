using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationMessageInboxTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, string route, long sequence,
        int payloadBytes = 1) => new(session, route, sequence, new byte[payloadBytes], Received);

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
            await Task.WhenAll(offer, dispose);
            var snapshot = inbox.GetSnapshot();
            Assert.AreEqual(0, snapshot.BufferedMessages);
            Assert.AreEqual(snapshot.Accepted, snapshot.Delivered + snapshot.UndeliveredOnDispose);
            Assert.AreEqual(offer.Result == CommunicationMessageAdmission.Accepted ? 1L : 0L, snapshot.Accepted);
            Assert.AreEqual(CommunicationMessageAdmission.Closed, inbox.TryOffer(Message(session, "events", 1)));
        }
    }
}
