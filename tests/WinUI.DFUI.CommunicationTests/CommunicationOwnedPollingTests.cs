// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedPollingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 支持注入计时器并暂停第二次读取 / Allow timer injection and a pause on the second read
// 功能说明 / Description : 验证 CommunicationOwnedPolling 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationOwnedPolling.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对点位轮询。
//                          Checks point polling using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationOwnedPolling 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationOwnedPolling.</para>
/// </summary>
[TestClass]
public sealed partial class CommunicationOwnedPollingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static CommunicationReadPoint Point(string id = "P") => new(id, "fixture-address", CommunicationValueKind.Int64, 8);
    private static CommunicationReadPlan Plan(params CommunicationReadPoint[] points) => new(points.Length == 0 ? [Point()] : points);

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Read Plan Is An Immutable Bounded Typed Contract by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Infinite Read Plans And Oversized Address Configuration Are Bounded by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void InfiniteReadPlansAndOversizedAddressConfigurationAreBounded()
    {
        static IEnumerable<CommunicationReadPoint> Infinite() { for (var i = 0; ; i++) yield return Point("P" + i); }
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan(Infinite(), new(2)));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationReadPlan(
            Enumerable.Range(0, 100).Select(i => new CommunicationReadPoint("P" + i, new string('界', 1024), CommunicationValueKind.Int64))));
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.Reads</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Construction And Pending Handshake Cannot Start Polling by comparing <c>h.Driver.Reads</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Explicit Polling Publishes Real Typed Evidence Into Owned Subscription by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 的场景 BadNullReadingIsPublishedWithoutInventingZero，核对触发条件和可观察结果。
    /// <para>Checks that bad Null Reading Is Published Without Inventing Zero.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BadNullReadingIsPublishedWithoutInventingZero()
    {
        await using var h = new Harness(); h.Driver.Result = (s, _, n) => Batch(s, "P", n, null, CommunicationQuality.Bad);
        await h.Start(); var sub = h.Subscribe(); h.Driver.ReadGate.Release();
        var sample = (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single();
        Assert.AreEqual(CommunicationQuality.Bad, sample.Quality); Assert.IsNull(sample.Value);
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.TrySubscribe().Admission</c>，期望结果为 <c>CommunicationSampleSubscriptionAdmission.Closed</c>。
    /// <para>Checks that Owner Without Polling Opt In Does Not Invoke Read Capable Session by comparing <c>h.Owner.TrySubscribe().Admission</c> with <c>CommunicationSampleSubscriptionAdmission.Closed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OwnerWithoutPollingOptInDoesNotInvokeReadCapableSession()
    {
        await using var h = new Harness(polling: false); await h.Start();
        Assert.AreEqual(0, h.Driver.Reads); Assert.IsNull(h.Owner.GetPollingSnapshot()); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, h.Owner.TrySubscribe().Admission);
    }

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 拒绝不符合约束的输入，预期抛出 CommunicationSessionLifecycleException。
    /// <para>Checks that Configured Polling Requires Actual Executor And Does Not Pretend Ready by requiring CommunicationSessionLifecycleException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stream Capacity Failure Fails Startup And Still Disposes Original Session by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.MaximumConcurrent</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Slow Read Cannot Overlap Queued Write Or Accumulate Polling Ticks by comparing <c>h.Driver.MaximumConcurrent</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.MaximumConcurrent</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Polling Waits For Real Write And Does Not Hold An Extra Global Permit by comparing <c>h.Driver.MaximumConcurrent</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Stop Cannot Release Permits Or Dispose Before Actual Read And Callbacks Return by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Cancelling Only Stop Wait Does Not Abandon Read Ownership by comparing <c>h.Driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationOwnedPolling 场景结束时 <c>h.Driver.UnsafeDispose</c> 为假。
    /// <para>Checks that Read Deadline Signals Failure But Abort Cannot Pretend The Original Read Ended. The final condition <c>h.Driver.UnsafeDispose</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Late Read With Undispatched Timer Cannot Become Successful Evidence by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LateReadWithUndispatchedTimerCannotBecomeSuccessfulEvidence()
    {
        await using var h = new Harness(); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        h.Clock.ElapseWithoutRunningTimers(ReadTimeout); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedBatches);
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Budget.GetSnapshot().SynchronousActive</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Synchronous Read Fallback Still Has Independent Deadline And Abort by comparing <c>h.Budget.GetSnapshot().SynchronousActive</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationOwnedPolling 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Throwing Read Callback Is Retained And Fails Without Leaking Vendor Message. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ThrowingReadCallbackIsRetainedAndFailsWithoutLeakingVendorMessage()
    {
        await using var h = new Harness(failCallback: true); await h.Start(); await h.Driver.ReadGate.Reached.WaitAsync(Deadline);
        var stop = h.Owner.StopAsync(); await h.Driver.CallbackGate.Reached.WaitAsync(Deadline); h.Driver.ReadGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationSessionFailure.ReadCancellationCallbackFailed, error.Failure);
        Assert.IsNull(error.InnerException); Assert.IsFalse(error.ToString().Contains("sensitive")); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedSamples</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Invalid Read Schemas And Sessions Are Rejected Before Publishing by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedSamples</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 的场景 OversizedTypedReadValueAndMissingPointAreNotAccepted，核对触发条件和可观察结果。
    /// <para>Checks that oversized Typed Read Value And Missing Point Are Not Accepted.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Repeated Sequence Fails Without Publishing Duplicate Cycle by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedBatches</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Budget.GetSnapshot().Active</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Pending Global Read Admission Cancels Without Invoking Driver by comparing <c>h.Budget.GetSnapshot().Active</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.Reads</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Unsubscribing Does Not Stop Acquisition And No Subscribers Do Not Create Replay by comparing <c>h.Driver.Reads</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnsubscribingDoesNotStopAcquisitionAndNoSubscribersDoNotCreateReplay()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Subscribe(); await sub.DisposeAsync();
        h.Driver.ReadGate.Release(); await WaitUntil(() => h.Hub.GetSnapshot().UnobservedSamples == 1);
        Assert.AreEqual(1L, h.Hub.GetSnapshot().UnobservedSamples); Assert.IsFalse(h.Owner.Completion.IsCompleted);
        var next = h.Subscribe(); var pending = next.ReadAsync(); Assert.IsFalse(pending.IsCompleted);
        h.Clock.Advance(Interval); Assert.AreEqual(1, (await pending.WaitAsync(Deadline)).Samples.Count);
        Assert.AreEqual(2, h.Driver.Reads);
    }

    /// <summary>
    /// 检查 CommunicationOwnedPolling 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Read Exception Stops Owner With Sanitized Failure And No Sample. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ReadExceptionStopsOwnerWithSanitizedFailureAndNoSample 所要求的操作。 / The current state prevents completion of read exception stops owner with sanitized failure and no sample.</exception>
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

    /// <summary>
    /// 验证 CommunicationOwnedPollingTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Stopping Before Start Cannot Create Stream Or Driver by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StoppingBeforeStartCannotCreateStreamOrDriver()
    {
        await using var h = new Harness(); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Factory.CreateCalls); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => h.Owner.StartAsync());
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Driver.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop Cancels Queued Write Without Sending After Held Read Returns by comparing <c>h.Driver.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationOwnedPolling 场景结束时 <c>h.Owner.Completion.IsCompleted</c> 为假。
    /// <para>Checks that Slow Subscriber Remains Bounded While Owner Keeps Polling. The final condition <c>h.Owner.Completion.IsCompleted</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SlowSubscriberRemainsBoundedWhileOwnerKeepsPolling()
    {
        await using var h = new Harness(); await h.Start(); var sub = h.Owner.TrySubscribe(new(1, 64)).Subscription!;
        h.Driver.ReadGate.Release(); await h.Clock.WaitForTimerScheduledAsync(Interval).WaitAsync(Deadline);
        h.Clock.Advance(Interval); await h.Driver.SecondRead.Task.WaitAsync(Deadline);
        await WaitUntil(() => h.Owner.GetPollingSnapshot()?.PublishedBatches == 2);
        var result = await sub.ReadAsync().WaitAsync(Deadline);
        Assert.AreEqual(1L, result.Samples.Single().Sequence); Assert.AreEqual(1L, result.Statistics.Coalesced);
        Assert.AreEqual(2L, h.Owner.GetPollingSnapshot()!.PublishedBatches); Assert.IsFalse(h.Owner.Completion.IsCompleted);
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Owner.GetPollingSnapshot()!.PublishedSamples</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Total Response Payload Budget Is Checked Even When Individual Values Fit by comparing <c>h.Owner.GetPollingSnapshot()!.PublishedSamples</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TotalResponsePayloadBudgetIsCheckedEvenWhenIndividualValuesFit()
    {
        await using var h = new Harness(plan: new([Point()], new(maximumPayloadBytes: 1)));
        await h.Start(); h.Driver.ReadGate.Release();
        Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, await h.Owner.FailureObserved.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Completion.WaitAsync(Deadline));
        Assert.AreEqual(0L, h.Owner.GetPollingSnapshot()!.PublishedSamples);
    }

    /// <summary>
    /// 在 CommunicationOwnedPolling 场景下核对 <c>h.Factory.CreateCalls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that One Owner Cannot Split Read And Write Across Different Host Budgets by comparing <c>h.Factory.CreateCalls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（holdOpen, holdCallback, failCallback, syncRead）。
        /// <para>Initializes Harness with the supplied holdOpen, holdCallback, failCallback, syncRead context.</para>
        /// </summary>
        /// <param name="holdOpen">传给 Harness 的 bool 输入。省略时为 <c>false</c>。 / bool input to Harness. Defaults to <c>false</c>.</param>
        /// <param name="holdCallback">传给 Harness 的 bool 输入。省略时为 <c>false</c>。 / bool input to Harness. Defaults to <c>false</c>.</param>
        /// <param name="failCallback">传给 Harness 的 bool 输入。省略时为 <c>false</c>。 / bool input to Harness. Defaults to <c>false</c>.</param>
        /// <param name="syncRead">本次调用的 syncRead 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for sync read in this operation. Defaults to <c>false</c>.</param>
        /// <param name="polling">本次调用的 polling 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for polling in this operation. Defaults to <c>true</c>.</param>
        /// <param name="plan">本次调用的 plan 输入，按 CommunicationReadPlan? 约定处理。省略时为 <c>null</c>。 / CommunicationReadPlan? input for plan in this operation. Defaults to <c>null</c>.</param>
        /// <param name="timeProvider">可替换默认手动时钟以核对读取时限。 / Optional replacement for the manual clock to exercise read deadlines.</param>
        public Harness(bool holdOpen = false, bool holdCallback = false, bool failCallback = false, bool syncRead = false,
            bool polling = true, CommunicationReadPlan? plan = null, TimeProvider? timeProvider = null)
        {
            Driver = new(holdOpen, holdCallback, failCallback, syncRead); Factory = new((_, _) => Driver);
            var id = new CommunicationSessionId("D", 1, Guid.NewGuid());
            Owner = new(Factory, new("D", "模拟", "fixture:read"), id,
                new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(1)), timeProvider ?? Clock, null,
                new(Budget, kind: CommunicationIoKind.SynchronousFallback),
                polling ? new(plan ?? Plan(), Budget, Hub, new(Interval, ReadTimeout)) : null);
        }
        /// <summary>
        /// 记录 Harness 场景中的 Clock，用于核对预期和实际行为。
        /// <para>Captures clock for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ManualCommunicationTimeProvider Clock { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Budget，用于核对预期和实际行为。
        /// <para>Captures budget for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public CommunicationIoBudget Budget { get; } = new(new(1, 1, 4));
        /// <summary>
        /// 记录 Harness 场景中的 Hub，用于核对预期和实际行为。
        /// <para>Captures hub for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public CommunicationSampleHub Hub { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Driver，用于核对预期和实际行为。
        /// <para>Captures driver for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Fixture Driver { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Factory，用于核对预期和实际行为。
        /// <para>Captures factory for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ControlledSessionFactory Factory { get; }
        /// <summary>
        /// 当前连接代次的会话快照，尚未建立或已移除时可为空。
        /// <para>Snapshot of the current session generation, absent before creation or after removal.</para>
        /// </summary>
        public CommunicationSessionOwner Owner { get; }
        /// <summary>
        /// 在 Harness 中核对 Start 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start() { await Owner.StartAsync(); await Owner.Ready.WaitAsync(Deadline); }
        /// <summary>
        /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
        /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 CommunicationSampleSubscription 结果。 / CommunicationSampleSubscription result for the caller of subscribe.</returns>
        public CommunicationSampleSubscription Subscribe()
        { var result = Owner.TrySubscribe(); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        /// <summary>
        /// 在 Harness 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 CommunicationWriteRequest 结果。 / CommunicationWriteRequest result for the caller of write.</returns>
        public CommunicationWriteRequest Write() => new(Owner.Session, Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            var stop = Owner.StopAsync(); Driver.ReadGate.Release(); Driver.CallbackGate.Release(); Driver.WriteGate.Release(); Driver.Lifetime.OpenGate.Release();
            Driver.SecondReadGate?.Release();
            try { await stop.WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            try { await Owner.DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            await Hub.DisposeAsync(); await Budget.DisposeAsync();
        }
    }

    private sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Gate 的 Reached 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Reached milestone in Gate without relying on fixed delays.</para>
        /// </summary>
        public Task Reached => _reached.Task;
        /// <summary>
        /// 在 Gate 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        public void Release() => _released.TrySetResult();
        /// <summary>
        /// 在 Gate 中核对 Wait 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the wait scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitAsync(CancellationToken token) { _reached.TrySetResult(); return _released.Task.WaitAsync(token); }
    }

    private sealed class Fixture(bool holdOpen, bool holdCallback, bool failCallback, bool syncRead)
        : ICommunicationSessionLifetime, ICommunicationReadExecutor, ICommunicationWriteExecutor
    {
        private int _reads, _writes, _active, _maximum, _callbacks;
        /// <summary>
        /// 记录 Fixture 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; } = new(new() { HoldOpen = holdOpen });
        /// <summary>
        /// 记录 Fixture 场景中的 ReadGate，用于核对预期和实际行为。
        /// <para>Captures read gate for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public Gate ReadGate { get; } = new();
        /// <summary>
        /// 记录 Fixture 场景中的 WriteGate，用于核对预期和实际行为。
        /// <para>Captures write gate for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public Gate WriteGate { get; } = new();
        /// <summary>
        /// 记录 Fixture 场景中的 CallbackGate，用于核对预期和实际行为。
        /// <para>Captures callback gate for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public Gate CallbackGate { get; } = new();
        /// <summary>
        /// 供等待方观察 Fixture 的 Read Returned 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Read Returned milestone in Fixture without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Fixture 的 Second Read 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Second Read milestone in Fixture without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource SecondRead { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        // [AI-Note] 旧回调触发时保持第二次读取在途，直接观察驱动收到的取消令牌。
        // [AI-Note] Keep the second call in flight and inspect its token when an old callback fires.
        internal Gate? SecondReadGate { get; set; }
        internal CancellationToken SecondReadToken { get; private set; }
        /// <summary>
        /// 记录 Fixture 场景中的 Result，用于核对预期和实际行为。
        /// <para>Captures result for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public Func<CommunicationSessionId, CommunicationReadPlan, long, CommunicationSampleBatch>? Result { get; set; }
        /// <summary>
        /// 供 Fixture 核对 Reads 的当前观测值，并发更新后应重新读取。
        /// <para>Observed reads in Fixture. Read again after concurrent updates.</para>
        /// </summary>
        public int Reads => Volatile.Read(ref _reads);
        /// <summary>
        /// 供 Fixture 核对 Writes 的当前观测值，并发更新后应重新读取。
        /// <para>Observed writes in Fixture. Read again after concurrent updates.</para>
        /// </summary>
        public int Writes => Volatile.Read(ref _writes);
        /// <summary>
        /// 用于 Fixture 的 Maximum Concurrent 边界判断，应在分配或执行前核对。
        /// <para>Bounds maximum concurrent in Fixture. Check it before allocating or starting work.</para>
        /// </summary>
        public int MaximumConcurrent => Volatile.Read(ref _maximum);
        /// <summary>
        /// 供 Fixture 在处理 Unsafe Stop 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for unsafe stop in Fixture. Re-evaluate after a state change.</para>
        /// </summary>
        public bool UnsafeStop { get; private set; }
        /// <summary>
        /// 供 Fixture 在处理 Unsafe Dispose 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for unsafe dispose in Fixture. Re-evaluate after a state change.</para>
        /// </summary>
        public bool UnsafeDispose { get; private set; }
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Lifetime.Stopped;
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 在 Fixture 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in Fixture within the supplied test conditions.</para>
        /// </remarks>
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
                if (number == 2 && SecondReadGate is { } gate)
                {
                    SecondReadToken = token;
                    await gate.WaitAsync(CancellationToken.None);
                }
                return Result?.Invoke(id, plan, number - 1) ?? Batch(id, "P", number - 1, CommunicationValue.FromInt64(42));
            }
            finally { Interlocked.Decrement(ref _active); ReadReturned.TrySetResult(); }
        }
        /// <inheritdoc />
        /// <remarks>
        /// 在 Fixture 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in Fixture within the supplied test conditions.</para>
        /// </remarks>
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
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Lifetime.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken token) { UnsafeStop |= Volatile.Read(ref _active) != 0 || Volatile.Read(ref _callbacks) != 0; return Lifetime.StopAsync(token); }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() { UnsafeDispose |= Volatile.Read(ref _active) != 0 || Volatile.Read(ref _callbacks) != 0; return Lifetime.DisposeAsync(); }
    }
}
