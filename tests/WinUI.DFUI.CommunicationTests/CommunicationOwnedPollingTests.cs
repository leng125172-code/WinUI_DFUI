using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationOwnedPollingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static CommunicationReadPoint Point(string id = "P") => new(id, "fixture-address", CommunicationValueKind.Int64, 8);
    private static CommunicationReadPlan Plan(params CommunicationReadPoint[] points) => new(points.Length == 0 ? [Point()] : points);

    [TestMethod]
    public void ReadPlanIsAnImmutableBoundedTypedContract()
    {
        var source = new List<CommunicationReadPoint> { Point() }; var plan = new CommunicationReadPlan(source); source.Clear();
        Assert.AreEqual(1, plan.Points.Count); Assert.AreEqual(8, plan.Points["P"].MaximumValueBytes);
        Assert.AreEqual(16L, plan.ConfigurationSizeBytes);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan([]));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan([Point(), Point()]));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPoint("P", "\ud800", CommunicationValueKind.Text));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPoint(" P", "A", CommunicationValueKind.Int64));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReadPoint("P", "A", (CommunicationValueKind)99));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReadPoint("P", "A", CommunicationValueKind.Bytes, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationPollingOptions(TimeSpan.Zero));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationPollingOptions(readTimeout: TimeSpan.Zero));
    }

    [TestMethod]
    public void InfiniteReadPlansAndOversizedAddressConfigurationAreBounded()
    {
        static IEnumerable<CommunicationReadPoint> Infinite() { for (var i = 0; ; i++) yield return Point("P" + i); }
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan(Infinite(), new(2)));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan(
            Enumerable.Range(0, 100).Select(i => new CommunicationReadPoint("P" + i, new string('界', 1024), CommunicationValueKind.Int64))));
    }

    [TestMethod]
    public async Task ConstructionAndPendingHandshakeCannotStartPolling()
    {
        await using var h = new Harness(holdOpen: true);
        Assert.AreEqual(0, h.Factory.CreateCalls); Assert.AreEqual(0, h.Driver.Reads);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Owner.TrySubscribe().Admission);
        await h.Owner.StartAsync(); await h.Driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Driver.Reads); Assert.IsNull(h.Owner.GetPollingSnapshot());
        Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        h.Driver.Lifetime.OpenGate.Release(); await h.Owner.Ready.WaitAsync(Deadline);
        await h.Driver.ReadGate.Reached.WaitAsync(Deadline); Assert.AreEqual(1, h.Driver.Reads);
    }

    [TestMethod]
    public async Task ExplicitPollingPublishesRealTypedEvidenceIntoOwnedSubscription()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Subscribe();
        h.Driver.ReadGate.Release(); var result = await sub.ReadAsync().WaitAsync(Deadline);
        Assert.AreEqual(1, result.Samples.Count); Assert.AreEqual(CommunicationQuality.Good, result.Samples[0].Quality);
        Assert.AreEqual(42L, result.Samples[0].Value!.ToObject()); Assert.AreEqual(h.Owner.Session, result.Samples[0].Session);
        await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        Assert.AreEqual(1L, h.Owner.GetPollingSnapshot()!.PublishedBatches);
    }

    [TestMethod]
    public async Task BadNullReadingIsPublishedWithoutInventingZero()
    {
        await using var h = new Harness(); h.Driver.Result = (s, _, n) => Batch(s, "P", n, null, CommunicationQuality.Bad);
        await h.Start(); var sub = h.Subscribe(); h.Driver.ReadGate.Release();
        var sample = (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single();
        Assert.AreEqual(CommunicationQuality.Bad, sample.Quality); Assert.IsNull(sample.Value);
    }

    [TestMethod]
    public async Task OwnerWithoutPollingOptInDoesNotInvokeReadCapableSession()
    {
        await using var h = new Harness(polling: false); await h.Start();
        Assert.AreEqual(0, h.Driver.Reads); Assert.IsNull(h.Owner.GetPollingSnapshot()); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, h.Owner.TrySubscribe().Admission);
    }

    [TestMethod]
    public async Task ConfiguredPollingRequiresActualExecutorAndDoesNotPretendReady()
    {
        await using var hub = new CommunicationSampleHub(); await using var budget = new CommunicationIoBudget();
        var driver = new ControlledSessionLifetime(); var identity = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var owner = new CommunicationSessionOwner(new ControlledSessionFactory((_, _) => driver),
            new("D", "Fixture", "fixture:read"), identity, null, null, null, null, new(Plan(), budget, hub));
        await owner.StartAsync(); await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
        Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.ReadNotSupported));
        Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, driver.DisposeCalls);
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.DisposeAsync().AsTask());
    }

    [TestMethod]
    public async Task StreamCapacityFailureFailsStartupAndStillDisposesOriginalSession()
    {
        await using var h = new Harness();
        var existing = h.Hub.TryCreateStream(new("D", 1, Guid.NewGuid()), ["P"]).Stream!;
        await h.Owner.StartAsync(); await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0, h.Driver.Reads); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
        Assert.IsTrue(h.Owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.ReadStreamUnavailable));
        Assert.AreEqual(1, h.Hub.GetSnapshot().Streams); await existing.DisposeAsync();
    }

    [TestMethod]
    public async Task SlowReadCannotOverlapQueuedWriteOrAccumulatePollingTicks()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var submission = h.Owner.TryEnqueue(h.Write()); Assert.AreEqual(CommunicationCommandAdmission.Accepted, submission.Admission);
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual(1, h.Driver.Reads); Assert.AreEqual(0, h.Driver.Writes); Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        h.Driver.ReadGate.Release(); await h.Driver.WriteGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Driver.MaximumConcurrent); h.Driver.WriteGate.Release();
        await submission.Ticket.Completion.WaitAsync(Deadline);
        // The first read already exceeded the cadence. Resume with one read after
        // the queued write, without replaying all ten missed ticks.
        await h.Driver.SecondRead.Task.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        Assert.AreEqual(2, h.Driver.Reads);
        Assert.AreEqual(1, h.Driver.MaximumConcurrent);
    }

    [TestMethod]
    public async Task PollingWaitsForRealWriteAndDoesNotHoldAnExtraGlobalPermit()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Subscribe(); h.Driver.ReadGate.Release();
        await sub.ReadAsync().WaitAsync(Deadline); await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        var submission = h.Owner.TryEnqueue(h.Write()); await h.Driver.WriteGate.Reached.WaitAsync(Deadline);
        h.Clock.Advance(Interval); Assert.AreEqual(1, h.Driver.Reads); Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        h.Driver.WriteGate.Release(); await submission.Ticket.Completion.WaitAsync(Deadline);
        await h.Driver.SecondRead.Task.WaitAsync(Deadline); Assert.AreEqual(1, h.Driver.MaximumConcurrent);
    }

    [TestMethod]
    public async Task StopCannotReleasePermitsOrDisposeBeforeActualReadAndCallbacksReturn()
    {
        await using var h = new Harness(holdCallback: true); await h.Start(); var sub = h.Subscribe();
        await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var stop = h.Owner.StopAsync(); await h.Driver.CallbackGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Driver.Lifetime.StopCalls);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, h.Owner.TrySubscribe().Admission);
        h.Driver.ReadGate.Release(); await h.Driver.ReadReturned.Task.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Driver.Lifetime.DisposeCalls);
        h.Driver.CallbackGate.Release(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.IsFalse(h.Driver.UnsafeStop); Assert.IsFalse(h.Driver.UnsafeDispose);
        Assert.IsTrue((await sub.ReadAsync().WaitAsync(Deadline)).Completed); Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedBatches);
    }

    [TestMethod]
    public async Task CancellingOnlyStopWaitDoesNotAbandonReadOwnership()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        try { await h.Owner.StopAsync(cancelled.Token); Assert.Fail("The wait should cancel."); } catch (OperationCanceledException) { }
        Assert.IsFalse(h.Owner.Completion.IsCompleted); Assert.IsFalse(h.Owner.ResourcesReleased.IsCompleted);
        h.Driver.ReadGate.Release(); await h.Owner.Completion.WaitAsync(Deadline);
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
    }

    [TestMethod]
    public async Task ReadDeadlineSignalsFailureButAbortCannotPretendTheOriginalReadEnded()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromSeconds(1));
        await h.Driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(h.Owner.Completion.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Driver.Lifetime.DisposeCalls);
        h.Driver.ReadGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(1, h.Driver.Lifetime.AbortCalls); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.IsFalse(h.Driver.UnsafeDispose);
    }

    [TestMethod]
    public async Task LateReadWithUndispatchedTimerCannotBecomeSuccessfulEvidence()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        h.Clock.ElapseWithoutRunningTimers(ReadTimeout); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedBatches);
    }

    [TestMethod]
    public async Task SynchronousReadFallbackStillHasIndependentDeadlineAndAbort()
    {
        await using var h = new Harness(syncRead: true); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); Assert.IsFalse(h.Owner.Completion.IsCompleted);
        h.Driver.ReadGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0, h.Budget.GetSnapshot().SynchronousActive);
    }

    [TestMethod]
    public async Task ThrowingReadCallbackIsRetainedAndFailsWithoutLeakingVendorMessage()
    {
        await using var h = new Harness(failCallback: true); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var stop = h.Owner.StopAsync(); await h.Driver.CallbackGate.Reached.WaitAsync(Deadline); h.Driver.ReadGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationSessionFailure.ReadCancellationCallbackFailed, error.Failure);
        Assert.IsNull(error.InnerException); Assert.IsFalse(error.ToString().Contains("sensitive")); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task InvalidReadSchemasAndSessionsAreRejectedBeforePublishing()
    {
        Func<CommunicationSessionId, CommunicationReadPlan, long, CommunicationSampleBatch>[] invalid =
        [
            (s, _, n) => Batch(new(s.DeviceId, s.Generation + 1, Guid.NewGuid()), "P", n, CommunicationValue.FromInt64(1)),
            (s, _, n) => Batch(s, "unknown", n, CommunicationValue.FromInt64(1)),
            (s, _, n) => Batch(s, "P", n, CommunicationValue.FromBoolean(true)),
            (s, _, n) => new(s, [new(s, "P", n, CommunicationQuality.Good, CommunicationValue.FromInt64(1), DateTimeOffset.UnixEpoch),
                new(s, "extra", n, CommunicationQuality.Good, CommunicationValue.FromInt64(2), DateTimeOffset.UnixEpoch)])
        ];
        foreach (var result in invalid)
        {
            await using var h = new Harness(); h.Driver.Result = result; await h.Start(); h.Driver.ReadGate.Release();
            Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await h.Owner.FailureObserved.WaitAsync(Deadline));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedSamples);
        }
    }

    [TestMethod]
    public async Task OversizedTypedReadValueAndMissingPointAreNotAccepted()
    {
        await using var h = new Harness(plan: Plan(new CommunicationReadPoint("P", "A", CommunicationValueKind.Text, 1)));
        h.Driver.Result = (s, _, n) => Batch(s, "P", n, CommunicationValue.FromText("too-long"));
        await h.Start(); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await using var missing = new Harness(plan: Plan(Point(), Point("Q")));
        await missing.Start(); missing.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await missing.Owner.FailureObserved.WaitAsync(Deadline));
    }

    [TestMethod]
    public async Task RepeatedSequenceFailsWithoutPublishingDuplicateCycle()
    {
        await using var h = new Harness(); h.Driver.Result = (s, _, _) => Batch(s, "P", 0, CommunicationValue.FromInt64(1));
        await h.Start(); var sub = h.Subscribe(); h.Driver.ReadGate.Release(); await sub.ReadAsync().WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline); h.Clock.Advance(Interval);
        Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(1L, h.Owner.GetPollingSnapshot()!.PublishedBatches);
    }

    [TestMethod]
    public async Task PendingGlobalReadAdmissionCancelsWithoutInvokingDriver()
    {
        await using var h = new Harness();
        using var blocker = (await h.Budget.AcquireAsync(CommunicationIoKind.SynchronousFallback)).Lease!;
        await h.Start(); await WaitUntil(() => h.Budget.GetSnapshot().Waiting == 1);
        // Stop cancels the pending global grant without ever invoking the driver.
        await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Driver.Reads); Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
    }

    [TestMethod]
    public async Task UnsubscribingDoesNotStopAcquisitionAndNoSubscribersDoNotCreateReplay()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Subscribe(); await sub.DisposeAsync();
        h.Driver.ReadGate.Release(); await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        Assert.AreEqual(1L, h.Hub.GetSnapshot().UnobservedSamples); Assert.IsFalse(h.Owner.Completion.IsCompleted);
        var next = h.Subscribe(); var pending = next.ReadAsync(); Assert.IsFalse(pending.IsCompleted);
        h.Clock.Advance(Interval); Assert.AreEqual(1, (await pending.WaitAsync(Deadline)).Samples.Count);
        Assert.AreEqual(2, h.Driver.Reads);
    }

    [TestMethod]
    public async Task ReadExceptionStopsOwnerWithSanitizedFailureAndNoSample()
    {
        await using var h = new Harness(); h.Driver.Result = (_, _, _) => throw new InvalidOperationException("fixture-sensitive-read");
        await h.Start(); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadFailed, await h.Owner.FailureObserved.WaitAsync(Deadline));
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.IsNull(error.InnerException); Assert.IsFalse(error.ToString().Contains("sensitive"));
        Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedSamples); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task StoppingBeforeStartCannotCreateStreamOrDriver()
    {
        await using var h = new Harness(); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Factory.CreateCalls); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => h.Owner.StartAsync());
    }

    [TestMethod]
    public async Task StopCancelsQueuedWriteWithoutSendingAfterHeldReadReturns()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var submission = h.Owner.TryEnqueue(h.Write()); var stop = h.Owner.StopAsync();
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, h.Driver.Writes);
        h.Driver.ReadGate.Release(); await stop.WaitAsync(Deadline);
        var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, result.Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteFailure.Stopping, result.Progress["P"].Failure); Assert.AreEqual(0, h.Driver.Writes);
    }

    [TestMethod]
    public async Task SlowSubscriberRemainsBoundedWhileOwnerKeepsPolling()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Owner.TrySubscribe(new(1, 64)).Subscription!;
        h.Driver.ReadGate.Release(); await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        h.Clock.Advance(Interval); await h.Driver.SecondRead.Task.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        var result = await sub.ReadAsync().WaitAsync(Deadline);
        Assert.AreEqual(1L, result.Samples.Single().Sequence); Assert.AreEqual(1L, result.Statistics.Coalesced);
        Assert.AreEqual(2L, h.Owner.GetPollingSnapshot()!.PublishedBatches); Assert.IsFalse(h.Owner.Completion.IsCompleted);
    }

    [TestMethod]
    public async Task TotalResponsePayloadBudgetIsCheckedEvenWhenIndividualValuesFit()
    {
        await using var h = new Harness(plan: new([Point()], new(maximumPayloadBytes: 1)));
        await h.Start(); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedSamples);
    }

    [TestMethod]
    public async Task OneOwnerCannotSplitReadAndWriteAcrossDifferentHostBudgets()
    {
        await using var h = new Harness(); await using var other = new CommunicationIoBudget();
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSessionOwner(h.Factory,
            new("D", "Fixture", "fixture:read"), h.Owner.Session, null, null, null,
            new(h.Budget), new(Plan(), other, h.Hub)));
        Assert.AreEqual(0, h.Factory.CreateCalls);
    }

    private static async Task WaitUntil(Func<bool> condition)
    { using var limit = new CancellationTokenSource(Deadline); while (!condition()) await Task.Delay(1, limit.Token); }

    private static CommunicationSampleBatch Batch(CommunicationSessionId s, string point, long sequence, CommunicationValue? value,
        CommunicationQuality quality = CommunicationQuality.Good) => new(s, [new(s, point, sequence, quality, value, DateTimeOffset.UnixEpoch)]);

    private sealed class Harness : IAsyncDisposable
    {
        public Harness(bool holdOpen = false, bool holdCallback = false, bool failCallback = false, bool syncRead = false,
            bool polling = true, CommunicationReadPlan? plan = null)
        {
            Driver = new(holdOpen, holdCallback, failCallback, syncRead); Factory = new((_, _) => Driver);
            var id = new CommunicationSessionId("D", 1, Guid.NewGuid());
            Owner = new(Factory, new("D", "模拟", "fixture:read"), id,
                new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(1)), Clock, null,
                new(Budget, kind: CommunicationIoKind.SynchronousFallback),
                polling ? new(plan ?? Plan(), Budget, Hub, new(Interval, ReadTimeout)) : null);
        }
        public ManualCommunicationTimeProvider Clock { get; } = new();
        public CommunicationIoBudget Budget { get; } = new(new(1, 1, 4));
        public CommunicationSampleHub Hub { get; } = new();
        public Fixture Driver { get; }
        public ControlledSessionFactory Factory { get; }
        public CommunicationSessionOwner Owner { get; }
        public async Task Start() { await Owner.StartAsync(); await Owner.Ready.WaitAsync(Deadline); }
        public CommunicationSampleSubscription Subscribe()
        { var result = Owner.TrySubscribe(); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        public CommunicationWriteRequest Write() => new(Owner.Session, Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        public async ValueTask DisposeAsync()
        {
            var stop = Owner.StopAsync(); Driver.ReadGate.Release(); Driver.CallbackGate.Release(); Driver.WriteGate.Release(); Driver.Lifetime.OpenGate.Release();
            try { await stop.WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            try { await Owner.DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            await Hub.DisposeAsync(); await Budget.DisposeAsync();
        }
    }

    private sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Reached => _reached.Task;
        public void Release() => _released.TrySetResult();
        public Task WaitAsync(CancellationToken token) { _reached.TrySetResult(); return _released.Task.WaitAsync(token); }
    }

    private sealed class Fixture(bool holdOpen, bool holdCallback, bool failCallback, bool syncRead)
        : ICommunicationSessionLifetime, ICommunicationReadExecutor, ICommunicationWriteExecutor
    {
        private int _reads, _writes, _active, _maximum, _callbacks;
        public ControlledSessionLifetime Lifetime { get; } = new(new() { HoldOpen = holdOpen });
        public Gate ReadGate { get; } = new();
        public Gate WriteGate { get; } = new();
        public Gate CallbackGate { get; } = new();
        public TaskCompletionSource ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource SecondRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Func<CommunicationSessionId, CommunicationReadPlan, long, CommunicationSampleBatch>? Result { get; set; }
        public int Reads => Volatile.Read(ref _reads);
        public int Writes => Volatile.Read(ref _writes);
        public int MaximumConcurrent => Volatile.Read(ref _maximum);
        public bool UnsafeStop { get; private set; }
        public bool UnsafeDispose { get; private set; }
        public Task Stopped => Lifetime.Stopped;
        public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
        public Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId id, CommunicationReadPlan plan, CancellationToken token)
        {
            if (syncRead) ReadGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            return ReadCore(id, plan, token);
        }
        private async Task<CommunicationSampleBatch> ReadCore(CommunicationSessionId id, CommunicationReadPlan plan, CancellationToken token)
        {
            Enter(); var number = Interlocked.Increment(ref _reads); if (number == 2) SecondRead.TrySetResult();
            if (holdCallback || failCallback) token.UnsafeRegister(_ =>
            {
                Interlocked.Increment(ref _callbacks);
                try
                {
                    if (!holdCallback) CallbackGate.Release();
                    CallbackGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
                    if (failCallback) throw new InvalidOperationException("fixture-sensitive-callback");
                }
                finally { Interlocked.Decrement(ref _callbacks); }
            }, null);
            try
            {
                await ReadGate.WaitAsync(CancellationToken.None);
                return Result?.Invoke(id, plan, number - 1) ?? Batch(id, "P", number - 1, CommunicationValue.FromInt64(42));
            }
            finally { Interlocked.Decrement(ref _active); ReadReturned.TrySetResult(); }
        }
        public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        {
            Enter(); Interlocked.Increment(ref _writes);
            try
            {
                if (!attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys)) return;
                await WriteGate.WaitAsync(CancellationToken.None);
                foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
            }
            finally { Interlocked.Decrement(ref _active); }
        }
        private void Enter()
        {
            var active = Interlocked.Increment(ref _active);
            int seen; do { seen = Volatile.Read(ref _maximum); if (seen >= active) return; } while (Interlocked.CompareExchange(ref _maximum, active, seen) != seen);
        }
        public void RequestAbort() => Lifetime.RequestAbort();
        public Task StopAsync(CancellationToken token) { UnsafeStop |= Volatile.Read(ref _active) != 0 || Volatile.Read(ref _callbacks) != 0; return Lifetime.StopAsync(token); }
        public ValueTask DisposeAsync() { UnsafeDispose |= Volatile.Read(ref _active) != 0 || Volatile.Read(ref _callbacks) != 0; return Lifetime.DisposeAsync(); }
    }
}
