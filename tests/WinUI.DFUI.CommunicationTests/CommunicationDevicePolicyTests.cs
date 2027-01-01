// ============================================================================
// 文件名称 / File Name   : CommunicationDevicePolicyTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2027-01-01 Codex 按必需设备的时段推进 / Advance to the required device's slot
// 功能说明 / Description : 验证 CommunicationDevicePolicy 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationDevicePolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对设备连接策略。
//                          Checks device connection policies using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;
using Attempt = WinUI.DFUI.CommunicationTests.CommunicationHostReconnectTests.Attempt;
using Harness = WinUI.DFUI.CommunicationTests.CommunicationHostReconnectTests.Harness;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationDevicePolicy 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationDevicePolicy.</para>
/// </summary>
[TestClass]
public sealed class CommunicationDevicePolicyTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static void OptionalFirst(CommunicationOptions options) => options.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional));
    private static async Task Until(Func<bool> predicate)
    { using var timeout = new CancellationTokenSource(Deadline); while (!predicate()) await Task.Delay(1, timeout.Token); }
    private static CommunicationWriteRequest Write(Harness h, int index = 1) => new(h.Session(index), Guid.NewGuid(), "fixture-actor", null,
        [KeyValuePair.Create("P", CommunicationValue.FromInt64(7))]);
    private static async Task AssertHealthyWrite(Harness h, int index = 1)
    {
        h.Attempts[index][0].Writer.WriteGate.Release(); var submission = h.Runtime.TryEnqueue(Write(h, index));
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, submission.Admission);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, (await submission.Ticket.Completion.WaitAsync(Deadline)).Progress["P"].Stage);
    }
    private static void AssertDegraded(Harness h)
    {
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(0, h.Runtime.GetSnapshot().Failures.Count); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
        Assert.AreEqual(0, h.Attempts[1][0].Lifetime.StopCalls);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>options.EnableWrites</c> 为假。
    /// <para>Checks that Policy Input And Metadata Capacity Are Bounded And No Io Is Enabled. The final condition <c>options.EnableWrites</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void PolicyInputAndMetadataCapacityAreBoundedAndNoIoIsEnabled()
    {
        Assert.AreEqual(CommunicationDeviceRequirement.Required, new CommunicationDevicePolicy("D").Requirement);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy(" D"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy("\ud800"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy("D\n"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationDevicePolicy("D", (CommunicationDeviceRequirement)99));
        var options = new CommunicationOptions(); for (var i = 0; i < 4096; i++) options.AddDevicePolicy(new("D" + i));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddDevicePolicy(new("overflow")));
        Assert.IsFalse(options.EnableConnections); Assert.IsFalse(options.EnablePolling); Assert.IsFalse(options.EnableWrites);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Invalid Policy Configuration Fails Before Factory Construction by comparing <c>h.Probe.Created.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="kind">传给 InvalidPolicyConfigurationFailsBeforeFactoryConstruction 的 string 输入。 / string input to InvalidPolicyConfigurationFailsBeforeFactoryConstruction.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow("unknown")]
    [DataRow("duplicate")]
    [DataRow("conflicting")]
    public async Task InvalidPolicyConfigurationFailsBeforeFactoryConstruction(string kind)
    {
        await using var h = new Harness([[new()]], reconnect: false, extra: o =>
        {
            o.AddDevicePolicy(new(kind == "unknown" ? "missing" : "D0", CommunicationDeviceRequirement.Optional));
            if (kind != "unknown") o.AddDevicePolicy(new("D0", kind == "conflicting" ? CommunicationDeviceRequirement.Required : CommunicationDeviceRequirement.Optional));
        });
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Probe.Created.Count);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that First Policy Snapshot Survives Monitor Eviction by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FirstPolicySnapshotSurvivesMonitorEviction()
    {
        var runs = 0;
        await using var h = new Harness([[new()], [new()]], reconnect: false, connections: false, extra: o =>
        { runs++; o.AddDevicePolicy(new("D0", runs == 1 ? CommunicationDeviceRequirement.Optional : CommunicationDeviceRequirement.Required)); });
        h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>();
        await h.Host.StartAsync(); var config = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        var original = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, config.DevicePolicies["D0"].Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Required, h.Device(1).Requirement);
        Assert.ThrowsExactly<InvalidOperationException>(() => original.AddDevicePolicy(new("D1")));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<CommunicationDevicePolicy>)original.DevicePolicies).Clear());
        h.Host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName);
        var recreated = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.AreEqual(CommunicationDeviceRequirement.Required, recreated.DevicePolicies.Single().Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, config.DevicePolicies["D0"].Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, h.Device().Requirement); Assert.AreEqual(0, h.Probe.Constructions);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Missing Policy Keeps Required Failure Rollback Behavior. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MissingPolicyKeepsRequiredFailureRollbackBehavior()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.LicenseDenied)], [new()]], reconnect: false);
        await h.Host.StartAsync(); await h.Failed(); Assert.AreEqual(CommunicationDeviceRequirement.Required, h.Device().Requirement);
        Assert.AreEqual(CommunicationSupervisorState.Faulted, h.Runtime.GetSnapshot().State); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Leases.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Safe Optional Startup Failure Does Not Stop Required Device And Remains Visible by comparing <c>h.Leases.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="kind">用于初始化 FactoryFailure 的 CommunicationFailureKind 值。 / CommunicationFailureKind value used to initialize FactoryFailure.</param>
    /// <param name="factoryFailure">传给 SafeOptionalStartupFailureDoesNotStopRequiredDeviceAndRemainsVisible 的 bool 输入。 / bool input to SafeOptionalStartupFailureDoesNotStopRequiredDeviceAndRemainsVisible.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown, false)]
    [DataRow(CommunicationFailureKind.LicenseDenied, false)]
    [DataRow(CommunicationFailureKind.AuthorizationDenied, false)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration, false)]
    [DataRow(CommunicationFailureKind.TransientTransport, false)]
    [DataRow(CommunicationFailureKind.TransientTransport, true)]
    public async Task SafeOptionalStartupFailureDoesNotStopRequiredDeviceAndRemainsVisible(CommunicationFailureKind kind, bool factoryFailure)
    {
        var failed = factoryFailure ? new Attempt { FactoryFailure = kind } : new Attempt(kind);
        await using var h = new Harness([[failed], [new()]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.IsFalse(h.Device().HasLease); Assert.IsFalse(h.Device().HasScope); Assert.AreEqual(1, failed.ScopeAttempts);
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == kind)); Assert.AreEqual(0, h.Device().RetriesUsed);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        await AssertHealthyWrite(h); await h.Host.StopAsync().WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Leases.Count);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Runtime.GetSnapshot().ActiveStarts</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Required Devices Start First Even When Held Optional Is Configured First And Only One Slot Exists by comparing <c>h.Runtime.GetSnapshot().ActiveStarts</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RequiredDevicesStartFirstEvenWhenHeldOptionalIsConfiguredFirstAndOnlyOneSlotExists()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [new()]], reconnect: false, starts: 1, writes: true, extra: OptionalFirst);
        await h.Start(); await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual("D1", h.Probe.Created.First().Session!.DeviceId); Assert.AreEqual(CommunicationManagedSessionState.Online, h.Device(1).State);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().ActiveStarts); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
    }

    /// <summary>
    /// 验证 CommunicationDevicePolicyTests 的场景 NoRequiredDevicesMeansImmediateReadyButOptionalAdmissionStillRequiresItsOwnOnlineSession，核对触发条件和可观察结果。
    /// <para>Checks that no Required Devices Means Immediate Ready But Optional Admission Still Requires Its Own Online Session.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task NoRequiredDevicesMeansImmediateReadyButOptionalAdmissionStillRequiresItsOwnOnlineSession()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); var ready = h.Runtime.Ready;
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        await AssertHealthyWrite(h, 0); Assert.AreSame(ready, h.Runtime.Ready);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Device().RetriesUsed</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Optional Online Permanent Failure Isolated And Required Subscriptions Remain Available by comparing <c>h.Device().RetriesUsed</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalOnlinePermanentFailureIsolatedAndRequiredSubscriptionsRemainAvailable()
    {
        var optional = new Attempt(); var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[optional], [required]], reconnect: true, polling: true, writes: true, extra: OptionalFirst);
        await h.Start(); await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        await optional.ReadGate.Reached.WaitAsync(Deadline); optional.Report(CommunicationFailureKind.AuthenticationDenied);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining); AssertDegraded(h);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        var healthy = h.Runtime.TrySubscribe(h.Session(1)); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, healthy.Admission);
        optional.ReadGate.Release(); await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        // [AI-Note] D0 故障不重排 D1 的轮询时间。第二次读取仍在 150 ms，之后每 100 ms 一次。
        // [AI-Note] A fault on D0 leaves D1 at 150 ms for the second read and every 100 ms thereafter.
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(150)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(150));
        Assert.AreEqual(h.Session(1), (await healthy.Subscription!.ReadAsync().WaitAsync(Deadline)).Samples[0].Session);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(100)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(100));
        Assert.AreEqual(h.Session(1), (await healthy.Subscription.ReadAsync().WaitAsync(Deadline)).Samples[0].Session);
        await AssertHealthyWrite(h); Assert.AreEqual(0, h.Device().RetriesUsed); AssertDegraded(h);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Probe.UnsafeReplacement</c> 为假。
    /// <para>Checks that Optional Retry Changes Only Its Identity And Keeps Required Writes Open. The final condition <c>h.Probe.UnsafeReplacement</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalRetryChangesOnlyItsIdentityAndKeepsRequiredWritesOpen()
    {
        var first = new Attempt(); var next = new Attempt();
        await using var h = new Harness([[first, next], [new()]], reconnect: true, writes: true, extra: OptionalFirst);
        await h.Start(); await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        var before = h.Session(); var requiredIdentity = h.Session(1); first.Report(CommunicationFailureKind.TransientTransport); await h.Backoff();
        AssertDegraded(h); await AssertHealthyWrite(h);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered();
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        Assert.AreEqual(requiredIdentity, h.Session(1)); Assert.AreNotEqual(before.ConnectionId, h.Session().ConnectionId);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(new(before, Guid.NewGuid(), "fixture", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))])).Admission);
        next.Writer.WriteGate.Release(); var fresh = h.Runtime.TryEnqueue(Write(h, 0)); await fresh.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(1, next.Writer.Writes); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Optional Retry Exhaustion Stops Only That Device And Does Not Reset Its Budget. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalRetryExhaustionStopsOnlyThatDeviceAndDoesNotResetItsBudget()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new(CommunicationFailureKind.TransientTransport)], [new()]],
            maximumRetries: 1, writes: true, extra: OptionalFirst);
        await h.Start(); await h.Backoff(); h.Clock.Advance(TimeSpan.FromMilliseconds(500));
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, h.Device().LastReconnectPlan!.Decision);
        Assert.AreEqual(1, h.Device().RetriesUsed); h.Clock.Advance(TimeSpan.FromHours(1)); Assert.AreEqual(3, h.Probe.Created.Count);
        await AssertHealthyWrite(h); await h.Host.StopAsync().WaitAsync(Deadline); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Device().HasScope</c> 为假。
    /// <para>Checks that Optional Drain Retains Ownership And Does Not Block Healthy Device Admissions. The final condition <c>h.Device().HasScope</c> must be false.</para>
    /// </summary>
    /// <param name="held">用于初始化 HoldStop 的 string 值。 / string value used to initialize HoldStop.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow("stop")]
    [DataRow("stopped")]
    [DataRow("dispose")]
    [DataRow("scope")]
    public async Task OptionalDrainRetainsOwnershipAndDoesNotBlockHealthyDeviceAdmissions(string held)
    {
        var optional = new Attempt(lifetime: new() { HoldStop = held == "stop", HoldStoppedSignal = held == "stopped", HoldDispose = held == "dispose" }, holdScope: held == "scope");
        await using var h = new Harness([[optional], [new()]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); optional.Report(CommunicationFailureKind.TransientTransport);
        if (held == "stop") await optional.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        if (held == "stopped") await optional.Lifetime.StopFinished.WaitAsync(Deadline);
        if (held == "dispose") await optional.Lifetime.DisposeGate.Reached.WaitAsync(Deadline);
        if (held == "scope") await optional.ScopeGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Degraded);
        Assert.AreEqual(2, h.Leases.Count); Assert.IsTrue(h.Device().HasScope); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.StopGate.Release(); optional.Lifetime.ConfirmStopped(); optional.Lifetime.DisposeGate.Release(); optional.ScopeGate.Release();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); Assert.AreEqual(1, h.Leases.Count); Assert.IsFalse(h.Device().HasScope);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Device().HasScope</c> 为真。
    /// <para>Checks that Optional Unsafe Lifecycle Still Fails Whole Host Even When Reconnect Is Disabled. The final condition <c>h.Device().HasScope</c> must be true.</para>
    /// </summary>
    /// <param name="fault">用于初始化 Faults 的 ControlledSessionFaults 值。 / ControlledSessionFaults value used to initialize Faults.</param>
    /// <param name="normalStop">传给 OptionalUnsafeLifecycleStillFailsWholeHostEvenWhenReconnectIsDisabled 的 bool 输入。 / bool input to OptionalUnsafeLifecycleStillFailsWholeHostEvenWhenReconnectIsDisabled.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(ControlledSessionFaults.Stop, false)]
    [DataRow(ControlledSessionFaults.Dispose, false)]
    [DataRow(ControlledSessionFaults.StoppedSignal, false)]
    [DataRow(ControlledSessionFaults.CancellationCallback, false)]
    [DataRow(ControlledSessionFaults.Stop, true)]
    public async Task OptionalUnsafeLifecycleStillFailsWholeHostEvenWhenReconnectIsDisabled(ControlledSessionFaults fault, bool normalStop)
    {
        var optional = new Attempt(lifetime: new() { Faults = fault });
        await using var h = new Harness([[optional], [new()]], reconnect: false, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        if (normalStop) await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Host.StopAsync().WaitAsync(Deadline));
        else optional.Report(CommunicationFailureKind.TransientTransport);
        await h.Failed();
        Assert.AreEqual(CommunicationSupervisorState.Faulted, h.Runtime.GetSnapshot().State); Assert.AreEqual(1, h.Attempts[1][0].Lifetime.StopCalls);
        Assert.AreEqual(0, h.Device().RetriesUsed);
        if (fault is ControlledSessionFaults.Stop or ControlledSessionFaults.CancellationCallback) Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        else { Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope); }
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Optional Scope Failure Is Global And Never Repeated Or Retried by comparing <c>h.Probe.Created.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalScopeFailureIsGlobalAndNeverRepeatedOrRetried()
    {
        var optional = new Attempt(failScope: true);
        await using var h = new Harness([[optional, new()], [new()]], extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); optional.Report(CommunicationFailureKind.TransientTransport); await h.Failed();
        Assert.AreEqual(1, optional.ScopeAttempts); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope);
        Assert.IsTrue(h.Runtime.GetSnapshot().Failures.Contains(CommunicationSupervisorFailure.ScopeDisposeFailed)); Assert.AreEqual(2, h.Probe.Created.Count);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Optional Read And Callback Must Actually Finish Before Host Stop Can Complete by comparing <c>h.Probe.Created.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalReadAndCallbackMustActuallyFinishBeforeHostStopCanComplete()
    {
        var optional = new Attempt(holdReadCallback: true); var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[optional, new()], [required]], polling: true, writes: true, extra: OptionalFirst); await h.Start();
        await optional.ReadGate.Reached.WaitAsync(Deadline); optional.Report(CommunicationFailureKind.TransientTransport);
        await optional.CallbackGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Degraded);
        AssertDegraded(h); await AssertHealthyWrite(h);
        var stopping = h.Host.StopAsync();
        await Until(() => required.Lifetime.DisposeCalls == 1 && h.Leases.Count == 1);
        Assert.IsFalse(stopping.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Leases.Count);
        optional.ReadGate.Release(); await optional.ReadReturned.Task.WaitAsync(Deadline); Assert.IsFalse(stopping.IsCompleted);
        Assert.AreEqual(0, optional.Lifetime.StopCalls); optional.CallbackGate.Release(); await stopping.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Leases.Count); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(2, h.Probe.Created.Count);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Device().LastFaults.Any(f =&gt; f.Kind == CommunicationFailureKind.Timeout)</c> 为真。
    /// <para>Checks that Optional Open Timeout Retains Startup Slot Until The Original Call Returns While Required Stays Usable. The final condition <c>h.Device().LastFaults.Any(f =&gt; f.Kind == CommunicationFailureKind.Timeout)</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalOpenTimeoutRetainsStartupSlotUntilTheOriginalCallReturnsWhileRequiredStaysUsable()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [new()]], starts: 1, reconnect: false, writes: true,
            extra: o => { OptionalFirst(o); o.SessionOptions = new(TimeSpan.FromSeconds(1), TimeSpan.Zero); }); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromSeconds(1)); await optional.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(2, h.Leases.Count); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        Assert.AreEqual(0, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.Timeout));
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>optional.Lifetime.OpenCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Required Reconnecting Closes Optional Admissions Until Required Is Currently Online Again by comparing <c>optional.Lifetime.OpenCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RequiredReconnectingClosesOptionalAdmissionsUntilRequiredIsCurrentlyOnlineAgain()
    {
        var optional = new Attempt(); var required = new Attempt();
        await using var h = new Harness([[optional], [required, new()]], writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); required.Report(CommunicationFailureKind.TransientTransport); await h.Backoff(index: 1);
        Assert.AreEqual(CommunicationSupervisorState.Reconnecting, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online && h.Session(1).Generation == 2);
        await AssertHealthyWrite(h, 0); Assert.AreEqual(1, optional.Lifetime.OpenCalls);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Only Optional Device May Stay Faulted While Ready And Successful Stop Remain Well Defined. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OnlyOptionalDeviceMayStayFaultedWhileReadyAndSuccessfulStopRemainWellDefined()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.LicenseDenied)]], reconnect: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State); Assert.AreEqual(0, h.Runtime.GetSnapshot().Failures.Count);
        Assert.IsTrue(h.Runtime.Ready.IsCompletedSuccessfully); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
        Assert.AreEqual(0, h.Leases.Count); await h.Host.StopAsync().WaitAsync(Deadline); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 验证 CommunicationDevicePolicyTests 的场景 OnlineOptionalCannotAcceptNewWorkBeforeRequiredHandshakeCompletes，核对触发条件和可观察结果。
    /// <para>Checks that online Optional Cannot Accept New Work Before Required Handshake Completes.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OnlineOptionalCannotAcceptNewWorkBeforeRequiredHandshakeCompletes()
    {
        var optional = new Attempt(); var required = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [required]], polling: true, writes: true, extra: OptionalFirst); await h.Host.StartAsync();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        required.Lifetime.OpenGate.Release(); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, h.Runtime.TrySubscribe(h.Session()).Admission);
        optional.ReadGate.Release(); await AssertHealthyWrite(h, 0);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Runtime.TryEnqueue(request).Admission</c>，期望结果为 <c>CommunicationCommandAdmission.WrongSession</c>。
    /// <para>Checks that Optional Unknown Write Is Not Transferred Or Retargeted While Required Writes Continue by comparing <c>h.Runtime.TryEnqueue(request).Admission</c> with <c>CommunicationCommandAdmission.WrongSession</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalUnknownWriteIsNotTransferredOrRetargetedWhileRequiredWritesContinue()
    {
        var first = new Attempt(); var next = new Attempt();
        await using var h = new Harness([[first, next], [new()]], writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        var request = Write(h, 0); var sent = h.Runtime.TryEnqueue(request); await first.Writer.WriteGate.Reached.WaitAsync(Deadline);
        var queued = h.Runtime.TryEnqueue(Write(h, 0)); first.Report(CommunicationFailureKind.TransientTransport);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining); await AssertHealthyWrite(h);
        Assert.AreEqual(2, h.Probe.Created.Count); Assert.AreEqual(2, h.Leases.Count);
        await Until(() => sent.Ticket.GetSnapshot()["P"].Stage == CommunicationWriteStage.Indeterminate);
        first.Writer.WriteGate.Release(); await h.Backoff();
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await sent.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, (await queued.Ticket.Completion).Progress["P"].Stage);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered(); Assert.AreEqual(0, next.Writer.Writes);
        var retargeted = new CommunicationWriteRequest(h.Session(), request.OperationId, request.Actor, null, request.Changes);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(retargeted).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(request).Admission);
    }

    /// <summary>
    /// 在 CommunicationDevicePolicy 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Late Optional License Failure Blocks Retry But Does Not Stop Safely Released Required Sibling by comparing <c>h.Probe.Created.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LateOptionalLicenseFailureBlocksRetryButDoesNotStopSafelyReleasedRequiredSibling()
    {
        var first = new Attempt(holdReadCallback: true) { ReadFailure = CommunicationFailureKind.TransientTransport };
        var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[first, new()], [required]], polling: true, extra: OptionalFirst); await h.Start();
        await first.ReadGate.Reached.WaitAsync(Deadline); first.ReadGate.Release(); await first.CallbackGate.Reached.WaitAsync(Deadline);
        first.Report(CommunicationFailureKind.LicenseDenied); first.CallbackGate.Release();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.AreEqual(0, h.Device().RetriesUsed); Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.LicenseDenied));
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.TransientTransport));
        Assert.IsFalse(h.Device().HasLease); Assert.AreEqual(2, h.Probe.Created.Count);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Probe.UnsafeReplacement</c> 为假。
    /// <para>Checks that Optional Open Failure Can Retry After Required Ready Without Closing Healthy Writes. The final condition <c>h.Probe.UnsafeReplacement</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalOpenFailureCanRetryAfterRequiredReadyWithoutClosingHealthyWrites()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()], [new()]], writes: true, extra: OptionalFirst);
        await h.Start(); await h.Backoff(); var old = h.Session(); AssertDegraded(h); await AssertHealthyWrite(h);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered();
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        Assert.AreEqual(2L, h.Session().Generation); Assert.AreNotEqual(old.ConnectionId, h.Session().ConnectionId);
        Assert.AreEqual(1, h.Attempts[1][0].Lifetime.OpenCalls); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    /// <summary>
    /// 检查 CommunicationDevicePolicy 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Optional Abort Failure Still Fails Whole Host After Original Open Actually Returns. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OptionalAbortFailureStillFailsWholeHostAfterOriginalOpenActuallyReturns()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true, Faults = ControlledSessionFaults.Abort });
        // AbortFailed may be observed before or after preliminary classification. Keep the
        // sibling's real Stop held so that both legal schedules retain its lease here.
        var required = new Attempt(lifetime: new() { HoldStop = true });
        await using var h = new Harness([[optional], [required]], reconnect: false, extra: o =>
        { OptionalFirst(o); o.SessionOptions = new(TimeSpan.FromSeconds(1), TimeSpan.Zero); }); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromSeconds(1)); await optional.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted); Assert.AreEqual(2, h.Leases.Count);
        Assert.IsTrue(h.Device().HasScope); Assert.IsTrue(h.Device().HasLease);
        optional.Lifetime.OpenGate.Release(); await required.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        required.Lifetime.StopGate.Release(); await h.Failed();
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Failure == CommunicationSessionFailure.AbortFailed));
        Assert.AreEqual(1, h.Attempts[1][0].Lifetime.StopCalls); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }
}
