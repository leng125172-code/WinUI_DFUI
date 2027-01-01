// ============================================================================
// 文件名称 / File Name   : CommunicationSimulatorTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 核对连续读取后的停机等待 / Check shutdown after successive reads
//                          2027-01-01 Codex 逐台核对首轮错峰和稳定周期 / Check initial slots and subsequent periods
// 功能说明 / Description : 验证 CommunicationSimulator 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationSimulator.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对模拟设备与采样。
//                          Checks simulated devices and samples using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationSimulator 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationSimulator.</para>
/// </summary>
[TestClass]
public sealed class CommunicationSimulatorTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(5);

    /// <summary>
    /// 前 32 次读取已完成。并发停机和释放必须等到第 33 次读取实际退出。
    /// <para>Concurrent stop and disposal must drain read 33 even after 32 synchronous completions.</para>
    /// </summary>
    /// <returns>等待最后一次读取退出及会话释放。 / Waits for the last read and session release.</returns>
    [TestMethod]
    public async Task StopsShareTheCurrentReadAfterManyCompletedReads()
    {
        var clock = new ManualCommunicationTimeProvider();
        var device = Device([new(SimulatorOperation.Read, 33, Delay, SimulatorDelayCancellation.Uninterruptible)]);
        var catalog = new SimulatorCatalog([device]);
        await using var session = Create(catalog, clock: clock);
        await session.OpenAsync(default);
        for (var index = 0; index < 32; index++)
            await session.ReadAsync(session.Session, device.ReadPlan, default).WaitAsync(Deadline);
        var read = session.ReadAsync(session.Session, device.ReadPlan, default);
        await clock.WaitForTimerScheduledAsync(Delay).WaitAsync(Deadline);
        var stop = session.StopAsync(default);
        var other = session.StopAsync(default);
        var disposal = session.DisposeAsync().AsTask();
        var pending = !stop.IsCompleted && !other.IsCompleted && !disposal.IsCompleted &&
            session.GetSnapshot().ActiveOperation && catalog.GetSnapshot("D").ActiveSession == session.Session;
        clock.Advance(Delay);
        Assert.IsTrue(pending);
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => read.WaitAsync(Deadline));
        await Task.WhenAll(stop, other, disposal).WaitAsync(Deadline);
        Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
        Assert.IsFalse(session.GetSnapshot().ActiveOperation);
        Assert.AreEqual(32L, catalog.GetSnapshot("D").SuccessfulReads);
        Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
        Assert.AreEqual(0, clock.PendingTimers);
    }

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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 FactoryAndConstructionAreColdAndDisposalBeforeOpenDoesNotClaimDevice，核对触发条件和可观察结果。
    /// <para>Checks that factory And Construction Are Cold And Disposal Before Open Does Not Claim Device.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 CommunicationTransportException。
    /// <para>Checks that Factory Rejects Unknown Capability Device Session And Parameters by requiring CommunicationTransportException.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Immutable Definitions Copy Collections And Reject Unbounded Inputs by requiring ArgumentException.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Point And Fault Ranges Are Validated Before Any Session by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 AllSevenValueKindsRoundTripAndBinaryDataRemainsImmutable，核对触发条件和可观察结果。
    /// <para>Checks that all Seven Value Kinds Round Trip And Binary Data Remains Immutable.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>left.Samples[1].Value!.ToObject()</c>，期望结果为 <c>((i + 1) % 3) % 2 != 0</c>。
    /// <para>Checks that Seeded Profiles Are Reproducible With Explicit Time And Connection Fences by comparing <c>left.Samples[1].Value!.ToObject()</c> with <c>((i + 1) % 3) % 2 != 0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>batch.Samples[0].Value!.ToObject()</c>，期望结果为 <c>10L</c>。
    /// <para>Checks that Quality Script Does Not Invent Zero And Only Affects Its Ordinal by comparing <c>batch.Samples[0].Value!.ToObject()</c> with <c>10L</c>.</para>
    /// </summary>
    /// <param name="quality">传给 AreEqual 的 CommunicationQuality 输入。 / CommunicationQuality input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 CommunicationTransportException。
    /// <para>Checks that Read Plan Rejects Unknown Address Kind Size And Old Session by requiring CommunicationTransportException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>readError.Kind</c>，期望结果为 <c>kind</c>。
    /// <para>Checks that Read Racing Reported Disconnect Keeps Its Original Failure by comparing <c>readError.Kind</c> with <c>kind</c>.</para>
    /// </summary>
    /// <param name="kind">传给 AreEqual 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 SessionClaimIsExclusiveAndFailedClaimCannotReleaseAnotherOwner，核对触发条件和可观察结果。
    /// <para>Checks that session Claim Is Exclusive And Failed Claim Cannot Release Another Owner.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SessionClaimIsExclusiveAndFailedClaimCannotReleaseAnotherOwner()
    {
        var catalog = new SimulatorCatalog([Device()]); await using var a = Create(catalog); await using var b = Create(catalog, Identity(2));
        await a.OpenAsync(default); await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => b.OpenAsync(default));
        await b.StopAsync(default); Assert.AreEqual(a.Session, catalog.GetSnapshot("D").ActiveSession);
        await a.StopAsync(default); Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
        await using var c = Create(catalog, Identity(3)); await c.OpenAsync(default); Assert.AreEqual(c.Session, catalog.GetSnapshot("D").ActiveSession);
    }

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 CommunicationTransportException。
    /// <para>Checks that Repeated Stop Dispose And Abort After Release Are Harmless And Cannot Restart by requiring CommunicationTransportException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RepeatedStopDisposeAndAbortAfterReleaseAreHarmlessAndCannotRestart()
    {
        var catalog = new SimulatorCatalog([Device()]); var session = Create(catalog); await session.OpenAsync(default);
        // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
        // [AI-Note] Observe all pending tasks rather than just the first completion.
        await Task.WhenAll(session.StopAsync(default), session.StopAsync(default)); await session.DisposeAsync(); await session.DisposeAsync();
        session.RequestAbort(); Assert.AreEqual(0, session.GetSnapshot().AbortRequests); Assert.IsTrue(session.GetSnapshot().Disposed);
        Assert.IsTrue(session.Stopped.IsCompletedSuccessfully); Assert.IsNull(catalog.GetSnapshot("D").ActiveSession);
        await Assert.ThrowsExactlyAsync<CommunicationTransportException>(() => session.OpenAsync(default));
    }

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 CancellationAndStopNeverPretendDelayedReadHasReturned，核对触发条件和可观察结果。
    /// <para>Checks that cancellation And Stop Never Pretend Delayed Read Has Returned.</para>
    /// </summary>
    /// <param name="behavior">传给 CancellationAndStopNeverPretendDelayedReadHasReturned 的 SimulatorDelayCancellation 输入。 / SimulatorDelayCancellation input to CancellationAndStopNeverPretendDelayedReadHasReturned.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancelled Stop Wait Does Not Release Uninterruptible Open Or Allow Another Session by comparing <c>clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 ConcurrentAbortStopAndDisposeDrainCancellationBeforeReturning，核对触发条件和可观察结果。
    /// <para>Checks that concurrent Abort Stop And Dispose Drain Cancellation Before Returning.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 HeldReadRejectsConcurrentReadAndWriteWithoutCrossingTheWriteFence，核对触发条件和可观察结果。
    /// <para>Checks that held Read Rejects Concurrent Read And Write Without Crossing The Write Fence.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 RejectedWriteCannotCrossSendFenceOrMutateState，核对触发条件和可观察结果。
    /// <para>Checks that rejected Write Cannot Cross Send Fence Or Mutate State.</para>
    /// </summary>
    /// <param name="reason">解释拒绝或中止的原因。 / Reason for rejection or interruption.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>catalog.ReservedStateBytes</c>，期望结果为 <c>4L</c>。
    /// <para>Checks that Logical State Quota Rejects Oversized Replacement Before Send by comparing <c>catalog.ReservedStateBytes</c> with <c>4L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LogicalStateQuotaRejectsOversizedReplacementBeforeSend()
    {
        var device = new SimulatorDevice("D", [new("P", CommunicationValue.FromText("a"), true, 1024)], allowWrites: true, limits: new(1, 4));
        var catalog = new SimulatorCatalog([device]); await using var session = Create(catalog); await session.OpenAsync(default);
        var write = Write(session.Session, changes: [KeyValuePair.Create("P", CommunicationValue.FromText("abc"))]);
        await session.ExecuteAsync(write, default); Assert.AreEqual(CommunicationWriteFailure.QueueFull, write.GetSnapshot()["P"].Failure);
        Assert.AreEqual(3L, catalog.GetSnapshot("D").StateBytes); Assert.AreEqual(4L, catalog.ReservedStateBytes);
    }

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 CompareAndSwapAndWrittenStateSurviveNewConnectionWithoutReplayingAnIntent，核对触发条件和可观察结果。
    /// <para>Checks that compare And Swap And Written State Survive New Connection Without Replaying An Intent.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 AcknowledgementAndAppliedStateAreIndependentAndPartialPrefixesAreOrdinal，核对触发条件和可观察结果。
    /// <para>Checks that acknowledgement And Applied State Are Independent And Partial Prefixes Are Ordinal.</para>
    /// </summary>
    /// <param name="applied">传给 AreEqual 的 int 输入。 / int input to AreEqual.</param>
    /// <param name="acked">传给 AreEqual 的 int 输入。 / int input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancellation At Different Write Stages Keeps Actual Effect And Sending Fence by comparing <c>clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="position">传给 AreEqual 的 SimulatorWriteDelayPosition 输入。 / SimulatorWriteDelayPosition input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Fault Notification Does Not Pretend Stopped And Failure Script Runs Once Across Generations by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>h.Clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Real Host Uses Simulator Polling And Write Queue And Releases All Reservations by comparing <c>h.Clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>h.Runtime.TryEnqueue(original).Admission</c>，期望结果为 <c>CommunicationCommandAdmission.WrongSession</c>。
    /// <para>Checks that Host Recovery Retains Applied State And Never Replays Unknown Command by comparing <c>h.Runtime.TryEnqueue(original).Admission</c> with <c>CommunicationCommandAdmission.WrongSession</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationSimulatorTests 的场景 IndependentCatalogsGiveTwoHostsIndependentStateAndSessionClaims，核对触发条件和可观察结果。
    /// <para>Checks that independent Catalogs Give Two Hosts Independent State And Session Claims.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IndependentCatalogsGiveTwoHostsIndependentStateAndSessionClaims()
    {
        await using var a = new Harness([Device()]); await using var b = new Harness([Device()]); await a.Start(); await b.Start();
        var write = a.Runtime.TryEnqueue(Write(a.Session("D")).Request); await write.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(42L, a.Catalog.GetStoredValue("D", "P").ToObject()); Assert.AreEqual(10L, b.Catalog.GetStoredValue("D", "P").ToObject());
        Assert.AreNotEqual(a.Session("D"), b.Session("D")); await a.Stop(); Assert.IsNotNull(b.Catalog.GetSnapshot("D").ActiveSession);
    }

    /// <summary>
    /// 检查 CommunicationSimulator 场景结束时 <c>devices.All(d =&gt; h.Catalog.GetSnapshot(d.Id).ActiveSession is null)</c> 为真。
    /// <para>Checks that Twenty Devices Hundred Points Keep Fast And Slow Consumers Bounded With Exact Counts. The final condition <c>devices.All(d =&gt; h.Catalog.GetSnapshot(d.Id).ActiveSession is null)</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TwentyDevicesHundredPointsKeepFastAndSlowConsumersBoundedWithExactCounts()
    {
        // [AI-Note] 虚拟时钟只校验时序与计数。实际吞吐量按包消费压力测试记录。
        // [AI-Note] Use virtual time for timing and counts. Measure throughput in the separate package load run.
        var devices = Enumerable.Range(0, 20).Select(d => new SimulatorDevice("D" + d,
            Enumerable.Range(0, 100).Select(p => new SimulatorPoint("P" + p, CommunicationValue.FromInt64(p), true,
                signal: SimulatorSignal.Counter, cycleLength: 100)), allowWrites: true, seed: (ulong)d)).ToArray();
        await using var h = new Harness(devices, polling: true); await h.Start();
        await Until(() => h.Clock.PendingTimers == 20 && h.Runtime.GetSnapshot().Devices.All(d => d.Polling?.PublishedBatches == 1));
        var fast = devices.Select(d => h.Subscribe(d.Id)).ToArray();
        var slow = devices.Select(d => h.Subscribe(d.Id)).ToArray();
        var fifo = h.Runtime.TrySubscribe(h.Session("D0"), new(maximumSamples: 50, overflow: CommunicationSampleOverflow.DropOldest)).Subscription!;
        var ordered = devices.OrderBy(d => d.Id, StringComparer.Ordinal).ToArray();
        h.Clock.Advance(TimeSpan.FromMilliseconds(95));
        Assert.IsTrue(devices.All(d => h.Catalog.GetSnapshot(d.Id).SuccessfulReads == 1));
        for (var frame = 1; frame <= 20; frame++)
        {
            if (frame == 1)
            {
                for (var slot = 0; slot < ordered.Length; slot++)
                {
                    h.Clock.Advance(TimeSpan.FromMilliseconds(5));
                    await Until(() => h.Catalog.GetSnapshot(ordered[slot].Id).SuccessfulReads == 2);
                    Assert.IsTrue(ordered.Skip(slot + 1).All(d => h.Catalog.GetSnapshot(d.Id).SuccessfulReads == 1));
                }
            }
            else h.Clock.Advance(TimeSpan.FromMilliseconds(100));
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

    /// <summary>
    /// 在 CommunicationSimulator 场景下核对 <c>h.Clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Host Timeout Keeps Original Read Lease And Permit Until Uninterruptible Simulator Returns by comparing <c>h.Clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（devices, polling, reconnect, readTimeout）。
        /// <para>Initializes Harness with the supplied devices, polling, reconnect, readTimeout context.</para>
        /// </summary>
        /// <param name="devices">传给 Harness 的 SimulatorDevice[] 输入。 / SimulatorDevice[] input to Harness.</param>
        /// <param name="polling">用于初始化 EnablePolling 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize EnablePolling. Defaults to <c>false</c>.</param>
        /// <param name="reconnect">传给 Harness 的 bool 输入。省略时为 <c>false</c>。 / bool input to Harness. Defaults to <c>false</c>.</param>
        /// <param name="readTimeout">本次处理的 readTimeout 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for read timeout, bounded by the available length. Defaults to <c>null</c>.</param>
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
        /// <summary>
        /// 记录 Harness 场景中的 Host，用于核对预期和实际行为。
        /// <para>Captures host for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public IHost Host { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Catalog，用于核对预期和实际行为。
        /// <para>Captures catalog for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public SimulatorCatalog Catalog { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Clock，用于核对预期和实际行为。
        /// <para>Captures clock for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ManualCommunicationTimeProvider Clock { get; } = new();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
        /// <summary>
        /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
        /// <para>Upper bound used by the capacity policy.</para>
        /// </summary>
        public CommunicationCommandCapacity Capacity => Host.Services.GetRequiredService<CommunicationCommandCapacity>();
        /// <summary>
        /// 在 Harness 中核对 Session 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the session scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 Single 的 string 输入。 / string input to Single.</param>
        /// <returns>供调用方继续处理的 CommunicationSessionId 结果。 / CommunicationSessionId result for the caller of session.</returns>
        public CommunicationSessionId Session(string id) => Runtime.GetSnapshot().Devices.Single(d => d.Session.DeviceId == id).Session;
        /// <summary>
        /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
        /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
        /// </summary>
        /// <param name="id">传给 Session 的 string 输入。 / string input to Session.</param>
        /// <returns>供调用方继续处理的 CommunicationSampleSubscription 结果。 / CommunicationSampleSubscription result for the caller of subscribe.</returns>
        public CommunicationSampleSubscription Subscribe(string id) => Runtime.TrySubscribe(Session(id)).Subscription!;
        /// <summary>
        /// 在 Harness 中核对 Start 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start() { await Host.StartAsync(); await Runtime.Ready.WaitAsync(Deadline); }
        /// <summary>
        /// 在 Harness 中核对 Stop 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the stop scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task Stop() => Host.StopAsync().WaitAsync(Deadline);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            try { await Stop(); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        }
    }
}
