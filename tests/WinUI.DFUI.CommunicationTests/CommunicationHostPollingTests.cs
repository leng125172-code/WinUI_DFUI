// ============================================================================
// 文件名称 / File Name   : CommunicationHostPollingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2027-01-01 Codex 验证轮询错峰、延后连接与停止 / Test polling slots, late connections and stop
// 功能说明 / Description : 验证 CommunicationHostPolling 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationHostPolling.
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationHostPolling 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationHostPolling.</para>
/// </summary>
[TestClass]
public sealed class CommunicationHostPollingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static CommunicationReadPlan Plan(string point = "P") => new([new CommunicationReadPoint(point, "fixture-private-address", CommunicationValueKind.Int64, 8)]);
    private static CommunicationPollingDefinition Polling(int index = 0, CommunicationReadPlan? plan = null) => new("D" + index, plan ?? Plan(), new(Interval, ReadTimeout));
    private static async Task Until(Func<bool> condition)
    { using var limit = new CancellationTokenSource(Deadline); while (!condition()) await Task.Delay(1, limit.Token); }

    /// <summary>
    /// 验证 CommunicationHostPollingTests 的场景 DisabledDefaultsRemainColdEvenWhenPollingPlanExists，核对触发条件和可观察结果。
    /// <para>Checks that disabled Defaults Remain Cold Even When Polling Plan Exists.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisabledDefaultsRemainColdEvenWhenPollingPlanExists()
    {
        await using var h = new Harness([new()], polling: false, connections: false);
        Assert.AreEqual(0, h.Probe.Constructions); await h.Start();
        Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.PollingDisabled, h.Runtime.TrySubscribe(h.Session()).Admission);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Connections Do Not Implicitly Activate Configured Polling by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConnectionsDoNotImplicitlyActivateConfiguredPolling()
    {
        await using var h = new Harness([new()], polling: false); await h.Start();
        Assert.AreEqual(1, h.Drivers[0].Lifetime.OpenCalls); Assert.AreEqual(0, h.Drivers[0].Reads);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Polling); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Polling Without Connections Fails Before Factory Construction by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PollingWithoutConnectionsFailsBeforeFactoryConstruction()
    {
        await using var h = new Harness([new()], connections: false);
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        StringAssert.Contains(error.Message, "EnablePolling requires EnableConnections"); Assert.AreEqual(0, h.Probe.Constructions);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Enabled Polling Requires Explicit Plan And Unknown Or Duplicate Plans Fail Cold by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task EnabledPollingRequiresExplicitPlanAndUnknownOrDuplicatePlansFailCold()
    {
        foreach (var mode in new[] { "empty", "unknown", "duplicate" })
        {
            await using var h = new Harness([new()], addPlans: false, extra: o =>
            {
                if (mode == "unknown") o.AddPolling(new("missing", Plan()));
                if (mode == "duplicate") { o.AddPolling(Polling()); o.AddPolling(Polling()); }
            });
            var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.IsFalse(error.Message.Contains("fixture-private-address")); Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Polling Configuration Respects Fixed Device Capacity And Identity Validation by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PollingConfigurationRespectsFixedDeviceCapacityAndIdentityValidation()
    {
        var options = new CommunicationOptions(); for (var i = 0; i < 4096; i++) options.AddPolling(Polling(i));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddPolling(Polling(4096)));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition(" D", Plan()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition("D\n0", Plan()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition("\ud800", Plan()));
        await using var h = new Harness([new(), new()], extra: o => o.MaximumDevices = 1);
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Whole Polling Catalogue Must Fit Shared Stream Point And Identity Budgets Before Opening by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WholePollingCatalogueMustFitSharedStreamPointAndIdentityBudgetsBeforeOpening()
    {
        foreach (var limits in new[] { new CommunicationSampleHubOptions(maximumStreams: 1), new(maximumPoints: 1), new(maximumPointIdentityBytes: 5) })
        {
            await using var h = new Harness([new(), new()], extra: o => o.SampleHub = limits);
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Impossible Sample Batch Identity Budget Fails Before Connection by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ImpossibleSampleBatchIdentityBudgetFailsBeforeConnection()
    {
        await using var h = new Harness([new()], addPlans: false, extra: o => o.AddPolling(Polling(plan: new([new CommunicationReadPoint("P", "A", CommunicationValueKind.Int64)], new(maximumPayloadBytes: 1)))));
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Drivers[0].Lifetime.OpenCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Distinct Modules Accumulate Polling Plans And Freeze The First Snapshot by comparing <c>h.Drivers[0].Lifetime.OpenCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DistinctModulesAccumulatePollingPlansAndFreezeTheFirstSnapshot()
    {
        CommunicationOptions? original = null; var point = "P";
        await using var h = new Harness([new(), new()], addPlans: false, extra: o => { original = o; o.AddPolling(Polling(plan: Plan(point))); },
            laterModule: o => o.AddPolling(Polling(1)));
        await h.Start(); var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual(2, configuration.Polling.Count); Assert.AreEqual(2, h.Hub.GetSnapshot().Streams);
        Assert.ThrowsExactly<InvalidOperationException>(() => original!.EnablePolling = false);
        Assert.ThrowsExactly<InvalidOperationException>(() => original!.AddPolling(Polling(2)));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationPollingDefinition>)configuration.Polling).Clear());
        point = "changed";
        Assert.IsTrue(h.Host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName));
        var replacement = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.IsTrue(replacement.Polling[0].Plan.Points.ContainsKey("changed"));
        Assert.IsTrue(configuration.Polling["D0"].Plan.Points.ContainsKey("P"));
        Assert.AreSame(configuration, h.Host.Services.GetRequiredService<CommunicationConfiguration>());
        var sub = h.Subscribe(); h.Drivers[0].ReadGate.Release();
        Assert.AreEqual("P", (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().PointId);
        Assert.AreEqual(2, h.Probe.Constructions); Assert.AreEqual(1, h.Drivers[0].Lifetime.OpenCalls);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>(await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session</c>，期望结果为 <c>current</c>。
    /// <para>Checks that Supervisor Subscription Requires All Required Owners Ready And Exact Current Session by comparing <c>(await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session</c> with <c>current</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SupervisorSubscriptionRequiresAllRequiredOwnersReadyAndExactCurrentSession()
    {
        await using var h = new Harness([new(), new(holdOpen: true)]);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        await h.Host.StartAsync(); await h.Drivers[1].Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline); Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        h.Drivers[1].Lifetime.OpenGate.Release(); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession, h.Runtime.TrySubscribe(new("missing", 1, Guid.NewGuid())).Admission);
        var current = h.Session(); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession,
            h.Runtime.TrySubscribe(new(current.DeviceId, current.Generation + 1, Guid.NewGuid())).Admission);
        var sub = h.Subscribe(); h.Drivers[0].ReadGate.Release();
        Assert.AreEqual(current, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Device Without Plan Remains Unpolled And Cannot Subscribe by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DeviceWithoutPlanRemainsUnpolledAndCannotSubscribe()
    {
        await using var h = new Harness([new(), new()], addPlans: false, extra: o => o.AddPolling(Polling())); await h.Start();
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotSupported, h.Runtime.TrySubscribe(h.Session(1)).Admission);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[1].Polling); Assert.AreEqual(0, h.Drivers[1].Reads);
        Assert.AreEqual(1, h.Hub.GetSnapshot().Streams);
    }

    /// <summary>
    /// 检查 CommunicationHostPolling 场景结束时 <c>driver.UnsafeDispose</c> 为假。
    /// <para>Checks that Host Stop Keeps Scope Lease And Permit Until Read And Cancellation Callback Actually End. The final condition <c>driver.UnsafeDispose</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostStopKeepsScopeLeaseAndPermitUntilReadAndCancellationCallbackActuallyEnd()
    {
        var driver = new Fixture(holdCallback: true); await using var h = new Harness([driver]); await h.Start(); var sub = h.Subscribe();
        await driver.ReadGate.Reached.WaitAsync(Deadline); var stop = h.Host.StopAsync(); await driver.CallbackGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals); Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, h.Runtime.TrySubscribe(h.Session()).Admission);
        driver.ReadGate.Release(); await driver.ReadReturned.Task.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, driver.Lifetime.StopCalls); Assert.AreEqual(0, h.Probe.FactoryDisposals);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Hub.GetSnapshot().Streams);
        driver.CallbackGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(0, h.Hub.GetSnapshot().Streams); Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions);
        Assert.IsTrue((await sub.ReadAsync().WaitAsync(Deadline)).Completed); Assert.IsTrue(h.Probe.FactoryDisposedSafely);
        Assert.IsFalse(driver.UnsafeStop); Assert.IsFalse(driver.UnsafeDispose);
    }

    /// <summary>
    /// 检查 CommunicationHostPolling 场景结束时 <c>h.Probe.FactoryDisposedSafely</c> 为真。
    /// <para>Checks that Root Async Dispose Drains Owners Before Hub And Budget Regardless Of First Hub Resolution. The final condition <c>h.Probe.FactoryDisposedSafely</c> must be true.</para>
    /// </summary>
    /// <param name="hubFirst">传给 RootAsyncDisposeDrainsOwnersBeforeHubAndBudgetRegardlessOfFirstHubResolution 的 bool 输入。 / bool input to RootAsyncDisposeDrainsOwnersBeforeHubAndBudgetRegardlessOfFirstHubResolution.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RootAsyncDisposeDrainsOwnersBeforeHubAndBudgetRegardlessOfFirstHubResolution(bool hubFirst)
    {
        var driver = new Fixture(holdCallback: true); await using var h = new Harness([driver]);
        if (hubFirst) _ = h.Hub; await h.Start(); var runtime = h.Runtime; var hub = h.Hub; var budget = h.Budget;
        await driver.ReadGate.Reached.WaitAsync(Deadline); h.Disposal = ((IAsyncDisposable)h.Host).DisposeAsync().AsTask();
        await driver.CallbackGate.Reached.WaitAsync(Deadline); driver.ReadGate.Release(); await driver.ReadReturned.Task.WaitAsync(Deadline);
        Assert.IsFalse(h.Disposal.IsCompleted); Assert.IsFalse(hub.GetSnapshot().Closed); Assert.IsFalse(budget.GetSnapshot().Stopping);
        Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals);
        driver.CallbackGate.Release(); await h.Disposal.WaitAsync(Deadline);
        Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.IsTrue(hub.GetSnapshot().Closed); Assert.IsTrue(budget.GetSnapshot().Stopping);
        Assert.AreEqual(0, hub.GetSnapshot().Streams); Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.IsTrue(h.Probe.FactoryDisposedSafely);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Leases.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancelling Supervisor Stop Wait Does Not Lose Acquisition Ownership by comparing <c>h.Leases.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellingSupervisorStopWaitDoesNotLoseAcquisitionOwnership()
    {
        await using var h = new Harness([new()]); await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        using var cancellation = new CancellationTokenSource(); var stop = h.Runtime.StopAsync(cancellation.Token); cancellation.Cancel();
        try { await stop; Assert.Fail("Expected cancelled wait."); } catch (OperationCanceledException) { }
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted); Assert.AreEqual(0, h.Probe.ScopeDisposals); Assert.AreEqual(1, h.Leases.Count);
        h.Drivers[0].ReadGate.Release(); await h.Runtime.Completion.WaitAsync(Deadline); Assert.AreEqual(0, h.Leases.Count);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Budget.GetSnapshot().Waiting</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Legacy Factory Registration Charges Reads To Synchronous Sub Budget by comparing <c>h.Budget.GetSnapshot().Waiting</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LegacyFactoryRegistrationChargesReadsToSynchronousSubBudget()
    {
        await using var h = new Harness([new(), new(), new()], budget: new(3, 1)); await h.Start();
        await Until(() => h.Budget.GetSnapshot().Waiting == 2);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads));
        var stop = h.Runtime.StopAsync(); h.Release(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads)); Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Drivers.Sum(d =&gt; d.Reads)</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Explicit Read Kinds Share Total Budget And Allow Async Alongside Blocked Sync by comparing <c>h.Drivers.Sum(d =&gt; d.Reads)</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitReadKindsShareTotalBudgetAndAllowAsyncAlongsideBlockedSync()
    {
        await using var h = new Harness([new(), new(), new()], budget: new(2, 1), readKinds:
            [CommunicationIoKind.SynchronousFallback, CommunicationIoKind.Asynchronous, CommunicationIoKind.SynchronousFallback]);
        await h.Start(); await Until(() => h.Budget.GetSnapshot().Active == 2 && h.Budget.GetSnapshot().Waiting == 1);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); Assert.AreEqual(1, h.Drivers[1].Reads); Assert.AreEqual(2, h.Drivers.Sum(d => d.Reads));
        var stop = h.Runtime.StopAsync(); h.Release(); await stop.WaitAsync(Deadline); Assert.AreEqual(2, h.Drivers.Sum(d => d.Reads));
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>services.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Read Kind Metadata Is Independent Of Command Kind And Exact Registrations Deduplicate by comparing <c>services.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadKindMetadataIsIndependentOfCommandKindAndExactRegistrationsDeduplicate()
    {
        await using var h = new Harness([new()], services: services =>
        {
            services.AddDfuiCommunicationSessionFactory<Factory>("fixture:0", "Client", "Memory");
            services.AddDfuiCommunicationSessionFactory(typeof(Factory), "fixture:0", "Client", "Memory", CommunicationIoKind.SynchronousFallback, CommunicationIoKind.SynchronousFallback);
        });
        await h.Start(); Assert.AreEqual(1, h.Probe.Constructions); Assert.AreEqual(1, h.Runtime.GetSnapshot().Devices.Count);
        var services = new ServiceCollection();
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => services.AddDfuiCommunicationSessionFactory<Factory>("fixture", "Client", "Memory", CommunicationIoKind.Asynchronous, (CommunicationIoKind)99));
        Assert.AreEqual(0, services.Count);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.Constructions</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Conflicting Read Kind Fails Before Constructing Factory by comparing <c>h.Probe.Constructions</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConflictingReadKindFailsBeforeConstructingFactory()
    {
        await using var h = new Harness([new()], services: services => services.AddDfuiCommunicationSessionFactory<Factory>("fixture:0", "Client", "Memory", CommunicationIoKind.SynchronousFallback, CommunicationIoKind.Asynchronous));
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    /// <summary>
    /// 验证 CommunicationHostPollingTests 的场景 SupervisorReadWritePathSharesOneSerialGateAndHostCapacity，核对触发条件和可观察结果。
    /// <para>Checks that supervisor Read Write Path Shares One Serial Gate And Host Capacity.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SupervisorReadWritePathSharesOneSerialGateAndHostCapacity()
    {
        await using var h = new Harness([new()], writes: true); await h.Start(); var driver = h.Drivers[0];
        await driver.ReadGate.Reached.WaitAsync(Deadline); var command = h.Runtime.TryEnqueue(h.Write());
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, command.Admission); Assert.AreEqual(0, driver.Writer.Writes);
        Assert.AreEqual(1, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
        driver.ReadGate.Release(); await driver.Writer.WriteGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(0, driver.ActiveReads); driver.Writer.WriteGate.Release(); await command.Ticket.Completion.WaitAsync(Deadline);
        Assert.IsFalse(driver.ReadWriteOverlap); Assert.AreEqual(0, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Probe.ScopeDisposals</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Read Failure Rolls Back Siblings Before Failing Readers Callback Drains by comparing <c>h.Probe.ScopeDisposals</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadFailureRollsBackSiblingsBeforeFailingReadersCallbackDrains()
    {
        var failed = new Fixture(holdCallback: true) { FailRead = true }; var sibling = new Fixture();
        await using var h = new Harness([failed, sibling]); await h.Start();
        await failed.ReadGate.Reached.WaitAsync(Deadline); failed.ReadGate.Release(); await failed.CallbackGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Stopping);
        Assert.IsFalse(h.Runtime.Completion.IsCompleted); Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].HasScope);
        sibling.ReadGate.Release(); await sibling.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Probe.ScopeDisposals == 1); Assert.AreEqual(0, failed.Lifetime.DisposeCalls);
        failed.CallbackGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(2, h.Probe.ScopeDisposals);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Read Timeout Stops The Batch But Does Not Free Blocked Devices Scope On Abort by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadTimeoutStopsTheBatchButDoesNotFreeBlockedDevicesScopeOnAbort()
    {
        await using var h = new Harness([new()]); await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Stopping);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromSeconds(1));
        await h.Drivers[0].Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Leases.Count); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.IsFalse(h.Runtime.Completion.IsCompleted); h.Drivers[0].ReadGate.Release();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop During Handshake Cannot Publish Stream Or Read After Open Returns by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopDuringHandshakeCannotPublishStreamOrReadAfterOpenReturns()
    {
        await using var h = new Harness([new(holdOpen: true)]); await h.Host.StartAsync();
        await h.Drivers[0].Lifetime.OpenGate.Reached.WaitAsync(Deadline); var stop = h.Runtime.StopAsync();
        h.Drivers[0].Lifetime.OpenGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Polling); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    /// <summary>
    /// 检查 CommunicationHostPolling 场景结束时 <c>h.Runtime.Completion.IsCompleted</c> 为假。
    /// <para>Checks that Page Subscription Disposal Leaves Host Acquisition Running Without Replay. The final condition <c>h.Runtime.Completion.IsCompleted</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PageSubscriptionDisposalLeavesHostAcquisitionRunningWithoutReplay()
    {
        await using var h = new Harness([new()]); await h.Start(); var sub = h.Subscribe(); await sub.DisposeAsync(); h.Drivers[0].ReadGate.Release();
        await Until(() => h.Hub.GetSnapshot().UnobservedSamples == 1);
        Assert.AreEqual(1L, h.Hub.GetSnapshot().UnobservedSamples); Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions);
        var next = h.Subscribe(); var pending = next.ReadAsync(); Assert.IsFalse(pending.IsCompleted); h.Clock.Advance(Interval);
        Assert.AreEqual(1L, (await pending.WaitAsync(Deadline)).Samples.Single().Sequence); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Drivers[0].Reads</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Polling Wait Uses Remaining Interval After Read by comparing <c>h.Drivers[0].Reads</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PollingWaitUsesRemainingIntervalAfterRead()
    {
        await using var h = new Harness([new()]);
        await h.Start();
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers[0].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(40));
        h.Drivers[0].ReadGate.Release();
        await Until(() => h.Drivers[0].ActiveReads == 0 &&
            h.Runtime.GetSnapshot().Devices[0].Polling?.PublishedBatches == 1);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(60)).WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers[0].Reads);
        Assert.AreEqual(0, h.Drivers[0].ActiveReads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(59));
        Assert.AreEqual(1, h.Drivers[0].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(1));
        await Until(() => h.Drivers[0].Reads == 2);
    }

    /// <summary>
    /// 延后握手的设备立即首读，随后沿用宿主分配的时段。停机不会留下定时器。
    /// <para>Read immediately after a delayed handshake, keep the host's slot, and release timers on stop.</para>
    /// </summary>
    /// <returns>等待读数和真实停机完成。 / Wait for readings and actual shutdown.</returns>
    [TestMethod]
    public async Task LateConnectionKeepsItsSlotAndStopCancelsThePendingTick()
    {
        await using var h = new Harness([new(), new(holdOpen: true)]);
        var opening = h.Start();
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        await h.Drivers[1].Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(30));
        h.Drivers[1].Lifetime.OpenGate.Release();
        await opening.WaitAsync(Deadline);
        await h.Drivers[1].ReadGate.Reached.WaitAsync(Deadline);
        h.Release();
        await Until(() => h.Runtime.GetSnapshot().Devices.All(d => d.Polling?.PublishedBatches == 1));
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(120)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(119));
        await Until(() => h.Drivers[0].Reads == 2);
        Assert.AreEqual(1, h.Drivers[1].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(1));
        await Until(() => h.Drivers[1].Reads == 2);
        await h.Host.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Clock.PendingTimers);
        h.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual(2, h.Drivers[1].Reads);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 150 ms 周期不能被 100 ms 整除。设备晚接入一个完整周期后仍需保持不同触发时刻。
    /// <para>A 150 ms period is not divisible by 100 ms. Joining one period later must preserve distinct slots.</para>
    /// </summary>
    /// <returns>等待两条轮询链路均完成第三次读取。 / Wait until both polling loops finish their third read.</returns>
    [TestMethod]
    public async Task JoiningOnePeriodLaterCannotCollapseNonIntegralPollingSlots()
    {
        var period = TimeSpan.FromMilliseconds(150);
        await using var h = new Harness([new(), new(holdOpen: true)], addPlans: false, extra: options =>
        {
            options.AddPolling(new("D0", Plan(), new(period, ReadTimeout)));
            options.AddPolling(new("D1", Plan(), new(period, ReadTimeout)));
        });
        var opening = h.Start();
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        await h.Drivers[1].Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        h.Drivers[0].ReadGate.Release();
        await Until(() => h.Runtime.GetSnapshot().Devices[0].Polling?.PublishedBatches == 1);
        h.Clock.Advance(period);
        await Until(() => h.Drivers[0].Reads == 2);
        h.Release();
        await opening.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().Devices[1].Polling?.PublishedBatches == 1);
        // [AI-Note] 每周期两个 75 ms 窗口。D1 在窗口中点触发，下一轮仍相差 37.5 ms。
        // [AI-Note] Each period has two 75 ms windows. D1 keeps the midpoint offset of 37.5 ms on the next round.
        Assert.IsTrue(h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(187.5)).IsCompletedSuccessfully);
        for (var round = 0; round < 2; round++)
        {
            h.Clock.Advance(TimeSpan.FromMilliseconds(round == 0 ? 150 : 112.5));
            await Until(() => h.Drivers[0].Reads == 3 + round);
            Assert.AreEqual(1 + round, h.Drivers[1].Reads);
            h.Clock.Advance(TimeSpan.FromMilliseconds(37.5));
            await Until(() => h.Drivers[1].Reads == 2 + round);
        }
    }

    /// <summary>
    /// 慢读跨过多次设备节拍时，只保留一次待处理读取。不同周期的设备独立计时。
    /// <para>Coalesce missed ticks during a slow read. Devices with a different period keep their own cadence.</para>
    /// </summary>
    /// <returns>等待错峰组和独立设备分别完成读取。 / Wait for both the group and the independent reader.</returns>
    [TestMethod]
    public async Task SlowReadCoalescesTicksWithoutMovingOtherPeriodGroups()
    {
        await using var h = new Harness([new(), new(), new()], addPlans: false, budget: new(3, 3), extra: options =>
        {
            options.AddPolling(Polling(1));
            options.AddPolling(new("D2", Plan(), new(TimeSpan.FromMilliseconds(200), ReadTimeout)));
            options.AddPolling(Polling(0));
        });
        await h.Start();
        await Task.WhenAll(h.Drivers.Select(d => d.ReadGate.Reached)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(340));
        Assert.IsTrue(h.Drivers.All(d => d.Reads == 1));
        h.Release();
        await Until(() => h.Runtime.GetSnapshot().Devices.All(d => d.Polling?.PublishedBatches == 2));
        h.Clock.Advance(TimeSpan.FromMilliseconds(10));
        await Until(() => h.Drivers[1].Reads == 3);
        Assert.AreEqual(2, h.Drivers[0].Reads);
        Assert.AreEqual(2, h.Drivers[2].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(50));
        await Until(() => h.Drivers[0].Reads == 3 && h.Drivers[2].Reads == 3);
        Assert.AreEqual(3, h.Drivers[1].Reads);
    }

    /// <summary>
    /// 检查 CommunicationHostPolling 场景结束时 <c>b.Runtime.Completion.IsCompleted</c> 为假。
    /// <para>Checks that Independent Hosts Have Separate Hub Budgets And Exact Session Fences. The final condition <c>b.Runtime.Completion.IsCompleted</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IndependentHostsHaveSeparateHubBudgetsAndExactSessionFences()
    {
        await using var a = new Harness([new()]); await using var b = new Harness([new()]); await a.Start(); await b.Start();
        Assert.AreNotSame(a.Hub, b.Hub); Assert.AreNotSame(a.Budget, b.Budget); Assert.AreNotEqual(a.Session(), b.Session());
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession, b.Runtime.TrySubscribe(a.Session()).Admission);
        var sub = a.Subscribe(); a.Drivers[0].ReadGate.Release(); await sub.ReadAsync().WaitAsync(Deadline);
        await a.Host.StopAsync().WaitAsync(Deadline); Assert.AreEqual(0, a.Hub.GetSnapshot().Streams); Assert.AreEqual(1, b.Hub.GetSnapshot().Streams);
        Assert.IsFalse(b.Runtime.Completion.IsCompleted);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Leases.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Configured Unreadable Session Fails Host Startup And Actually Releases Its Scope by comparing <c>h.Leases.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConfiguredUnreadableSessionFailsHostStartupAndActuallyReleasesItsScope()
    {
        await using var h = new Harness([new() { SupportsRead = false }]); await h.Host.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].Owner!.Failures.Contains(CommunicationSessionFailure.ReadNotSupported));
        Assert.AreEqual(0, h.Drivers[0].Reads); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(1, h.Probe.ScopeDisposals); Assert.AreEqual(0, h.Leases.Count);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().Streams</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Runtime Hub Collision Rolls Back Owner Without Removing An Unrelated Stream by comparing <c>h.Hub.GetSnapshot().Streams</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeHubCollisionRollsBackOwnerWithoutRemovingAnUnrelatedStream()
    {
        await using var h = new Harness([new()]); var manual = h.Hub.TryCreateStream(new("D0", 1, Guid.NewGuid()), ["P"]).Stream!;
        await h.Host.StartAsync(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.AreEqual(1, h.Hub.GetSnapshot().Streams); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.IsFalse(manual.GetSnapshot().Completed); await manual.DisposeAsync(); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Hub.GetSnapshot().ReservedBufferBytes</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Concurrent Subscriptions And Stop Leave No Readers Or Reserved Buffers Behind by comparing <c>h.Hub.GetSnapshot().ReservedBufferBytes</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConcurrentSubscriptionsAndStopLeaveNoReadersOrReservedBuffersBehind()
    {
        await using var h = new Harness([new()], extra: o => o.SampleHub = new(maximumSubscriptionsPerStream: 64));
        await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        var runtime = h.Runtime; var session = h.Session();
        var registrations = Enumerable.Range(0, 64).Select(_ => Task.Run(() => runtime.TrySubscribe(session, new(2, 64)))).ToArray();
        var stop = runtime.StopAsync(); var results = await Task.WhenAll(registrations).WaitAsync(Deadline);
        Assert.IsTrue(results.All(r => r.Admission is CommunicationSampleSubscriptionAdmission.Created or CommunicationSampleSubscriptionAdmission.Closed));
        var readers = results.Where(r => r.Subscription is not null).Select(r => r.Subscription!.ReadAsync()).ToArray();
        h.Drivers[0].ReadGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue((await Task.WhenAll(readers).WaitAsync(Deadline)).All(r => r.Completed));
        Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, h.Hub.GetSnapshot().ReservedBufferBytes);
    }

    /// <summary>
    /// 在 CommunicationHostPolling 场景下核对 <c>h.Drivers.Sum(d =&gt; d.Reads)</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Declaring Async Commands Through Legacy Overload Does Not Misclassify Reads by comparing <c>h.Drivers.Sum(d =&gt; d.Reads)</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DeclaringAsyncCommandsThroughLegacyOverloadDoesNotMisclassifyReads()
    {
        await using var h = new Harness([new(), new()], budget: new(2, 1), legacyCommandAsync: true); await h.Start();
        await Until(() => h.Budget.GetSnapshot().Waiting == 1);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads));
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（drivers, polling, connections, writes）。
        /// <para>Initializes Harness with the supplied drivers, polling, connections, writes context.</para>
        /// </summary>
        /// <param name="drivers">用于初始化 Drivers 的 Fixture[] 值。 / Fixture[] value used to initialize Drivers.</param>
        /// <param name="polling">用于初始化 EnablePolling 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnablePolling. Defaults to <c>true</c>.</param>
        /// <param name="connections">用于初始化 EnableConnections 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnableConnections. Defaults to <c>true</c>.</param>
        /// <param name="writes">用于初始化 EnableWrites 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize EnableWrites. Defaults to <c>false</c>.</param>
        /// <param name="addPlans">本次调用的 addPlans 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for add plans in this operation. Defaults to <c>true</c>.</param>
        /// <param name="budget">用于初始化 IoBudget 的 CommunicationIoBudgetOptions? 值。省略时为 <c>null</c>。 / CommunicationIoBudgetOptions? value used to initialize IoBudget. Defaults to <c>null</c>.</param>
        /// <param name="readKinds">本次调用的 readKinds 输入，按 CommunicationIoKind[]? 约定处理。省略时为 <c>null</c>。 / CommunicationIoKind[]? input for read kinds in this operation. Defaults to <c>null</c>.</param>
        /// <param name="extra">本次调用使用的 extra 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for extra. Defaults to <c>null</c>.</param>
        /// <param name="laterModule">本次调用使用的 laterModule 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for later module. Defaults to <c>null</c>.</param>
        /// <param name="services">当前宿主的依赖注入上下文。省略时为 <c>null</c>。 / Dependency injection context of the current host. Defaults to <c>null</c>.</param>
        /// <param name="legacyCommandAsync">本次调用的 legacyCommandAsync 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for legacy command async in this operation. Defaults to <c>false</c>.</param>
        public Harness(Fixture[] drivers, bool polling = true, bool connections = true, bool writes = false,
            bool addPlans = true, CommunicationIoBudgetOptions? budget = null, CommunicationIoKind[]? readKinds = null,
            Action<CommunicationOptions>? extra = null, Action<CommunicationOptions>? laterModule = null, Action<IServiceCollection>? services = null,
            bool legacyCommandAsync = false)
        {
            Drivers = drivers; Probe = new(drivers);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe); builder.Services.AddSingleton<TimeProvider>(Clock); builder.Services.AddScoped<Sentinel>();
            for (var i = 0; i < drivers.Length; i++)
                if (readKinds is null && legacyCommandAsync) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory", CommunicationIoKind.Asynchronous);
                else if (readKinds is null) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory");
                else builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory", CommunicationIoKind.SynchronousFallback, readKinds[i]);
            builder.Services.AddDfuiCommunication(o =>
            {
                o.EnableConnections = connections; o.EnableWrites = writes; o.EnablePolling = polling;
                o.SessionOptions = new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(1)); o.IoBudget = budget ?? new();
                for (var i = 0; i < drivers.Length; i++)
                {
                    o.AddDevice(new("D" + i, "模拟" + i, "fixture:" + i, null, CommunicationResourceIdentity.Named("memory", "D" + i)));
                    if (addPlans) o.AddPolling(Polling(i));
                }
                extra?.Invoke(o);
            });
            if (laterModule is not null) builder.Services.AddDfuiCommunication(laterModule); services?.Invoke(builder.Services);
            Host = builder.Build();
        }
        /// <summary>
        /// 记录 Harness 场景中的 Host，用于核对预期和实际行为。
        /// <para>Captures host for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public IHost Host { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Probe，用于核对预期和实际行为。
        /// <para>Captures probe for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Probe Probe { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Drivers，用于核对预期和实际行为。
        /// <para>Captures drivers for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Fixture[] Drivers { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Clock，用于核对预期和实际行为。
        /// <para>Captures clock for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ManualCommunicationTimeProvider Clock { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Disposal，用于核对预期和实际行为。
        /// <para>Captures disposal for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Task? Disposal { get; set; }
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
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
        /// 在 Harness 中核对 Session 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the session scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>0</c>。 / Position within the current collection bounds. Defaults to <c>0</c>.</param>
        /// <returns>供调用方继续处理的 CommunicationSessionId 结果。 / CommunicationSessionId result for the caller of session.</returns>
        public CommunicationSessionId Session(int index = 0) => Runtime.GetSnapshot().Devices[index].Session;
        /// <summary>
        /// 在 Harness 中核对 Start 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start() { await Host.StartAsync(); _started = true; await Runtime.Ready.WaitAsync(Deadline); }
        /// <summary>
        /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
        /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
        /// </summary>
        /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>0</c>。 / Position within the current collection bounds. Defaults to <c>0</c>.</param>
        /// <returns>供调用方继续处理的 CommunicationSampleSubscription 结果。 / CommunicationSampleSubscription result for the caller of subscribe.</returns>
        public CommunicationSampleSubscription Subscribe(int index = 0)
        { var result = Runtime.TrySubscribe(Session(index)); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        /// <summary>
        /// 在 Harness 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 CommunicationWriteRequest 结果。 / CommunicationWriteRequest result for the caller of write.</returns>
        public CommunicationWriteRequest Write() => new(Session(), Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        /// <summary>
        /// 在 Harness 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        public void Release()
        { foreach (var driver in Drivers) { driver.ReadGate.Release(); driver.CallbackGate.Release(); driver.Writer.WriteGate.Release(); driver.Lifetime.OpenGate.Release(); } }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            Release(); if (Disposal is not null) { await Disposal.WaitAsync(Deadline); return; }
            // Also covers tests that start via Host directly; don't re-run startup validation.
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        }
    }

    /// <summary>
    /// 在 CommunicationHostPollingTests 中隔离 Probe 的点位轮询。
    /// <para>Isolates point polling for Probe within CommunicationHostPollingTests.</para>
    /// </summary>
    /// <param name="drivers">本次调用的 drivers 输入，按 Fixture[] 约定处理。 / Fixture[] input for drivers in this operation.</param>
    public sealed class Probe(Fixture[] drivers)
    {
        /// <summary>
        /// 记录 Probe 场景中的 Drivers，用于核对预期和实际行为。
        /// <para>Captures drivers for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public Fixture[] Drivers { get; } = drivers;
        /// <summary>
        /// 记录 Probe 场景中的 Constructions，用于核对预期和实际行为。
        /// <para>Captures constructions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public int Constructions, FactoryDisposals, ScopeDisposals;
        /// <summary>
        /// 供 Probe 在处理 Factory Disposed Safely 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for factory disposed safely in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FactoryDisposedSafely = true;
    }
    /// <summary>
    /// 在 CommunicationHostPollingTests 中隔离 Sentinel 的点位轮询。
    /// <para>Isolates point polling for Sentinel within CommunicationHostPollingTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class Sentinel(Probe probe) : IDisposable
    {
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals); }
    /// <summary>
    /// 在 CommunicationHostPollingTests 中隔离 Factory 的点位轮询。
    /// <para>Isolates point polling for Factory within CommunicationHostPollingTests.</para>
    /// </summary>
    public sealed class Factory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe;
        private Fixture? _driver;
        /// <summary>
        /// 为 Factory 绑定本次使用的依赖与初始条件（probe, sentinel）。
        /// <para>Initializes Factory with the supplied probe, sentinel context.</para>
        /// </summary>
        /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
        /// <param name="sentinel">传给 Factory 的 Sentinel 输入。 / Sentinel input to Factory.</param>
        public Factory(Probe probe, Sentinel sentinel) { _probe = probe; _ = sentinel; Interlocked.Increment(ref probe.Constructions); }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        {
            _driver = _probe.Drivers[int.Parse(definition.DeviceId.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture)];
            return _driver.SupportsRead ? _driver : _driver.Writer;
        }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            if (_driver is { } d && (d.ActiveReads != 0 || d.Callbacks != 0 || d.Lifetime.DisposeCalls != 1)) _probe.FactoryDisposedSafely = false;
            Interlocked.Increment(ref _probe.FactoryDisposals);
        }
    }
    /// <summary>
    /// 在 CommunicationHostPollingTests 中隔离 Fixture 的点位轮询。
    /// <para>Isolates point polling for Fixture within CommunicationHostPollingTests.</para>
    /// </summary>
    public sealed class Fixture : ICommunicationSessionLifetime, ICommunicationReadExecutor, ICommunicationWriteExecutor
    {
        private int _reads, _activeReads, _callbacks;
        private readonly bool _holdCallback;
        /// <summary>
        /// 为 Fixture 绑定本次使用的依赖与初始条件（holdOpen, holdCallback）。
        /// <para>Initializes Fixture with the supplied holdOpen, holdCallback context.</para>
        /// </summary>
        /// <param name="holdOpen">用于初始化 HoldOpen 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize HoldOpen. Defaults to <c>false</c>.</param>
        /// <param name="holdCallback">传给 Fixture 的 bool 输入。省略时为 <c>false</c>。 / bool input to Fixture. Defaults to <c>false</c>.</param>
        public Fixture(bool holdOpen = false, bool holdCallback = false)
        { _holdCallback = holdCallback; Writer = new(new() { HoldWrite = true, Lifetime = new() { HoldOpen = holdOpen } }); }
        /// <summary>
        /// 记录 Fixture 场景中的 Writer，用于核对预期和实际行为。
        /// <para>Captures writer for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public ControlledWriteSession Writer { get; }
        /// <summary>
        /// 由当前实例的 <c>Writer.Lifetime</c> 计算，读取时以 Fixture 的状态为准。
        /// <para>Derived from <c>Writer.Lifetime</c> in the current Fixture context.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime => Writer.Lifetime;
        /// <summary>
        /// 记录 Fixture 场景中的 ReadGate，用于核对预期和实际行为。
        /// <para>Captures read gate for comparing expected and observed behavior in Fixture.</para>
        /// </summary>
        public Gate ReadGate { get; } = new();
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
        /// 供 Fixture 核对 Reads 的当前观测值，并发更新后应重新读取。
        /// <para>Observed reads in Fixture. Read again after concurrent updates.</para>
        /// </summary>
        public int Reads => Volatile.Read(ref _reads);
        /// <summary>
        /// 供 Fixture 核对 Active Reads 的当前观测值，并发更新后应重新读取。
        /// <para>Observed active reads in Fixture. Read again after concurrent updates.</para>
        /// </summary>
        public int ActiveReads => Volatile.Read(ref _activeReads);
        /// <summary>
        /// 供 Fixture 核对 Callbacks 的当前观测值，并发更新后应重新读取。
        /// <para>Observed callbacks in Fixture. Read again after concurrent updates.</para>
        /// </summary>
        public int Callbacks => Volatile.Read(ref _callbacks);
        /// <summary>
        /// 供 Fixture 在处理 Fail Read 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail read in Fixture. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FailRead { get; init; }
        /// <summary>
        /// 供 Fixture 在处理 Supports Read 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for supports read in Fixture. Re-evaluate after a state change.</para>
        /// </summary>
        public bool SupportsRead { get; init; } = true;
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
        /// 供 Fixture 在处理 Read Write Overlap 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for read write overlap in Fixture. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ReadWriteOverlap { get; private set; }
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Writer.Stopped;
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        public Task OpenAsync(CancellationToken token) => Writer.OpenAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 在 Fixture 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in Fixture within the supplied test conditions.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>FailRead</c>。 / Rejected when a guard holds, including <c>FailRead</c>.</exception>
        public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken token)
        {
            var sequence = Interlocked.Increment(ref _reads) - 1; Interlocked.Increment(ref _activeReads);
            ReadWriteOverlap |= Writer.ActiveWrites != 0;
            if (_holdCallback) token.UnsafeRegister(_ =>
            {
                Interlocked.Increment(ref _callbacks);
                try { CallbackGate.WaitAsync().GetAwaiter().GetResult(); }
                finally { Interlocked.Decrement(ref _callbacks); }
            }, null);
            try
            {
                await ReadGate.WaitAsync(); if (FailRead) throw new InvalidOperationException("fixture-sensitive-read");
                return new(session, plan.Points.Keys.Select(p => new CommunicationSample(session, p, sequence,
                    CommunicationQuality.Good, CommunicationValue.FromInt64(42), DateTimeOffset.UnixEpoch)), plan.Limits);
            }
            finally { Interlocked.Decrement(ref _activeReads); ReadReturned.TrySetResult(); }
        }
        /// <inheritdoc />
        /// <remarks>
        /// 在 Fixture 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in Fixture within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        { ReadWriteOverlap |= ActiveReads != 0; return Writer.ExecuteAsync(attempt, token); }
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Writer.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken token) { UnsafeStop |= ActiveReads != 0 || Callbacks != 0; return Writer.StopAsync(token); }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() { UnsafeDispose |= ActiveReads != 0 || Callbacks != 0; return Writer.DisposeAsync(); }
    }
    /// <summary>
    /// 在 CommunicationHostPollingTests 中隔离 Gate 的点位轮询。
    /// <para>Isolates point polling for Gate within CommunicationHostPollingTests.</para>
    /// </summary>
    public sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Gate 的 Reached 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Reached milestone in Gate without relying on fixed delays.</para>
        /// </summary>
        public Task Reached => _reached.Task;
        /// <summary>
        /// 在 Gate 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        public void Release() => _release.TrySetResult();
        /// <summary>
        /// 在 Gate 中核对 Wait 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the wait scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitAsync() { _reached.TrySetResult(); return _release.Task; }
    }
}
