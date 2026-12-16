using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationSampleSubscriptionTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly DateTimeOffset Received = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session(string device = "D", long generation = 1) => new(device, generation, Guid.NewGuid());
    private static CommunicationSample Sample(CommunicationSessionId session, string point = "A", long sequence = 0, int bytes = 1,
        CommunicationQuality quality = CommunicationQuality.Good) => new(session, point, sequence, quality,
            quality == CommunicationQuality.Bad ? null : CommunicationValue.FromBytes(new byte[bytes]), Received, Received.AddDays(1));
    private static CommunicationSampleBatch Batch(CommunicationSessionId session, params CommunicationSample[] samples) => new(session, samples);
    private static void Conserved(CommunicationSampleSubscription subscription)
    {
        var s = subscription.GetSnapshot(); Assert.AreEqual(s.Offered, s.Delivered + s.Coalesced + s.Dropped + s.BufferedSamples);
    }

    [TestMethod]
    public void SampleBatchBudgetsStrictUtf8IdentitiesAndTypedValuesAtInclusiveBoundary()
    {
        var session = Session("甲"); var sample = new CommunicationSample(session, "乙", 0, CommunicationQuality.Good, CommunicationValue.FromText("a😀"), Received);
        Assert.AreEqual(11L, sample.PayloadSizeBytes); var input = new List<CommunicationSample> { sample };
        var batch = new CommunicationSampleBatch(session, input, new(1, 11)); input.Clear();
        Assert.AreEqual(1, batch.Samples.Count); Assert.AreEqual(11L, batch.PayloadSizeBytes);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSampleBatch(session, [sample], new(1, 10)));
        Assert.ThrowsExactly<ArgumentException>(() => Sample(session, "\ud800"));
        Assert.ThrowsExactly<ArgumentException>(() => Sample(Session("\udc00")));
    }

    [TestMethod]
    public void SampleBatchRejectsMixedConnectionsDuplicatesEmptyAndUnboundedInputs()
    {
        var session = Session(); var sample = Sample(session);
        Assert.ThrowsExactly<ArgumentException>(() => Batch(session));
        Assert.ThrowsExactly<ArgumentException>(() => Batch(session, sample, sample));
        Assert.ThrowsExactly<ArgumentException>(() => Batch(session, Sample(Session())));
        static IEnumerable<CommunicationSample> Infinite(CommunicationSessionId id)
        { for (var i = 0; ; i++) yield return Sample(id, "P" + i); }
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSampleBatch(session, Infinite(session), new(3, 1000)));
    }

    [TestMethod]
    public async Task PointAndStreamRegistrationQuotaIsReleasedAndDisposedHandlesCannotDeleteNewStreams()
    {
        await using var hub = new CommunicationSampleHub(new(maximumStreams: 2, maximumPoints: 2)); var session = Session();
        var input = new List<string> { "A", "B" }; var old = hub.TryCreateStream(session, input).Stream!; input.Clear();
        Assert.AreEqual(2, old.GetSnapshot().Points);
        Assert.AreEqual(CommunicationSampleStreamAdmission.DuplicateDevice, hub.TryCreateStream(Session(), ["Z"]).Admission);
        Assert.AreEqual(CommunicationSampleStreamAdmission.CapacityFull, hub.TryCreateStream(Session("E"), ["C"]).Admission);
        await old.DisposeAsync(); Assert.AreEqual(0, hub.GetSnapshot().Points); Assert.AreEqual(0, old.GetSnapshot().Points);
        var next = hub.TryCreateStream(Session(generation: 2), ["C"]).Stream!; await old.DisposeAsync();
        Assert.AreEqual(1, hub.GetSnapshot().Streams); Assert.AreEqual(1, next.GetSnapshot().Points);
        Assert.AreEqual(CommunicationSamplePublishAdmission.Closed, old.Publish(Batch(session, Sample(session))).Admission);
    }

    [TestMethod]
    public async Task PointIdentityBytesAndReservedSubscriberBytesHaveIndependentExactLimits()
    {
        await using var hub = new CommunicationSampleHub(new(maximumStreams: 3, maximumPoints: 10, maximumPointIdentityBytes: 4, maximumReservedBufferBytes: 7));
        var a = hub.TryCreateStream(Session(), ["A"]).Stream!; var b = hub.TryCreateStream(Session("E"), ["B"]).Stream!;
        Assert.AreEqual(4L, hub.GetSnapshot().PointIdentityBytes);
        Assert.AreEqual(CommunicationSampleStreamAdmission.CapacityFull, hub.TryCreateStream(Session("F"), ["C"]).Admission);
        var first = a.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!;
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.CapacityFull, b.TrySubscribe(new(maximumPayloadBytes: 4)).Admission);
        Assert.AreEqual(4L, hub.GetSnapshot().ReservedBufferBytes); Assert.AreEqual(0L, first.GetSnapshot().BufferedBytes);
        await first.DisposeAsync(); var second = b.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!; await second.DisposeAsync();
        Assert.AreEqual(0L, hub.GetSnapshot().ReservedBufferBytes);
    }

    [TestMethod]
    public async Task SubscriberCountAndPerStreamQuotaIncludeReservationsUntilAsyncDisposalEnds()
    {
        await using var hub = new CommunicationSampleHub(new(maximumSubscriptions: 2, maximumReservedBufferBytes: 8, maximumSubscriptionsPerStream: 1));
        var a = hub.TryCreateStream(Session(), ["A"]).Stream!; var b = hub.TryCreateStream(Session("E"), ["A"]).Stream!; var c = hub.TryCreateStream(Session("F"), ["A"]).Stream!;
        var one = a.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!;
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.CapacityFull, a.TrySubscribe(new(maximumPayloadBytes: 4)).Admission);
        var two = b.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!;
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.CapacityFull, c.TrySubscribe(new(maximumPayloadBytes: 4)).Admission);
        var waiting = one.ReadAsync(); await one.DisposeAsync(); Assert.IsTrue((await waiting.WaitAsync(Deadline)).Completed);
        Assert.IsFalse(one.GetSnapshot().Reading); Assert.AreEqual(1, hub.GetSnapshot().Subscriptions);
        var three = c.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!;
        await two.DisposeAsync(); await three.DisposeAsync(); Assert.AreEqual(0, hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, hub.GetSnapshot().ReservedBufferBytes);
    }

    [TestMethod]
    public async Task SessionReplacementClearsQueuedOldDataRejectsOldCallbacksAndResetsSequences()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!; stream.Publish(Batch(session, Sample(session, sequence: 99)));
        Assert.AreEqual(CommunicationSampleSessionChange.AlreadyCurrent, stream.TryReplaceSession(session));
        Assert.AreEqual(CommunicationSampleSessionChange.Rejected, stream.TryReplaceSession(Session()));
        Assert.AreEqual(CommunicationSampleSessionChange.Rejected, stream.TryReplaceSession(new(session.DeviceId, 2, session.ConnectionId)));
        Assert.AreEqual(CommunicationSampleSessionChange.Rejected, stream.TryReplaceSession(Session("other", 2)));
        var next = Session(generation: 2); Assert.AreEqual(CommunicationSampleSessionChange.Replaced, stream.TryReplaceSession(next));
        Assert.AreEqual(0, sub.GetSnapshot().BufferedSamples); Assert.AreEqual(1L, sub.GetSnapshot().Dropped);
        Assert.AreEqual(CommunicationSamplePublishAdmission.WrongSession, stream.Publish(Batch(session, Sample(session, sequence: 100))).Admission);
        stream.Publish(Batch(next, Sample(next, sequence: 0))); var read = await sub.ReadAsync().WaitAsync(Deadline);
        Assert.AreEqual(next, read.Session); Assert.AreEqual(0L, read.Samples.Single().Sequence); Conserved(sub);
    }

    [TestMethod]
    public async Task MixedFreshAndOldSequencesAreFilteredPerRegisteredPointWithoutOverflow()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A", "B"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!;
        stream.Publish(Batch(session, Sample(session, "A", 5), Sample(session, "B", 0)));
        var result = stream.Publish(Batch(session, Sample(session, "A", 4), Sample(session, "B", 1)));
        Assert.AreEqual(1, result.AcceptedSamples); Assert.AreEqual(1, result.RejectedSequenceSamples);
        Assert.AreEqual(1, stream.Publish(Batch(session, Sample(session, "A", 5))).RejectedSequenceSamples);
        stream.Publish(Batch(session, Sample(session, "A", long.MaxValue)));
        Assert.AreEqual(1, stream.Publish(Batch(session, Sample(session, "A", 6))).RejectedSequenceSamples);
        var read = await sub.ReadAsync(); Assert.AreEqual(long.MaxValue, read.Samples.Single(s => s.PointId == "A").Sequence);
        Assert.AreEqual(1L, read.Samples.Single(s => s.PointId == "B").Sequence); Assert.AreEqual(3L, hub.GetSnapshot().RejectedSequenceSamples); Conserved(sub);
    }

    [TestMethod]
    public async Task UnknownPointRejectsWholeInputBatchWithoutAdvancingKnownPointOrGrowingLedger()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!;
        var result = stream.Publish(Batch(session, Sample(session, "A", 5), Sample(session, "unknown", 10)));
        Assert.AreEqual(CommunicationSamplePublishAdmission.UnknownPoint, result.Admission); Assert.AreEqual(0L, sub.GetSnapshot().Offered);
        Assert.AreEqual(1, stream.Publish(Batch(session, Sample(session, "A", 5))).AcceptedSamples);
        Assert.AreEqual(1, stream.GetSnapshot().Points); Assert.AreEqual(5L, (await sub.ReadAsync()).Samples.Single().Sequence);
    }

    [TestMethod]
    public async Task DataPublishedWithoutSubscribersIsCountedButNotReplayedOnLaterSubscription()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        stream.Publish(Batch(session, Sample(session))); await using var sub = stream.TrySubscribe().Subscription!;
        var waiting = sub.ReadAsync(); Assert.IsFalse(waiting.IsCompleted);
        Assert.AreEqual(1, stream.Publish(Batch(session, Sample(session))).RejectedSequenceSamples);
        stream.Publish(Batch(session, Sample(session, sequence: 1)));
        Assert.AreEqual(1L, (await waiting.WaitAsync(Deadline)).Samples.Single().Sequence); Assert.AreEqual(1L, hub.GetSnapshot().UnobservedSamples);
    }

    [TestMethod]
    public async Task LatestPointBurstRemainsBoundedAndBadQualityReplacesGoodWithoutInventingZero()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe(new(maximumSamples: 1, maximumPayloadBytes: 10)).Subscription!;
        for (var i = 0; i < 1000; i++) stream.Publish(Batch(session, Sample(session, sequence: i)));
        stream.Publish(Batch(session, Sample(session, sequence: 1000, quality: CommunicationQuality.Bad)));
        var before = sub.GetSnapshot(); Assert.AreEqual(1, before.BufferedSamples); Assert.AreEqual(1000L, before.Coalesced); Assert.AreEqual(0L, before.Dropped);
        Assert.IsTrue(before.PeakBufferedBytes <= 10); var read = await sub.ReadAsync(); var sample = read.Samples.Single();
        Assert.AreEqual(CommunicationQuality.Bad, sample.Quality); Assert.IsNull(sample.Value); Assert.AreEqual(1000L, sample.Sequence); Conserved(sub);
    }

    [TestMethod]
    public async Task DropOldestRetainsBoundedRecentHistoryInsteadOfCoalescingSamePoint()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe(new(3, 100, CommunicationSampleOverflow.DropOldest)).Subscription!;
        for (var i = 0; i < 5; i++) stream.Publish(Batch(session, Sample(session, sequence: i)));
        var read = await sub.ReadAsync(); CollectionAssert.AreEqual(new long[] { 2, 3, 4 }, read.Samples.Select(s => s.Sequence).ToArray());
        Assert.AreEqual(2L, sub.GetSnapshot().Dropped); Assert.AreEqual(0L, sub.GetSnapshot().Coalesced); Conserved(sub);
    }

    [TestMethod]
    public async Task LatestPerPointReplacementMovesToTailAndCountEvictionIsObservable()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A", "B", "C"]).Stream!;
        await using var sub = stream.TrySubscribe(new(2, 100)).Subscription!;
        stream.Publish(Batch(session, Sample(session, "A"), Sample(session, "B")));
        stream.Publish(Batch(session, Sample(session, "A", 1))); stream.Publish(Batch(session, Sample(session, "C")));
        var read = await sub.ReadAsync(); CollectionAssert.AreEqual(new[] { "A", "C" }, read.Samples.Select(s => s.PointId).ToArray());
        Assert.AreEqual(1L, sub.GetSnapshot().Dropped); Assert.AreEqual(1L, sub.GetSnapshot().Coalesced); Conserved(sub);
    }

    [TestMethod]
    public async Task ByteEvictionAndLargerSmallerReplacementKeepExactAccountingThroughPartialReads()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A", "B", "C"]).Stream!;
        await using var sub = stream.TrySubscribe(new(4, 12)).Subscription!;
        stream.Publish(Batch(session, Sample(session, "A", bytes: 8), Sample(session, "B", bytes: 0))); Assert.AreEqual(12L, sub.GetSnapshot().BufferedBytes);
        stream.Publish(Batch(session, Sample(session, "C", bytes: 1))); Assert.AreEqual(5L, sub.GetSnapshot().BufferedBytes);
        stream.Publish(Batch(session, Sample(session, "B", 1, 2))); Assert.AreEqual(7L, sub.GetSnapshot().BufferedBytes);
        stream.Publish(Batch(session, Sample(session, "B", 2, 0))); Assert.AreEqual(5L, sub.GetSnapshot().BufferedBytes);
        Assert.AreEqual("C", (await sub.ReadAsync(1)).Samples.Single().PointId); Assert.AreEqual(2L, sub.GetSnapshot().BufferedBytes);
        await sub.ReadAsync(); Assert.AreEqual(12L, sub.GetSnapshot().PeakBufferedBytes); Assert.AreEqual(1L, sub.GetSnapshot().Dropped); Conserved(sub);
    }

    [TestMethod]
    public async Task OversizedIncomingSampleDropsNewValueWithoutFlushingExistingBufferOrPretendingFreshness()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe(new(2, 4)).Subscription!;
        stream.Publish(Batch(session, Sample(session))); stream.Publish(Batch(session, Sample(session, sequence: 1, bytes: 3)));
        Assert.AreEqual(1L, sub.GetSnapshot().Dropped); var old = (await sub.ReadAsync()).Samples.Single(); Assert.AreEqual(0L, old.Sequence);
        Assert.IsFalse(old.IsFreshAt(Received.AddHours(1), TimeSpan.FromSeconds(1)));
        Assert.AreEqual(1, stream.Publish(Batch(session, Sample(session, sequence: 1))).RejectedSequenceSamples);
        stream.Publish(Batch(session, Sample(session, sequence: 2))); await sub.ReadAsync(); Conserved(sub);
    }

    [TestMethod]
    public async Task FastAndSlowConsumersAreIndependentAndUnsubscribeDoesNotStopPublishing()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var fast = stream.TrySubscribe().Subscription!; var slow = stream.TrySubscribe().Subscription!;
        for (var i = 0; i < 10; i++) { stream.Publish(Batch(session, Sample(session, sequence: i))); Assert.AreEqual((long)i, (await fast.ReadAsync()).Samples.Single().Sequence); }
        Assert.AreEqual(10L, fast.GetSnapshot().Delivered); Assert.AreEqual(9L, slow.GetSnapshot().Coalesced); Assert.AreEqual(1, slow.GetSnapshot().BufferedSamples);
        await slow.DisposeAsync(); Assert.AreEqual(1, hub.GetSnapshot().Subscriptions); Assert.IsFalse(stream.GetSnapshot().Completed);
        stream.Publish(Batch(session, Sample(session, sequence: 10))); Assert.AreEqual(10L, (await fast.ReadAsync()).Samples.Single().Sequence);
        Conserved(fast); Conserved(slow);
    }

    [TestMethod]
    public async Task ReaderCancellationLeavesSubscriptionUsableAndConcurrentReaderIsRejected()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!; using var cancel = new CancellationTokenSource();
        var read = sub.ReadAsync(cancellationToken: cancel.Token); Assert.ThrowsExactly<InvalidOperationException>(() => sub.ReadAsync());
        cancel.Cancel();
        try { await read.WaitAsync(Deadline); Assert.Fail("A cancelled reader must not deliver a batch."); }
        catch (OperationCanceledException) { }
        Assert.IsFalse(sub.GetSnapshot().Reading); Assert.AreEqual(1, hub.GetSnapshot().Subscriptions);
        stream.Publish(Batch(session, Sample(session))); Assert.AreEqual(1, (await sub.ReadAsync()).Samples.Count); Conserved(sub);
    }

    [TestMethod]
    public async Task StreamCompletionDrainsBufferedDataBeforeEndWhileDisposalDiscardsAndWakesReader()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A", "B"]).Stream!;
        var sub = stream.TrySubscribe().Subscription!; stream.Publish(Batch(session, Sample(session, "A"), Sample(session, "B"))); stream.Complete();
        Assert.AreEqual(CommunicationSamplePublishAdmission.Closed, stream.Publish(Batch(session, Sample(session, sequence: 2))).Admission);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, stream.TrySubscribe().Admission);
        Assert.AreEqual(1, (await sub.ReadAsync(1)).Samples.Count); Assert.AreEqual(1, (await sub.ReadAsync(1)).Samples.Count); Assert.IsTrue((await sub.ReadAsync()).Completed);
        await sub.DisposeAsync(); Conserved(sub);
        var second = hub.TryCreateStream(Session("E"), ["A"]).Stream!; var disposable = second.TrySubscribe().Subscription!;
        second.Publish(Batch(second.GetSnapshot().Session, Sample(second.GetSnapshot().Session))); await disposable.DisposeAsync();
        Assert.IsTrue((await disposable.ReadAsync()).Completed); Assert.AreEqual(1L, disposable.GetSnapshot().Dropped); Conserved(disposable);
        var waiting = second.TrySubscribe().Subscription!; var reader = waiting.ReadAsync(); await waiting.DisposeAsync();
        Assert.IsTrue((await reader.WaitAsync(Deadline)).Completed); Assert.IsFalse(waiting.GetSnapshot().Reading);
    }

    [TestMethod]
    public async Task PendingReaderSurvivesSessionResetAndReceivesOnlyNewConnectionData()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!; var reader = sub.ReadAsync(); var next = Session(generation: 2);
        stream.TryReplaceSession(next); stream.Publish(Batch(session, Sample(session))); stream.Publish(Batch(next, Sample(next)));
        var result = await reader.WaitAsync(Deadline); Assert.AreEqual(next, result.Session); Assert.AreEqual(next, result.Samples.Single().Session);
    }

    [TestMethod]
    public async Task BufferLagUsesReceiveTimeInsteadOfUnsynchronizedSourceTimestamp()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe().Subscription!; stream.Publish(Batch(session, Sample(session)));
        var snapshot = sub.GetSnapshot(); Assert.AreEqual(TimeSpan.FromSeconds(3), snapshot.BufferedAgeAt(Received.AddSeconds(3)));
        Assert.AreEqual(TimeSpan.Zero, snapshot.BufferedAgeAt(Received.AddSeconds(-1)));
        await sub.ReadAsync(); Assert.AreEqual(TimeSpan.Zero, sub.GetSnapshot().BufferedAgeAt(Received.AddDays(1)));
    }

    [TestMethod]
    public async Task HubDisposalRacingPublishEndsAllActualReadersAndReleasesEveryReservation()
    {
        var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        var subscriptions = Enumerable.Range(0, 4).Select(_ => stream.TrySubscribe().Subscription!).ToArray(); var readers = subscriptions.Select(s => s.ReadAsync()).ToArray();
        var publish = Task.Run(() => { for (var i = 0; i < 1000; i++) { var r = stream.Publish(Batch(session, Sample(session, sequence: i))); Assert.IsTrue(r.Admission is CommunicationSamplePublishAdmission.Accepted or CommunicationSamplePublishAdmission.Closed); } });
        await hub.DisposeAsync().AsTask().WaitAsync(Deadline); await publish.WaitAsync(Deadline); await Task.WhenAll(readers).WaitAsync(Deadline);
        foreach (var sub in subscriptions) { Assert.IsFalse(sub.GetSnapshot().Reading); Conserved(sub); await sub.DisposeAsync(); }
        var snapshot = hub.GetSnapshot(); Assert.IsTrue(snapshot.Closed); Assert.AreEqual(0, snapshot.Streams); Assert.AreEqual(0, snapshot.Points);
        Assert.AreEqual(0, snapshot.Subscriptions); Assert.AreEqual(0L, snapshot.ReservedBufferBytes); Assert.AreEqual(0L, snapshot.PointIdentityBytes);
        Assert.AreEqual(CommunicationSampleStreamAdmission.Closed, hub.TryCreateStream(Session(), ["A"]).Admission); await hub.DisposeAsync();
    }

    [TestMethod]
    public async Task ConcurrentPublishersCannotRegressThePerPointFenceOrGrowTheLatestBuffer()
    {
        await using var hub = new CommunicationSampleHub(); var session = Session(); var stream = hub.TryCreateStream(session, ["A"]).Stream!;
        await using var sub = stream.TrySubscribe(new(1, 100)).Subscription!;
        var results = await Task.WhenAll(Enumerable.Range(0, 100).Select(i => Task.Run(() => stream.Publish(Batch(session, Sample(session, sequence: i))))));
        Assert.AreEqual(100, results.Sum(r => r.AcceptedSamples + r.RejectedSequenceSamples));
        Assert.AreEqual(1, sub.GetSnapshot().PeakBufferedSamples); Assert.AreEqual(99L, (await sub.ReadAsync()).Samples.Single().Sequence);
        Assert.AreEqual(hub.GetSnapshot().AcceptedSamples, sub.GetSnapshot().Offered); Conserved(sub);
    }

    [TestMethod]
    public async Task HubDisposalAlsoAwaitsSubscriptionsAlreadyRetiringOutsideTheActiveStreamSet()
    {
        for (var i = 0; i < 32; i++)
        {
            var hub = new CommunicationSampleHub(); var stream = hub.TryCreateStream(Session(), ["A"]).Stream!;
            var sub = stream.TrySubscribe().Subscription!; var read = sub.ReadAsync(); var closing = sub.DisposeAsync().AsTask();
            await hub.DisposeAsync().AsTask().WaitAsync(Deadline);
            Assert.IsTrue(read.IsCompleted); Assert.IsTrue(closing.IsCompletedSuccessfully);
            Assert.AreEqual(0, hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, hub.GetSnapshot().ReservedBufferBytes);
            Assert.IsTrue((await read).Completed); await closing;
        }
    }

    [TestMethod]
    public async Task DifferentHostsKeepIdenticalDeviceNamesAndDisposalIndependent()
    {
        static IHost Host() { var b = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); b.Services.AddDfuiCommunication(); return b.Build(); }
        var a = Host(); var b = Host(); var sessionA = Session(); var sessionB = Session(); Task? disposalA = null;
        try
        {
            var ha = a.Services.GetRequiredService<CommunicationSampleHub>(); var hb = b.Services.GetRequiredService<CommunicationSampleHub>(); Assert.AreNotSame(ha, hb);
            var sa = ha.TryCreateStream(sessionA, ["A"]).Stream!; var sb = hb.TryCreateStream(sessionB, ["A"]).Stream!;
            var ca = sa.TrySubscribe().Subscription!; var cb = sb.TrySubscribe().Subscription!; var readerA = ca.ReadAsync(); var readerB = cb.ReadAsync();
            disposalA = ((IAsyncDisposable)a).DisposeAsync().AsTask(); await disposalA.WaitAsync(Deadline); Assert.IsTrue((await readerA).Completed);
            Assert.IsFalse(readerB.IsCompleted); Assert.AreEqual(1, hb.GetSnapshot().Subscriptions);
            sb.Publish(Batch(sessionB, Sample(sessionB))); Assert.AreEqual(sessionB, (await readerB.WaitAsync(Deadline)).Session);
            await cb.DisposeAsync();
        }
        finally { await (disposalA ?? ((IAsyncDisposable)a).DisposeAsync().AsTask()).WaitAsync(Deadline); await ((IAsyncDisposable)b).DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    [TestMethod]
    public async Task HostHubUsesFixedValidatedOptionsAndRootDisposalEndsItsReaderWithoutADeviceConnection()
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); var calls = 0;
        builder.Services.AddDfuiCommunication(o => { calls++; o.SampleHub = new(maximumSubscriptions: calls, maximumReservedBufferBytes: calls * 4); });
        var host = builder.Build(); Task? disposal = null;
        try
        {
            _ = host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
            host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName);
            Assert.AreEqual(2, host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue.SampleHub.MaximumSubscriptions);
            var hub = host.Services.GetRequiredService<CommunicationSampleHub>(); Assert.AreSame(hub, host.Services.GetRequiredService<CommunicationSampleHub>());
            var stream = hub.TryCreateStream(Session(), ["A"]).Stream!; var sub = stream.TrySubscribe(new(maximumPayloadBytes: 4)).Subscription!;
            Assert.AreEqual(CommunicationSampleSubscriptionAdmission.CapacityFull, stream.TrySubscribe(new(maximumPayloadBytes: 4)).Admission);
            var reader = sub.ReadAsync(); disposal = ((IAsyncDisposable)host).DisposeAsync().AsTask(); await disposal.WaitAsync(Deadline);
            Assert.IsTrue((await reader).Completed); Assert.AreEqual(0, hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, hub.GetSnapshot().ReservedBufferBytes);
        }
        finally { await (disposal ?? ((IAsyncDisposable)host).DisposeAsync().AsTask()).WaitAsync(Deadline); }
    }
}
