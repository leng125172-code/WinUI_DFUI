using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationSimulatorTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(5);
    private static SimulatorPoint Point(string id = "P", bool writable = true) => new(id, CommunicationValue.FromInt64(10), writable);
    private static SimulatorDevice Device(IEnumerable<SimulatorFault>? faults = null, bool writes = true, bool cas = false)
        => new("D", [Point(), Point("Q")], faults, writes, cas);
    private static CommunicationDeviceDefinition Definition(string id = "D") => new(id, "Simulated memory device", SimulatorSessionFactory.CapabilityId,
        null, CommunicationResourceIdentity.Named("simulation", id));
    private static CommunicationSessionId Identity(long generation = 1) => new("D", generation, Guid.NewGuid());
    private static SimulatorSession Create(SimulatorCatalog catalog, CommunicationSessionId? identity = null, TimeProvider? clock = null)
        => (SimulatorSession)new SimulatorSessionFactory(catalog, clock).Create(Definition(), identity ?? Identity());
    private static CommunicationWriteAttempt Write(CommunicationSessionId session, long? revision = null,
        IEnumerable<KeyValuePair<string, CommunicationValue>>? changes = null)
        => new(new(session, Guid.NewGuid(), "simulation-test", revision, changes ?? [KeyValuePair.Create("P", CommunicationValue.FromInt64(42))]));
    private static async Task Until(Func<bool> predicate)
    { using var timeout = new CancellationTokenSource(Deadline); while (!predicate()) await Task.Delay(1, timeout.Token); }

    [TestMethod]
    public async Task FactoryAndConstructionAreColdAndDisposalBeforeOpenDoesNotClaimDevice()
    {
        var clock = new ManualCommunicationTimeProvider(); var catalog = new SimulatorCatalog([Device()]);
        await using var session = Create(catalog, clock: clock);
        Assert.IsTrue(session.GetSnapshot().IsSimulation); Assert.IsFalse(session.GetSnapshot().Online);
        Assert.IsNull(catalog.GetSnapshot("D").ActiveSession); Assert.AreEqual(0L, catalog.GetSnapshot("D").OpenCalls);
        Assert.AreEqual(0, clock.PendingTimers); Assert.IsFalse(session.Failure.IsCompleted);
        await session.DisposeAsync(); Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
        Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
    }

    [TestMethod]
    public void FactoryRejectsUnknownCapabilityDeviceSessionAndParameters()
    {
        var catalog = new SimulatorCatalog([Device()]); var factory = new SimulatorSessionFactory(catalog);
        Assert.ThrowsExactly<ArgumentNullException>(() => new SimulatorSessionFactory(null!));
        Assert.ThrowsExactly<CommunicationTransportException>(() => factory.Create(new("D", "D", "other"), Identity()));
        Assert.ThrowsExactly<CommunicationTransportException>(() => factory.Create(Definition("X"), Identity()));
        Assert.ThrowsExactly<CommunicationTransportException>(() => factory.Create(Definition("X"), new("X", 1, Guid.NewGuid())));
        Assert.ThrowsExactly<CommunicationTransportException>(() => factory.Create(new("D", "D", SimulatorSessionFactory.CapabilityId,
            [KeyValuePair.Create("endpoint", "not-used")]), Identity()));
    }

    [TestMethod]
    public void ImmutableDefinitionsCopyCollectionsAndRejectUnboundedInputs()
    {
        var points = new List<SimulatorPoint> { Point() }; var faults = new List<SimulatorFault> { new(SimulatorOperation.Read, 1) };
        var device = new SimulatorDevice("D", points, faults); points.Clear(); faults.Clear();
        var devices = new List<SimulatorDevice> { device }; var catalog = new SimulatorCatalog(devices); devices.Clear();
        Assert.AreEqual(1, device.Points.Count); Assert.AreEqual(1, catalog.Devices.Count);
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorDevice("D", []));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorDevice("D", [Point(), Point()]));
        static IEnumerable<SimulatorPoint> InfinitePoints() { for (var i = 0; ; i++) yield return Point("P" + i); }
        static IEnumerable<SimulatorFault> InfiniteFaults() { for (var i = 1; ; i++) yield return new(SimulatorOperation.Read, i); }
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorDevice("D", InfinitePoints(), limits: new(2)));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorDevice("D", [Point()], InfiniteFaults()));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorDevice("D", [Point()], [new(SimulatorOperation.Read, 1), new(SimulatorOperation.Read, 1)]));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorCatalog([device, device]));
        static IEnumerable<SimulatorDevice> InfiniteDevices() { for (var i = 0; ; i++) yield return new("D" + i, [Point()]); }
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorCatalog(InfiniteDevices(), maximumDevices: 2));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorCatalog([device], maximumReservedStateBytes: 100));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorCatalog([Device()], maximumPoints: 1));
    }

    [TestMethod]
    public void PointAndFaultRangesAreValidatedBeforeAnySession()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorPoint("P", CommunicationValue.FromText("界"), maximumValueBytes: 2));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorPoint("P", CommunicationValue.FromText("x"), signal: SimulatorSignal.Counter));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorPoint("P", CommunicationValue.FromInt64(1), signal: SimulatorSignal.Toggle));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorPoint("P", CommunicationValue.FromInt64(long.MaxValue), signal: SimulatorSignal.Counter));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorPoint("P", CommunicationValue.FromUInt64(0), signal: SimulatorSignal.Counter, step: -1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SimulatorPoint("P", CommunicationValue.FromInt64(0), quality: (CommunicationQuality)99));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SimulatorFault(SimulatorOperation.Open, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SimulatorFault(SimulatorOperation.Open, 1, TimeSpan.FromMinutes(2)));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Open, 1, readQuality: CommunicationQuality.Bad));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Read, 1, applyPoints: 1));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Write, 1, applyPoints: 4097));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Write, 1, acknowledgePoints: 1, disconnectAfterWrite: CommunicationFailureKind.TransientTransport));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Write, 1, failureBefore: CommunicationFailureKind.Timeout, writeDelayPosition: SimulatorWriteDelayPosition.AfterSend));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Write, 1, rejectWrite: CommunicationWriteFailure.PermissionDenied, applyPoints: 1));
        Assert.ThrowsExactly<ArgumentException>(() => new SimulatorFault(SimulatorOperation.Read, 1, failureBefore: CommunicationFailureKind.Timeout, readQuality: CommunicationQuality.Bad));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new SimulatorFault(SimulatorOperation.Write, 1, rejectWrite: CommunicationWriteFailure.None));
    }

    [TestMethod]
    public async Task AllSevenValueKindsRoundTripAndBinaryDataRemainsImmutable()
    {
        CommunicationValue[] values = [CommunicationValue.FromBoolean(true), CommunicationValue.FromInt64(-10), CommunicationValue.FromUInt64(20),
            CommunicationValue.FromFloat64(3.5), CommunicationValue.FromDecimal(4.5m), CommunicationValue.FromText("模拟"), CommunicationValue.FromBytes([1, 2, 3])];
        var device = new SimulatorDevice("D", values.Select((v, i) => new SimulatorPoint("P" + i, v)));
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog); await session.OpenAsync(default);
        var batch = await session.ReadAsync(session.Session, device.ReadPlan, default);
        Assert.AreEqual(7, batch.Samples.Count);
        for (var i = 0; i < values.Length; i++) Assert.AreEqual(values[i].Kind, batch.Samples[i].Value!.Kind);
        var bytes = (byte[])batch.Samples[6].Value!.ToObject(); bytes[0] = 99;
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, (byte[])catalog.GetStoredValue("D", "P6").ToObject());
    }

    [TestMethod]
    public async Task SeededProfilesAreReproducibleWithExplicitTimeAndConnectionFences()
    {
        var device = new SimulatorDevice("D", [new("N", CommunicationValue.FromInt64(10), signal: SimulatorSignal.Counter, step: 2, cycleLength: 3),
            new("B", CommunicationValue.FromBoolean(false), signal: SimulatorSignal.Toggle, cycleLength: 3)], seed: 1);
        var clock = new ManualCommunicationTimeProvider(); var identity = Identity();
        await using var a = Create(new([device]), identity, clock); await using var b = Create(new([device]), identity, clock);
        await a.OpenAsync(default); await b.OpenAsync(default);
        long[] expected = [12, 14, 10, 12];
        for (var i = 0; i < expected.Length; i++)
        {
            var left = await a.ReadAsync(identity, device.ReadPlan, default); var right = await b.ReadAsync(identity, device.ReadPlan, default);
            Assert.AreEqual(expected[i], left.Samples[0].Value!.ToObject()); Assert.AreEqual(left.Samples[0].Value!.ToObject(), right.Samples[0].Value!.ToObject());
            Assert.AreEqual((long)i, left.Samples[0].Sequence); Assert.AreEqual(identity, left.Session);
            Assert.AreEqual(clock.GetUtcNow(), left.Samples[0].ReceivedAt); Assert.IsNull(left.Samples[0].SourceTimestamp);
            Assert.AreEqual(((i + 1) % 3) % 2 != 0, left.Samples[1].Value!.ToObject()); clock.Advance(TimeSpan.FromMilliseconds(100));
        }
    }

    [TestMethod]
    [DataRow(CommunicationQuality.Good)]
    [DataRow(CommunicationQuality.Uncertain)]
    [DataRow(CommunicationQuality.Bad)]
    [DataRow(CommunicationQuality.Stale)]
    public async Task QualityScriptDoesNotInventZeroAndOnlyAffectsItsOrdinal(CommunicationQuality quality)
    {
        var device = Device([new(SimulatorOperation.Read, 1, readQuality: quality)]); var catalog = new SimulatorCatalog([device]);
        await using var session = Create(catalog); await session.OpenAsync(default);
        var batch = await session.ReadAsync(session.Session, device.ReadPlan, default); Assert.AreEqual(quality, batch.Samples[0].Quality);
        if (quality is CommunicationQuality.Bad or CommunicationQuality.Stale) Assert.IsNull(batch.Samples[0].Value);
        else Assert.AreEqual(10L, batch.Samples[0].Value!.ToObject());
        Assert.AreEqual(CommunicationQuality.Good, (await session.ReadAsync(session.Session, device.ReadPlan, default)).Samples[0].Quality);
    }

    [TestMethod]
    public async Task ReadPlanRejectsUnknownAddressKindSizeAndOldSession()
    {
        var device = Device(); await using var session = Create(new([device])); await session.OpenAsync(default);
        CommunicationReadPoint[] invalid = [new("X", "sim/X", CommunicationValueKind.Int64), new("P", "wrong", CommunicationValueKind.Int64),
            new("P", "sim/P", CommunicationValueKind.Text), new("P", "sim/P", CommunicationValueKind.Int64, 1)];
        foreach (var point in invalid)
            await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.ReadAsync(session.Session, new([point]), default));
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.ReadAsync(Identity(2), device.ReadPlan, default));
    }

    [TestMethod]
    [DataRow(CommunicationFailureKind.TransientTransport)]
    [DataRow(CommunicationFailureKind.LicenseDenied)]
    public async Task ReadRacingReportedDisconnectKeepsItsOriginalFailure(CommunicationFailureKind kind)
    {
        var device = Device([new(SimulatorOperation.Write, 1, disconnectAfterWrite: kind)]);
        await using var session = Create(new([device]));
        await session.OpenAsync(default);
        var writeError = await Assert.ThrowsExactlyAsync<CommunicationTransportException>(
            () => session.ExecuteAsync(Write(session.Session), default));
        Assert.AreEqual(kind, writeError.Kind);
        Assert.AreEqual(kind, await session.Failure.WaitAsync(Deadline));
        var readError = await Assert.ThrowsExactlyAsync<CommunicationTransportException>(
            () => session.ReadAsync(session.Session, device.ReadPlan, default));
        Assert.AreEqual(kind, readError.Kind);
    }

    [TestMethod]
    public async Task SessionClaimIsExclusiveAndFailedClaimCannotReleaseAnotherOwner()
    {
        var catalog = new SimulatorCatalog([Device()]); await using var a = Create(catalog); await using var b = Create(catalog, Identity(2));
        await a.OpenAsync(default); await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => b.OpenAsync(default));
        await b.StopAsync(default); Assert.AreEqual(a.Session, catalog.GetSnapshot("D").ActiveSession);
        await a.StopAsync(default); Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
        await using var c = Create(catalog, Identity(3)); await c.OpenAsync(default); Assert.AreEqual(c.Session, catalog.GetSnapshot("D").ActiveSession);
    }

    [TestMethod]
    public async Task RepeatedStopDisposeAndAbortAfterReleaseAreHarmlessAndCannotRestart()
    {
        var catalog = new SimulatorCatalog([Device()]); var session = Create(catalog); await session.OpenAsync(default);
        await Task.WhenAll(session.StopAsync(default), session.StopAsync(default)); await session.DisposeAsync(); await session.DisposeAsync();
        session.RequestAbort(); Assert.AreEqual(0, session.GetSnapshot().AbortRequests); Assert.IsTrue(session.GetSnapshot().Disposed);
        Assert.IsTrue(session.Stopped.IsCompletedSuccessfully); Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.OpenAsync(default));
    }

    [TestMethod]
    [DataRow(SimulatorDelayCancellation.Cooperative)]
    [DataRow(SimulatorDelayCancellation.UntilAbort)]
    [DataRow(SimulatorDelayCancellation.Uninterruptible)]
    public async Task CancellationAndStopNeverPretendDelayedReadHasReturned(SimulatorDelayCancellation behavior)
    {
        var clock = new ManualCommunicationTimeProvider(); var device = Device([new(SimulatorOperation.Read, 1, Delay, behavior)]);
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog, clock: clock); await session.OpenAsync(default);
        using var cancellation = new CancellationTokenSource(); var read = session.ReadAsync(session.Session, device.ReadPlan, cancellation.Token);
        await clock.WaitForTimerScheduledAsync(Delay).WaitAsync(Deadline); cancellation.Cancel(); var stop = session.StopAsync(default);
        if (behavior != SimulatorDelayCancellation.Cooperative)
        {
            Assert.IsFalse(read.IsCompleted); Assert.IsFalse(stop.IsCompleted); Assert.IsFalse(session.Stopped.IsCompleted);
            Assert.AreEqual(session.Session, catalog.GetSnapshot("D").ActiveSession);
            if (behavior == SimulatorDelayCancellation.UntilAbort) session.RequestAbort(); else clock.Advance(Delay);
        }
        var error = await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => read.WaitAsync(Deadline));
        Assert.AreEqual(cancellation.Token, error.CancellationToken); await stop.WaitAsync(Deadline);
        Assert.IsNull(catalog.GetSnapshot("D").ActiveSession); Assert.AreEqual(0, clock.PendingTimers); Assert.AreEqual(0L, catalog.GetSnapshot("D").SuccessfulReads);
    }

    [TestMethod]
    public async Task CancelledStopWaitDoesNotReleaseUninterruptibleOpenOrAllowAnotherSession()
    {
        var clock = new ManualCommunicationTimeProvider(); var catalog = new SimulatorCatalog([Device([new(SimulatorOperation.Open, 1, Delay, SimulatorDelayCancellation.Uninterruptible)])]);
        await using var session = Create(catalog, clock: clock); var opening = session.OpenAsync(default); await clock.WaitForTimerScheduledAsync(Delay);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(() => session.StopAsync(cancel.Token));
        Assert.IsFalse(session.Stopped.IsCompleted); await using var other = Create(catalog, Identity(2), clock);
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => other.OpenAsync(default));
        clock.Advance(Delay); await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => opening.WaitAsync(Deadline));
        await session.Stopped.WaitAsync(Deadline); Assert.AreEqual(0, clock.PendingTimers);
    }

    [TestMethod]
    public async Task ConcurrentAbortStopAndDisposeDrainCancellationBeforeReturning()
    {
        for (var i = 0; i < 40; i++)
        {
            var catalog = new SimulatorCatalog([Device()]); var session = Create(catalog); await session.OpenAsync(default);
            await Task.WhenAll(Task.Run(session.RequestAbort), Task.Run(() => session.StopAsync(default)), Task.Run(async () => await session.DisposeAsync())).WaitAsync(Deadline);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully); Assert.IsNull(catalog.GetSnapshot("D").ActiveSession); session.RequestAbort();
        }
    }

    [TestMethod]
    public async Task HeldReadRejectsConcurrentReadAndWriteWithoutCrossingTheWriteFence()
    {
        var clock = new ManualCommunicationTimeProvider(); var device = Device([new(SimulatorOperation.Read, 1, Delay, SimulatorDelayCancellation.Uninterruptible)]);
        await using var session = Create(new([device]), clock: clock); await session.OpenAsync(default);
        var read = session.ReadAsync(session.Session, device.ReadPlan, default); await clock.WaitForTimerScheduledAsync(Delay);
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.ReadAsync(session.Session, device.ReadPlan, default));
        var write = Write(session.Session); await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.ExecuteAsync(write, default));
        Assert.AreEqual(CommunicationWriteStage.PendingSend, write.GetSnapshot()["P"].Stage);
        clock.Advance(Delay); await read.WaitAsync(Deadline);
    }

    [TestMethod]
    [DataRow("disabled")]
    [DataRow("readonly")]
    [DataRow("unknown")]
    [DataRow("kind")]
    [DataRow("size")]
    [DataRow("revision")]
    [DataRow("unsupported-cas")]
    public async Task RejectedWriteCannotCrossSendFenceOrMutateState(string reason)
    {
        var point = reason == "size" ? new SimulatorPoint("P", CommunicationValue.FromText("a"), true, 2) : Point(writable: reason != "readonly");
        var device = new SimulatorDevice("D", [point], allowWrites: reason != "disabled", supportsCompareAndSwap: reason == "revision");
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog); await session.OpenAsync(default);
        var value = reason == "size" ? CommunicationValue.FromText("abc") : reason == "kind" ? CommunicationValue.FromBoolean(true) : CommunicationValue.FromInt64(42);
        var write = Write(session.Session, reason is "revision" or "unsupported-cas" ? 1 : null, [KeyValuePair.Create(reason == "unknown" ? "X" : "P", value)]);
        await session.ExecuteAsync(write, default); var progress = write.GetSnapshot().Single().Value;
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, progress.Stage);
        Assert.AreEqual(reason switch { "revision" => CommunicationWriteFailure.RevisionConflict, "unsupported-cas" or "kind" or "size" => CommunicationWriteFailure.UnsupportedOperation, _ => CommunicationWriteFailure.PermissionDenied }, progress.Failure);
        Assert.AreEqual(0L, catalog.GetSnapshot("D").Revision); Assert.AreEqual(point.InitialValue.ToObject(), catalog.GetStoredValue("D", "P").ToObject());
    }

    [TestMethod]
    public async Task LogicalStateQuotaRejectsOversizedReplacementBeforeSend()
    {
        var device = new SimulatorDevice("D", [new("P", CommunicationValue.FromText("a"), true, 1024)], allowWrites: true, limits: new(1, 4));
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog); await session.OpenAsync(default);
        var write = Write(session.Session, changes: [KeyValuePair.Create("P", CommunicationValue.FromText("abc"))]);
        await session.ExecuteAsync(write, default); Assert.AreEqual(CommunicationWriteFailure.QueueFull, write.GetSnapshot()["P"].Failure);
        Assert.AreEqual(3L, catalog.GetSnapshot("D").StateBytes); Assert.AreEqual(4L, catalog.ReservedStateBytes);
    }

    [TestMethod]
    public async Task CompareAndSwapAndWrittenStateSurviveNewConnectionWithoutReplayingAnIntent()
    {
        var device = Device([new(SimulatorOperation.Write, 3, rejectWrite: CommunicationWriteFailure.PermissionDenied)], cas: true);
        var catalog = new SimulatorCatalog([device]); await using var a = Create(catalog); await a.OpenAsync(default);
        var write = Write(a.Session, 0); await a.ExecuteAsync(write, default);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, write.GetSnapshot()["P"].Stage); Assert.AreEqual(1L, catalog.GetSnapshot("D").Revision);
        var conflict = Write(a.Session, 0); await a.ExecuteAsync(conflict, default); Assert.AreEqual(CommunicationWriteFailure.RevisionConflict, conflict.GetSnapshot()["P"].Failure);
        var denied = Write(a.Session, 1); await a.ExecuteAsync(denied, default); Assert.AreEqual(CommunicationWriteFailure.PermissionDenied, denied.GetSnapshot()["P"].Failure);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, denied.GetSnapshot()["P"].Stage); Assert.AreEqual(1L, catalog.GetSnapshot("D").Revision);
        await a.StopAsync(default); await using var b = Create(catalog, Identity(2)); await b.OpenAsync(default);
        Assert.AreEqual(42L, (await b.ReadAsync(b.Session, device.ReadPlan, default)).Samples[0].Value!.ToObject());
        var old = Write(a.Session); await b.ExecuteAsync(old, default); Assert.AreEqual(CommunicationWriteFailure.WrongSession, old.GetSnapshot()["P"].Failure);
        Assert.AreEqual(3L, catalog.GetSnapshot("D").WriteCalls); // Old-session request never reached the device.
    }

    [TestMethod]
    [DataRow(0, 2)]
    [DataRow(2, 0)]
    [DataRow(1, 1)]
    public async Task AcknowledgementAndAppliedStateAreIndependentAndPartialPrefixesAreOrdinal(int applied, int acked)
    {
        var device = Device([new(SimulatorOperation.Write, 1, applyPoints: applied, acknowledgePoints: acked)]); var catalog = new SimulatorCatalog([device]);
        await using var session = Create(catalog); await session.OpenAsync(default);
        var write = Write(session.Session, changes: [KeyValuePair.Create("Q", CommunicationValue.FromInt64(30)), KeyValuePair.Create("P", CommunicationValue.FromInt64(20))]);
        await session.ExecuteAsync(write, default);
        Assert.AreEqual(applied > 0 ? 20L : 10L, catalog.GetStoredValue("D", "P").ToObject());
        Assert.AreEqual(applied > 1 ? 30L : 10L, catalog.GetStoredValue("D", "Q").ToObject());
        var snapshot = write.GetSnapshot(); Assert.AreEqual(acked > 0 ? CommunicationWriteStage.Acknowledged : CommunicationWriteStage.Sent, snapshot["P"].Stage);
        Assert.AreEqual(acked > 1 ? CommunicationWriteStage.Acknowledged : CommunicationWriteStage.Sent, snapshot["Q"].Stage);
        Assert.AreEqual(applied > 0 ? 1L : 0L, catalog.GetSnapshot("D").AppliedWrites);
    }

    [TestMethod]
    [DataRow(SimulatorWriteDelayPosition.BeforeSend)]
    [DataRow(SimulatorWriteDelayPosition.AfterSend)]
    [DataRow(SimulatorWriteDelayPosition.AfterApply)]
    public async Task CancellationAtDifferentWriteStagesKeepsActualEffectAndSendingFence(SimulatorWriteDelayPosition position)
    {
        var clock = new ManualCommunicationTimeProvider(); var device = Device([new(SimulatorOperation.Write, 1, Delay, writeDelayPosition: position)]);
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog, clock: clock); await session.OpenAsync(default);
        var attempt = Write(session.Session); using var cancellation = new CancellationTokenSource(); var operation = session.ExecuteAsync(attempt, cancellation.Token);
        await clock.WaitForTimerScheduledAsync(Delay).WaitAsync(Deadline); cancellation.Cancel();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => operation.WaitAsync(Deadline));
        Assert.AreEqual(position == SimulatorWriteDelayPosition.BeforeSend ? CommunicationWriteStage.PendingSend : CommunicationWriteStage.Sent, attempt.GetSnapshot()["P"].Stage);
        Assert.AreEqual(position == SimulatorWriteDelayPosition.AfterApply ? 42L : 10L, catalog.GetStoredValue("D", "P").ToObject());
        Assert.AreEqual(0, clock.PendingTimers);
    }

    [TestMethod]
    public async Task FaultNotificationDoesNotPretendStoppedAndFailureScriptRunsOnceAcrossGenerations()
    {
        var catalog = new SimulatorCatalog([Device([new(SimulatorOperation.Open, 1, failureBefore: CommunicationFailureKind.LicenseDenied)])]);
        await using var a = Create(catalog); var error = await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => a.OpenAsync(default));
        Assert.AreEqual(CommunicationFailureKind.LicenseDenied, error.Kind); Assert.AreEqual(error.Kind, await a.Failure);
        Assert.IsFalse(a.Stopped.IsCompleted); Assert.AreEqual(a.Session, catalog.GetSnapshot("D").ActiveSession);
        await a.StopAsync(default); await using var b = Create(catalog, Identity(2)); await b.OpenAsync(default);
        catalog.Disconnect("D"); Assert.AreEqual(CommunicationFailureKind.TransientTransport, await b.Failure);
        Assert.IsFalse(b.Stopped.IsCompleted); Assert.AreEqual(2L, catalog.GetSnapshot("D").OpenCalls);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => catalog.Disconnect("D", (CommunicationFailureKind)99));
    }

    [TestMethod]
    public async Task RealHostUsesSimulatorPollingAndWriteQueueAndReleasesAllReservations()
    {
        await using var h = new Harness([Device()], polling: true); await h.Start();
        var sub = h.Subscribe("D"); await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(100)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(100)); var samples = await sub.ReadAsync().WaitAsync(Deadline);
        Assert.AreEqual(2, samples.Samples.Count); Assert.IsTrue(samples.Samples.All(s => s.Quality == CommunicationQuality.Good));
        var submission = h.Runtime.TryEnqueue(Write(h.Session("D")).Request); var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, result.Progress["P"].Stage); Assert.AreEqual(42L, h.Catalog.GetStoredValue("D", "P").ToObject());
        await h.Stop(); Assert.IsTrue((await sub.ReadAsync().WaitAsync(Deadline)).Completed); Assert.IsNull(h.Catalog.GetSnapshot("D").ActiveSession);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.AreEqual(0, h.Capacity.GetSnapshot().Outstanding); Assert.AreEqual(0, h.Clock.PendingTimers);
    }

    [TestMethod]
    public async Task HostRecoveryRetainsAppliedStateAndNeverReplaysUnknownCommand()
    {
        await using var h = new Harness([Device([new(SimulatorOperation.Write, 1, disconnectAfterWrite: CommunicationFailureKind.TransientTransport)])], reconnect: true);
        await h.Start(); var original = Write(h.Session("D")).Request; var submission = h.Runtime.TryEnqueue(original);
        var result = await submission.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(CommunicationWriteStage.Indeterminate, result.Progress["P"].Stage);
        await Until(() => h.Runtime.GetSnapshot().Devices[0].State == CommunicationManagedSessionState.Backoff);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(500)).WaitAsync(Deadline);
        Assert.IsNull(h.Catalog.GetSnapshot("D").ActiveSession); h.Clock.Advance(TimeSpan.FromMilliseconds(500));
        await Until(() => h.Session("D").Generation == 2 && h.Runtime.GetSnapshot().Devices[0].State == CommunicationManagedSessionState.Online);
        Assert.AreEqual(42L, h.Catalog.GetStoredValue("D", "P").ToObject()); Assert.AreEqual(1L, h.Catalog.GetSnapshot("D").WriteCalls);
        var replay = new CommunicationWriteRequest(h.Session("D"), original.OperationId, original.Actor, null, original.Changes);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(replay).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(original).Admission);
    }

    [TestMethod]
    public async Task IndependentCatalogsGiveTwoHostsIndependentStateAndSessionClaims()
    {
        await using var a = new Harness([Device()]); await using var b = new Harness([Device()]); await a.Start(); await b.Start();
        var write = a.Runtime.TryEnqueue(Write(a.Session("D")).Request); await write.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(42L, a.Catalog.GetStoredValue("D", "P").ToObject()); Assert.AreEqual(10L, b.Catalog.GetStoredValue("D", "P").ToObject());
        Assert.AreNotEqual(a.Session("D"), b.Session("D")); await a.Stop(); Assert.IsNotNull(b.Catalog.GetSnapshot("D").ActiveSession);
    }

    [TestMethod]
    public async Task TwentyDevicesHundredPointsKeepFastAndSlowConsumersBoundedWithExactCounts()
    {
        // Twenty virtual 100ms frames are a deterministic contract check, not real-time pressure or soak.
        var devices = Enumerable.Range(0, 20).Select(d => new SimulatorDevice("D" + d,
            Enumerable.Range(0, 100).Select(p => new SimulatorPoint("P" + p, CommunicationValue.FromInt64(p), true,
                signal: SimulatorSignal.Counter, cycleLength: 100)), allowWrites: true, seed: (ulong)d)).ToArray();
        await using var h = new Harness(devices, polling: true); await h.Start();
        await Until(() => h.Clock.PendingTimers == 20 && h.Runtime.GetSnapshot().Devices.All(d => d.Polling?.PublishedBatches == 1));
        var fast = devices.Select(d => h.Subscribe(d.Id)).ToArray();
        var slow = devices.Select(d => h.Subscribe(d.Id)).ToArray();
        var fifo = h.Runtime.TrySubscribe(h.Session("D0"), new(maximumSamples: 50, overflow: CommunicationSampleOverflow.DropOldest)).Subscription!;
        for (var frame = 1; frame <= 20; frame++)
        {
            h.Clock.Advance(TimeSpan.FromMilliseconds(100));
            await Until(() => h.Clock.PendingTimers == 20 && h.Runtime.GetSnapshot().Devices.All(d => d.Polling?.PublishedBatches == frame + 1));
            foreach (var subscriber in fast) Assert.AreEqual(100, (await subscriber.ReadAsync().WaitAsync(Deadline)).Samples.Count);
            var write = new CommunicationWriteRequest(h.Session("D0"), Guid.NewGuid(), "simulation-test", null,
                [KeyValuePair.Create("P0", CommunicationValue.FromInt64(frame))]);
            var result = await h.Runtime.TryEnqueue(write).Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationWriteStage.Acknowledged, result.Progress["P0"].Stage);
        }
        foreach (var subscriber in fast)
        {
            var snapshot = subscriber.GetSnapshot(); Assert.AreEqual(2000L, snapshot.Offered); Assert.AreEqual(2000L, snapshot.Delivered);
            Assert.AreEqual(0L, snapshot.Dropped + snapshot.Coalesced); Assert.AreEqual(0, snapshot.BufferedSamples);
        }
        foreach (var subscriber in slow)
        {
            var snapshot = subscriber.GetSnapshot(); Assert.AreEqual(2000L, snapshot.Offered); Assert.AreEqual(1900L, snapshot.Coalesced);
            Assert.AreEqual(100, snapshot.BufferedSamples); Assert.AreEqual(0L, snapshot.Dropped); Assert.IsTrue(snapshot.PeakBufferedSamples <= 100);
            Assert.AreEqual(snapshot.Offered, snapshot.Delivered + snapshot.Coalesced + snapshot.Dropped + snapshot.BufferedSamples);
        }
        var dropped = fifo.GetSnapshot(); Assert.AreEqual(2000L, dropped.Offered); Assert.AreEqual(1950L, dropped.Dropped); Assert.AreEqual(50, dropped.BufferedSamples);
        Assert.AreEqual(20L, h.Catalog.GetSnapshot("D0").AppliedWrites); Assert.AreEqual(2000, h.Hub.GetSnapshot().Points);
        Assert.IsTrue(h.Catalog.Devices.Values.All(d => h.Catalog.GetSnapshot(d.Id).SuccessfulReads == 21));
        await h.Stop(); Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Capacity.GetSnapshot().Outstanding);
        Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, h.Hub.GetSnapshot().ReservedBufferBytes);
        Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(0, h.Clock.PendingTimers);
        Assert.IsTrue(devices.All(d => h.Catalog.GetSnapshot(d.Id).ActiveSession is null));
    }

    [TestMethod]
    public async Task HostTimeoutKeepsOriginalReadLeaseAndPermitUntilUninterruptibleSimulatorReturns()
    {
        await using var h = new Harness([Device([new(SimulatorOperation.Read, 1, Delay, SimulatorDelayCancellation.Uninterruptible)])],
            polling: true, readTimeout: TimeSpan.FromSeconds(1)); await h.Start();
        await h.Clock.WaitForTimerScheduledAsync(Delay).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromSeconds(1)); await Until(() => h.Runtime.GetSnapshot().Devices[0].State == CommunicationManagedSessionState.Draining);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(2)).WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Leases.Count);
        Assert.IsNotNull(h.Catalog.GetSnapshot("D").ActiveSession); Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted);
        h.Clock.Advance(TimeSpan.FromSeconds(2));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        await h.Runtime.ResourcesReleased.WaitAsync(Deadline); Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Leases.Count);
        Assert.IsNull(h.Catalog.GetSnapshot("D").ActiveSession); Assert.AreEqual(0L, h.Catalog.GetSnapshot("D").SuccessfulReads);
        Assert.AreEqual(0, h.Clock.PendingTimers);
    }

    private sealed class Harness : IAsyncDisposable
    {
        public Harness(SimulatorDevice[] devices, bool polling = false, bool reconnect = false, TimeSpan? readTimeout = null)
        {
            Catalog = new(devices); var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders(); builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Catalog); builder.Services.AddSingleton<TimeProvider>(Clock);
            builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
            builder.Services.AddDfuiCommunication(o =>
            {
                o.EnableConnections = true; o.EnableWrites = true; o.EnablePolling = polling; o.Reconnect = new(reconnect, jitterFraction: 0);
                foreach (var device in devices) { o.AddDevice(Definition(device.Id)); if (polling) o.AddPolling(new(device.Id, device.ReadPlan, new(readTimeout: readTimeout))); }
            }); Host = builder.Build();
        }
        public IHost Host { get; }
        public SimulatorCatalog Catalog { get; }
        public ManualCommunicationTimeProvider Clock { get; } = new();
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
        public CommunicationCommandCapacity Capacity => Host.Services.GetRequiredService<CommunicationCommandCapacity>();
        public CommunicationSessionId Session(string id) => Runtime.GetSnapshot().Devices.Single(d => d.Session.DeviceId == id).Session;
        public CommunicationSampleSubscription Subscribe(string id) => Runtime.TrySubscribe(Session(id)).Subscription!;
        public async Task Start() { await Host.StartAsync(); await Runtime.Ready.WaitAsync(Deadline); }
        public Task Stop() => Host.StopAsync().WaitAsync(Deadline);
        public async ValueTask DisposeAsync()
        {
            try { await Stop(); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        }
    }
}
