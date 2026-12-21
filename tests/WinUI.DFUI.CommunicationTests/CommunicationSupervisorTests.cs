// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisorTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationSupervisor 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationSupervisor.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对设备会话协调。
//                          Checks device supervision using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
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
/// 验证 CommunicationSupervisor 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationSupervisor.</para>
/// </summary>
[TestClass]
public sealed class CommunicationSupervisorTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);
    private static readonly CommunicationSessionOwnerOptions LongBudgets = new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    private static CommunicationDeviceDefinition Device(string id, string? resource = null) => new(id, "模拟 " + id, "sim:scope", null,
        CommunicationResourceIdentity.Named("memory", resource ?? id));

    private static IHost MakeHost(Probe probe, int devices = 1, int concurrent = 2, bool enabled = true,
        CommunicationSessionOwnerOptions? ownerOptions = null, TimeProvider? clock = null,
        CommunicationResourceLeases? leases = null, Action<CommunicationOptions>? extra = null,
        Action<IServiceCollection>? lateServices = null)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.ClearProviders();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }));
        builder.Services.AddSingleton(probe);
        builder.Services.AddScoped<ScopeSentinel>();
        if (clock is not null) builder.Services.AddSingleton(clock);
        if (leases is not null) builder.Services.AddSingleton(leases);
        builder.Services.AddDfuiCommunicationSessionFactory<ScopedFactory>("sim:scope", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o =>
        {
            o.EnableConnections = enabled; o.MaximumConcurrentStarts = concurrent; o.SessionOptions = ownerOptions ?? LongBudgets;
            for (var i = 0; i < devices; i++) o.AddDevice(Device("D" + i));
            extra?.Invoke(o);
        });
        lateServices?.Invoke(builder.Services);
        return builder.Build();
    }

    private static async Task Cleanup(IHost host, Probe probe)
    {
        foreach (var session in probe.Sessions.Values)
        { session.OpenGate.Release(); session.StopGate.Release(); session.AbortGate.Release(); session.DisposeGate.Release(); session.CancellationGate.Release(); session.ConfirmStopped(); }
        try { await host.StopAsync().WaitAsync(Budget); } catch (CommunicationSupervisorException) { }
        try
        {
            if (host is IAsyncDisposable disposable) await disposable.DisposeAsync().AsTask().WaitAsync(Budget);
            else host.Dispose();
        }
        catch (CommunicationSupervisorException) { /* Quarantined in-memory failure fixture has no OS resources. */ }
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Disabled Host Does Not Create Factories Scopes Sessions Or Background Startup Workers. The final condition <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisabledHostDoesNotCreateFactoriesScopesSessionsOrBackgroundStartupWorkers()
    {
        var probe = new Probe(); var host = MakeHost(probe, enabled: false);
        try
        {
            Assert.AreEqual(0, probe.FactoryConstructions);
            await host.StartAsync();
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreEqual(CommunicationSupervisorState.Disabled, runtime.GetSnapshot().State);
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
            Assert.AreEqual(0, runtime.GetSnapshot().PeakConcurrentStarts);
            await host.StopAsync(); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>probe.DisposedFactorySawOnlyReleasedSessions</c> 为真。
    /// <para>Checks that Host Start Returns While Handshake Is Blocked And Scope Remains Until Actual Shutdown. The final condition <c>probe.DisposedFactorySawOnlyReleasedSessions</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostStartReturnsWhileHandshakeIsBlockedAndScopeRemainsUntilActualShutdown()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var probe = new Probe { Create = _ => session };
        var host = MakeHost(probe);
        try
        {
            await host.StartAsync().WaitAsync(Budget); await session.OpenGate.Reached.WaitAsync(Budget);
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            Assert.IsFalse(runtime.Ready.IsCompleted); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(0, probe.ScopeDisposals);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            session.OpenGate.Release(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(CommunicationSupervisorState.Running, runtime.GetSnapshot().State);
            await host.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.AreEqual(0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(probe.DisposedFactorySawOnlyReleasedSessions);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.ScopeDisposals</c>，期望结果为 <c>probe.FactoryConstructions</c>。
    /// <para>Checks that Fixed Startup Workers Bound Actual Opening And Each Device Gets An Independent Scope by comparing <c>probe.ScopeDisposals</c> with <c>probe.FactoryConstructions</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FixedStartupWorkersBoundActualOpeningAndEachDeviceGetsAnIndependentScope()
    {
        var probe = new Probe { Create = _ => new(new() { HoldOpen = true }) }; var host = MakeHost(probe, devices: 4, concurrent: 2);
        try
        {
            await host.StartAsync(); await probe.WaitForCreations(2).WaitAsync(Budget);
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(probe.Sessions.Values.Select(s => s.OpenGate.Reached)).WaitAsync(Budget);
            Assert.AreEqual(2, probe.Sessions.Count);
            Assert.AreEqual(2, probe.Sessions.Values.Sum(s => s.ActiveOpenCalls));
            probe.Sessions["D0"].OpenGate.Release();
            await probe.WaitForCreations(3).WaitAsync(Budget);
            Assert.AreEqual(3, probe.Sessions.Count); Assert.AreEqual(3, probe.ScopeIdentities.Distinct().Count());
            Assert.AreEqual(0, probe.FactoryDisposals);
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            Assert.AreEqual(2, runtime.GetSnapshot().PeakConcurrentStarts);
        }
        finally { await Cleanup(host, probe); }
        Assert.AreEqual(probe.FactoryConstructions, probe.FactoryDisposals);
        Assert.AreEqual(probe.FactoryConstructions, probe.ScopeDisposals);
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Timed Out Ready Does Not Release AStartup Slot Or Its Scope While Original Open Is Still In Flight. The final condition <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TimedOutReadyDoesNotReleaseAStartupSlotOrItsScopeWhileOriginalOpenIsStillInFlight()
    {
        var clock = new ManualCommunicationTimeProvider(); var session = new ControlledSessionLifetime(new() { HoldOpen = true });
        var probe = new Probe { Create = _ => session }; var host = MakeHost(probe, devices: 3, concurrent: 1,
            ownerOptions: new(TimeSpan.FromSeconds(3), TimeSpan.Zero), clock: clock);
        try
        {
            await host.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(3));
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Ready.WaitAsync(Budget));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.AreEqual(1, probe.Sessions.Count); Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            Assert.AreEqual(1, runtime.GetSnapshot().ActiveStarts);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, probe.Sessions.Count); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>runtime.GetSnapshot().State</c>，期望结果为 <c>CommunicationSupervisorState.Faulted</c>。
    /// <para>Checks that One Startup Failure Rolls Back The Other Required Devices And Retains The Failure by comparing <c>runtime.GetSnapshot().State</c> with <c>CommunicationSupervisorState.Faulted</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OneStartupFailureRollsBackTheOtherRequiredDevicesAndRetainsTheFailure()
    {
        var probe = new Probe { Create = id => new(new() { Faults = id == "D1" ? ControlledSessionFaults.Open : ControlledSessionFaults.None }) };
        var host = MakeHost(probe, devices: 3, concurrent: 1);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Ready.WaitAsync(Budget));
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(2, probe.Sessions.Count);
            Assert.IsTrue(probe.Sessions.Values.All(s => s.StopCalls == 1 && s.DisposeCalls == 1));
            Assert.AreEqual(2, probe.ScopeDisposals); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(CommunicationSupervisorState.Faulted, runtime.GetSnapshot().State);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Cancelling Host Stop Wait Does Not Dispose The Device Scope Or Return False Release Success by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellingHostStopWaitDoesNotDisposeTheDeviceScopeOrReturnFalseReleaseSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            using var caller = new CancellationTokenSource(); var first = runtime.StopAsync(caller.Token);
            await session.StopGate.Reached.WaitAsync(Budget); caller.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await first);
            Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, probe.FactoryDisposals);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            var second = runtime.StopAsync(); session.StopGate.Release(); await second.WaitAsync(Budget);
            Assert.AreEqual(1, probe.ScopeDisposals); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.ScopeDisposals</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Root Host Async Disposal Drains Scoped Device Dependencies After ACancelled Stop Wait by comparing <c>probe.ScopeDisposals</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RootHostAsyncDisposalDrainsScopedDeviceDependenciesAfterACancelledStopWait()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            using var caller = new CancellationTokenSource(); var stop = runtime.StopAsync(caller.Token);
            await session.StopGate.Reached.WaitAsync(Budget); caller.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
            var disposal = ((IAsyncDisposable)host).DisposeAsync().AsTask();
            Assert.IsFalse(disposal.IsCompleted); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(0, probe.ScopeDisposals);
            session.StopGate.Release(); await disposal.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
        }
        finally { session.StopGate.Release(); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.ScopeDisposals</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Unknown Session Release Retains Its Scope And Lease And Is Not Retried by comparing <c>probe.ScopeDisposals</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnknownSessionReleaseRetainsItsScopeAndLeaseAndIsNotRetried()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.StoppedSignal });
        var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.IsTrue(runtime.ResourcesReleased.IsFaulted); Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, probe.FactoryDisposals);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            var state = runtime.GetSnapshot().Devices.Single(); Assert.IsTrue(state.HasLease); Assert.IsTrue(state.HasScope);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(0, probe.ScopeDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.FactoryDisposals</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Scope Disposal Failure Keeps The Lease And Does Not Repeat Partial Scope Disposal by comparing <c>probe.FactoryDisposals</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ScopeDisposalFailureKeepsTheLeaseAndDoesNotRepeatPartialScopeDisposal()
    {
        var probe = new Probe { FailFactoryDispose = true }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(1, probe.Sessions["D0"].DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals);
            Assert.IsTrue(runtime.ResourcesReleased.IsFaulted); Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(runtime.GetSnapshot().Devices.Single().ScopeDisposalAttempted);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(1, probe.FactoryDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that AForeign Lease Conflict Does Not Release The Other Owners Lease Or Construct AFactory. The final condition <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <param name="optional">传给 AForeignLeaseConflictDoesNotReleaseTheOtherOwnersLeaseOrConstructAFactory 的 bool 输入。 / bool input to AForeignLeaseConflictDoesNotReleaseTheOtherOwnersLeaseOrConstructAFactory.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AForeignLeaseConflictDoesNotReleaseTheOtherOwnersLeaseOrConstructAFactory(bool optional)
    {
        var leases = new CommunicationResourceLeases(); var key = CommunicationResourceIdentity.Named("memory", "D0");
        Assert.IsTrue(leases.TryAcquire(key, new("other", 1, Guid.NewGuid()), out var lease));
        var probe = new Probe(); var host = MakeHost(probe, leases: leases,
            extra: o => { if (optional) o.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional)); });
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(1, leases.Count);
            Assert.IsFalse(lease!.IsReleased); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { lease!.Dispose(); await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationSupervisorTests 的场景 DistinctHostsHaveIndependentScopesLeasesAndConnectionIdentities，核对触发条件和可观察结果。
    /// <para>Checks that distinct Hosts Have Independent Scopes Leases And Connection Identities.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DistinctHostsHaveIndependentScopesLeasesAndConnectionIdentities()
    {
        var firstProbe = new Probe(); var secondProbe = new Probe(); var first = MakeHost(firstProbe); var second = MakeHost(secondProbe);
        try
        {
            await first.StartAsync(); await second.StartAsync();
            var a = first.Services.GetRequiredService<CommunicationSupervisor>(); var b = second.Services.GetRequiredService<CommunicationSupervisor>();
            await Task.WhenAll(a.Ready, b.Ready).WaitAsync(Budget);
            Assert.AreNotEqual(a.GetSnapshot().Devices[0].Session.ConnectionId, b.GetSnapshot().Devices[0].Session.ConnectionId);
            await first.StopAsync(); Assert.AreEqual(0, secondProbe.FactoryDisposals); Assert.AreEqual(0, secondProbe.Sessions["D0"].StopCalls);
            Assert.AreEqual(1, second.Services.GetRequiredService<CommunicationResourceLeases>().Count);
        }
        finally { await Cleanup(first, firstProbe); await Cleanup(second, secondProbe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.Sessions.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Normalized Duplicate Resources Fail Before Any Factory Or Session Is Created by comparing <c>probe.Sessions.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task NormalizedDuplicateResourcesFailBeforeAnyFactoryOrSessionIsCreated()
    {
        var probe = new Probe(); var host = MakeHost(probe, devices: 0, extra: o =>
        {
            o.AddDevice(new("A", "A", "sim:scope", null, CommunicationResourceIdentity.TcpClient("EXAMPLE.COM.", 502)));
            o.AddDevice(new("B", "B", "sim:scope", null, CommunicationResourceIdentity.TcpClient("example.com", 502)));
        });
        try
        {
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
        }
        // Host rejected configuration before constructing its hosted-service list; only dispose.
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Zero Device Activation And Repeated Core Registration Are Valid And Have One Supervisor. The final condition <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ZeroDeviceActivationAndRepeatedCoreRegistrationAreValidAndHaveOneSupervisor()
    {
        var probe = new Probe(); var host = MakeHost(probe, devices: 0);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreSame(runtime, host.Services.GetRequiredService<CommunicationSupervisor>());
            Assert.AreEqual(0, probe.FactoryConstructions); await host.StopAsync();
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationSupervisorTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Root Singleton Factories Are Rejected Instead Of Pretending Child Scopes Can Keep Them Alive by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void RootSingletonFactoriesAreRejectedInsteadOfPretendingChildScopesCanKeepThemAlive()
    {
        var services = new ServiceCollection(); services.AddSingleton<ScopedFactory>();
        Assert.ThrowsExactly<ArgumentException>(() => services.AddDfuiCommunicationSessionFactory<ScopedFactory>("sim", "Client", "Memory"));
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.Sessions.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Later Module Cannot Replace AScoped Factory With ARoot Singleton And Bypass Startup Validation by comparing <c>probe.Sessions.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LaterModuleCannotReplaceAScopedFactoryWithARootSingletonAndBypassStartupValidation()
    {
        // Factory delegates are opaque to ValidateOnBuild; the communication guard must catch it.
        var probe = new Probe(); var host = MakeHost(probe, lateServices: services => services.AddSingleton<ScopedFactory>(
            provider => new(provider.GetRequiredService<Probe>(), provider.GetRequiredService<ScopeSentinel>())));
        try
        {
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
        }
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    /// <summary>
    /// 检查 CommunicationSupervisor 场景结束时 <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Factory Resolution Failure Releases Partially Constructed Scope And Does Not Copy Its Exception. The final condition <c>runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <param name="optional">传给 FactoryResolutionFailureReleasesPartiallyConstructedScopeAndDoesNotCopyItsException 的 bool 输入。 / bool input to FactoryResolutionFailureReleasesPartiallyConstructedScopeAndDoesNotCopyItsException.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task FactoryResolutionFailureReleasesPartiallyConstructedScopeAndDoesNotCopyItsException(bool optional)
    {
        var probe = new Probe { FailFactoryConstruction = true }; var host = MakeHost(probe,
            extra: o => { if (optional) o.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional)); });
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            var failure = await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSupervisorFailure.FactoryResolutionFailed, failure.Failure);
            Assert.IsNull(failure.InnerException); Assert.IsFalse(failure.ToString().Contains("fixture-sensitive", StringComparison.Ordinal));
            Assert.AreEqual(1, probe.FactoryConstructions); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.AreEqual(0, probe.Sessions.Count); Assert.AreEqual(0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>probe.ScopeDisposals</c>，期望结果为 <c>faultedSignal ? 1 : 2</c>。
    /// <para>Checks that Unexpected Transport Termination After Ready Stops Siblings And Drains Their Actual Calls by comparing <c>probe.ScopeDisposals</c> with <c>faultedSignal ? 1 : 2</c>.</para>
    /// </summary>
    /// <param name="faultedSignal">传给 AreEqual 的 bool 输入。 / bool input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnexpectedTransportTerminationAfterReadyStopsSiblingsAndDrainsTheirActualCalls(bool faultedSignal)
    {
        var probe = new Probe { Create = id => new(new() { HoldStop = id == "D1" }) }; var host = MakeHost(probe, devices: 2);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            if (faultedSignal) probe.Sessions["D0"].FailStopped(); else probe.Sessions["D0"].ConfirmStopped();
            await probe.Sessions["D1"].StopGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, probe.Sessions["D1"].DisposeCalls);
            probe.Sessions["D1"].StopGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.IsTrue(runtime.GetSnapshot().Devices[0].Owner!.Failures.Contains(CommunicationSessionFailure.TransportStoppedUnexpectedly));
            Assert.AreEqual(1, probe.Sessions["D1"].DisposeCalls);
            Assert.AreEqual(!faultedSignal, runtime.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(faultedSignal ? 1 : 0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.AreEqual(faultedSignal ? 1 : 2, probe.ScopeDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationSupervisorTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Canonical Resource Identity Normalizes Known Aliases Without Resolving Dns Or Opening Ports by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void CanonicalResourceIdentityNormalizesKnownAliasesWithoutResolvingDnsOrOpeningPorts()
    {
        Assert.AreEqual(CommunicationResourceIdentity.TcpClient("EXAMPLE.COM.", 502), CommunicationResourceIdentity.TcpClient("example.com", 502));
        Assert.AreEqual(CommunicationResourceIdentity.TcpClient("::ffff:127.0.0.1", 502), CommunicationResourceIdentity.TcpClient("127.0.0.1", 502));
        Assert.AreEqual(CommunicationResourceIdentity.UdpClient("[::1]", 9600), CommunicationResourceIdentity.UdpClient("0:0:0:0:0:0:0:1", 9600));
        Assert.AreEqual(CommunicationResourceIdentity.SerialPort(@"\\.\com001"), CommunicationResourceIdentity.SerialPort("COM1"));
        Assert.AreNotEqual(CommunicationResourceIdentity.TcpClient("127.0.0.1", 502), CommunicationResourceIdentity.TcpListener("127.0.0.1", 502));
        Assert.AreEqual("/dev/ttyUSB0", CommunicationResourceIdentity.SerialPort("/dev/ttyUSB0").Address);
        Assert.ThrowsExactly<ArgumentException>(() => CommunicationResourceIdentity.TcpClient("user:password@example.com", 502));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommunicationResourceIdentity.TcpClient("example.com", 0));
    }

    /// <summary>
    /// 在 CommunicationSupervisor 场景下核对 <c>definition.Resources.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Resource Groups Are Acquired Atomically And Old Release Cannot Remove ANew Owners Lease by comparing <c>definition.Resources.Count</c> with <c>2</c>.</para>
    /// </summary>
    [TestMethod]
    public void ResourceGroupsAreAcquiredAtomicallyAndOldReleaseCannotRemoveANewOwnersLease()
    {
        var table = new CommunicationResourceLeases(); var a = CommunicationResourceIdentity.Named("memory", "A"); var b = CommunicationResourceIdentity.Named("memory", "B");
        var owner = new CommunicationSessionId("one", 1, Guid.NewGuid());
        Assert.IsTrue(table.TryAcquire(b, owner, out var existing));
        Assert.IsFalse(table.TryAcquireAll([a, b], new("two", 1, Guid.NewGuid()), out var failed));
        Assert.AreEqual(0, failed.Count); Assert.AreEqual(1, table.Count);
        Assert.IsTrue(table.TryAcquire(a, owner, out var first)); first!.Dispose();
        Assert.IsTrue(table.TryAcquire(a, new("three", 1, Guid.NewGuid()), out var newer)); first.Dispose();
        Assert.AreEqual(2, table.Count); Assert.IsFalse(newer!.IsReleased);
        existing!.Dispose(); newer.Dispose(); Assert.AreEqual(0, table.Count);
        var definition = CommunicationDeviceDefinition.ForResources("dev", "dev", "cap", [a, b]);
        Assert.AreEqual(2, definition.Resources.Count);
    }

    /// <summary>
    /// 在 CommunicationSupervisorTests 中隔离 Probe 的设备会话协调。
    /// <para>Isolates device supervision for Probe within CommunicationSupervisorTests.</para>
    /// </summary>
    public sealed class Probe
    {
        /// <summary>
        /// 由当前实例的 <c>new()</c> 计算，读取时以 Probe 的状态为准。
        /// <para>Derived from <c>new()</c> in the current Probe context.</para>
        /// </summary>
        public Func<string, ControlledSessionLifetime> Create { get; init; } = _ => new();
        /// <summary>
        /// 记录 Probe 场景中的 Sessions，用于核对预期和实际行为。
        /// <para>Captures sessions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public ConcurrentDictionary<string, ControlledSessionLifetime> Sessions { get; } = new(StringComparer.Ordinal);
        /// <summary>
        /// 记录 Probe 场景中的 ScopeIdentities，用于核对预期和实际行为。
        /// <para>Captures scope identities for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public ConcurrentBag<Guid> ScopeIdentities { get; } = [];
        /// <summary>
        /// 记录 Probe 场景中的 FactoryConstructions，用于核对预期和实际行为。
        /// <para>Captures factory constructions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public int FactoryConstructions, FactoryDisposals, ScopeDisposals;
        /// <summary>
        /// 供 Probe 在处理 Fail Factory Dispose 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail factory dispose in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FailFactoryDispose { get; init; }
        /// <summary>
        /// 供 Probe 在处理 Fail Factory Construction 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail factory construction in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FailFactoryConstruction { get; init; }
        /// <summary>
        /// 供 Probe 在处理 Disposed Factory Saw Only Released Sessions 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for disposed factory saw only released sessions in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool DisposedFactorySawOnlyReleasedSessions = true;
        private readonly object _gate = new();
        private readonly List<(int Count, TaskCompletionSource Signal)> _waiters = [];
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 Probe 中核对 Wait For Creations 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the wait for creations scenario in Probe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="count">本次操作涉及的元素数量。 / Number of elements included in the operation.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitForCreations(int count)
        {
            lock (_gate) { if (Sessions.Count >= count) return Task.CompletedTask; var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); _waiters.Add((count, signal)); return signal.Task; }
        }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 Probe 中核对 Created 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the created scenario in Probe within the supplied test conditions.</para>
        /// </summary>
        public void Created()
        {
            lock (_gate) foreach (var waiter in _waiters.Where(w => Sessions.Count >= w.Count).ToArray()) { _waiters.Remove(waiter); waiter.Signal.TrySetResult(); }
        }
    }
    /// <summary>
    /// 在 CommunicationSupervisorTests 中隔离 ScopeSentinel 的设备会话协调。
    /// <para>Isolates device supervision for ScopeSentinel within CommunicationSupervisorTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class ScopeSentinel(Probe probe) : IDisposable
    {
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals);
    }
    /// <summary>
    /// 在 CommunicationSupervisorTests 中隔离 ScopedFactory 的设备会话协调。
    /// <para>Isolates device supervision for ScopedFactory within CommunicationSupervisorTests.</para>
    /// </summary>
    public sealed class ScopedFactory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe; private ControlledSessionLifetime? _session;
        /// <summary>
        /// 为 ScopedFactory 绑定本次使用的依赖与初始条件（probe, sentinel）。
        /// <para>Initializes ScopedFactory with the supplied probe, sentinel context.</para>
        /// </summary>
        /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
        /// <param name="sentinel">传给 Add 的 ScopeSentinel 输入。 / ScopeSentinel input to Add.</param>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>probe.FailFactoryConstruction</c>。 / Rejected when a guard holds, including <c>probe.FailFactoryConstruction</c>.</exception>
        public ScopedFactory(Probe probe, ScopeSentinel sentinel)
        {
            _probe = probe; Interlocked.Increment(ref probe.FactoryConstructions); probe.ScopeIdentities.Add(sentinel.Id);
            if (probe.FailFactoryConstruction) throw new InvalidOperationException("fixture-sensitive-factory-construction");
        }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        { _session = _probe.Create(definition.DeviceId); _probe.Sessions[definition.DeviceId] = _session; _probe.Created(); return _session; }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_probe.FailFactoryDispose</c>。 / Rejected when a guard holds, including <c>_probe.FailFactoryDispose</c>.</exception>
        public void Dispose()
        {
            if (_session is not null && (_session.DisposeCalls != 1 || _session.ActiveOpenCalls != 0 || _session.ActiveStopCalls != 0)) _probe.DisposedFactorySawOnlyReleasedSessions = false;
            Interlocked.Increment(ref _probe.FactoryDisposals);
            if (_probe.FailFactoryDispose) throw new InvalidOperationException("fixture-sensitive-factory-message");
        }
    }
}
