// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedCommandTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationOwnedCommand 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationOwnedCommand.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对命令执行与状态回报。
//                          Checks command execution and status using isolated cases.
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
/// 验证 CommunicationOwnedCommand 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationOwnedCommand.</para>
/// </summary>
[TestClass]
public sealed partial class CommunicationOwnedCommandTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly CommunicationSessionOwnerOptions LongGrace = new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    private static CommunicationWriteRequest Request(CommunicationSessionId session, Guid? id = null) =>
        new(session, id ?? Guid.NewGuid(), "fixture-operator", null, [KeyValuePair.Create("P", CommunicationValue.FromBoolean(true))]);
    private static CommunicationSessionId Identity(CommunicationSupervisor supervisor, int index = 0) => supervisor.GetSnapshot().Devices[index].Session;

    private static (IHost Host, Probe Probe) Build(ICommunicationSessionLifetime[] sessions, bool writes = true, bool connections = true,
        CommunicationSessionOwnerOptions? ownerOptions = null, CommunicationIoBudgetOptions? budget = null,
        CommunicationCommandQueueOptions? queue = null, CommunicationIoKind[]? kinds = null, TimeProvider? clock = null,
        CommunicationCommandCapacityOptions? capacity = null)
    {
        var probe = new Probe(sessions); var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.ClearProviders();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Services.AddSingleton(probe); builder.Services.AddScoped<Sentinel>();
        if (clock is not null) builder.Services.AddSingleton(clock);
        for (var i = 0; i < sessions.Length; i++)
            if (kinds is null) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:writer-" + i, "Client", "Memory");
            else builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:writer-" + i, "Client", "Memory", kinds[i]);
        builder.Services.AddDfuiCommunication(o =>
        {
            o.EnableConnections = connections; o.EnableWrites = writes; o.SessionOptions = ownerOptions ?? LongGrace;
            o.IoBudget = budget ?? new(); o.CommandQueue = queue ?? new();
            o.CommandCapacity = capacity ?? new();
            for (var i = 0; i < sessions.Length; i++) o.AddDevice(new("D" + i, "模拟" + i, "fixture:writer-" + i, null, CommunicationResourceIdentity.Named("memory", "D" + i)));
        });
        return (builder.Build(), probe);
    }

    private static void Release(Probe probe)
    {
        foreach (var instance in probe.Sessions)
        {
            var lifetime = instance as ControlledSessionLifetime;
            if (instance is ControlledWriteSession writer)
            { writer.WriteGate.Release(); writer.WriteCancellationGate.Release(); lifetime = writer.Lifetime; }
            if (lifetime is null) continue;
            lifetime.OpenGate.Release(); lifetime.StopGate.Release(); lifetime.AbortGate.Release(); lifetime.DisposeGate.Release(); lifetime.CancellationGate.Release();
        }
    }
    private static async Task Cleanup(IHost host, Probe probe)
    {
        var stop = host.StopAsync(); Release(probe);
        try { await stop.WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        try { await ((IAsyncDisposable)host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>session.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Write Capable Session Stays Read Only Without Explicit Host Opt In by comparing <c>session.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WriteCapableSessionStaysReadOnlyWithoutExplicitHostOptIn()
    {
        var session = new ControlledWriteSession(); var (host, probe) = Build([session], writes: false);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime)));
            Assert.AreEqual(CommunicationCommandAdmission.WritesDisabled, submission.Admission);
            Assert.AreEqual(CommunicationWriteFailure.PermissionDenied, (await submission.Ticket.Completion).Progress["P"].Failure);
            Assert.IsNull(runtime.GetSnapshot().Devices[0].Commands); Assert.AreEqual(0, session.Writes);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>session.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Write Opt In Without Connection Opt In Fails Before Factory Or Open by comparing <c>session.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WriteOptInWithoutConnectionOptInFailsBeforeFactoryOrOpen()
    {
        var session = new ControlledWriteSession(); var (host, probe) = Build([session], connections: false);
        try
        {
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, session.Lifetime.OpenCalls); Assert.AreEqual(0, session.Writes);
        }
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>session.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Queue Appears Only After Handshake And Host Ready Then Acknowledges Without Claiming Applied by comparing <c>session.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task QueueAppearsOnlyAfterHandshakeAndHostReadyThenAcknowledgesWithoutClaimingApplied()
    {
        var session = new ControlledWriteSession(new() { Lifetime = new() { HoldOpen = true } }); var (host, probe) = Build([session]);
        try
        {
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); var request = Request(Identity(runtime));
            Assert.AreEqual(CommunicationCommandAdmission.NotReady, runtime.TryEnqueue(request).Admission); Assert.AreEqual(0, probe.FactoryConstructions);
            await host.StartAsync(); await session.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.NotReady, runtime.TryEnqueue(request).Admission); Assert.IsNull(runtime.GetSnapshot().Devices[0].Commands);
            session.Lifetime.OpenGate.Release(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(request); Assert.AreEqual(CommunicationCommandAdmission.Accepted, submission.Admission);
            var result = await submission.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationWriteStage.Acknowledged, result.Progress["P"].Stage);
            Assert.AreEqual(1, runtime.GetSnapshot().Devices[0].Commands!.RememberedOperations); Assert.AreEqual(1, session.Writes);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>session.OpenCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Read Only Lifetime Does Not Need To Implement Write Contract by comparing <c>session.OpenCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadOnlyLifetimeDoesNotNeedToImplementWriteContract()
    {
        var session = new ControlledSessionLifetime(); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.NotSupported, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            Assert.IsNull(runtime.GetSnapshot().Devices[0].Commands); Assert.AreEqual(1, session.OpenCalls);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>runtime.GetSnapshot().Devices[0].Commands!.RememberedOperations</c>，期望结果为 <c>0</c>。
    /// <para>Checks that New Generation Or Unconfigured Device Cannot Reach The Owned Queue by comparing <c>runtime.GetSnapshot().Devices[0].Commands!.RememberedOperations</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task NewGenerationOrUnconfiguredDeviceCannotReachTheOwnedQueue()
    {
        var session = new ControlledWriteSession(); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var id = Identity(runtime);
            Assert.AreEqual(CommunicationCommandAdmission.WrongSession, runtime.TryEnqueue(Request(new(id.DeviceId, id.Generation + 1, Guid.NewGuid()))).Admission);
            Assert.AreEqual(CommunicationCommandAdmission.WrongSession, runtime.TryEnqueue(Request(new("unknown", 1, Guid.NewGuid()))).Admission);
            Assert.AreEqual(0, session.Writes); Assert.AreEqual(0, runtime.GetSnapshot().Devices[0].Commands!.RememberedOperations);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedCommandTests 的场景 CancelledHostStopWaitCannotStopOrDisposeSessionBeforeActualWriteReturns，核对触发条件和可观察结果。
    /// <para>Checks that cancelled Host Stop Wait Cannot Stop Or Dispose Session Before Actual Write Returns.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelledHostStopWaitCannotStopOrDisposeSessionBeforeActualWriteReturns()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true }); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>();
            var first = runtime.TryEnqueue(Request(Identity(runtime))); await session.WriteGate.Reached.WaitAsync(Deadline);
            var second = runtime.TryEnqueue(Request(Identity(runtime))); using var caller = new CancellationTokenSource();
            var stop = runtime.StopAsync(caller.Token); caller.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
            Assert.AreEqual(CommunicationCommandAdmission.Stopping, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            Assert.AreEqual(0, session.Lifetime.StopCalls); Assert.AreEqual(0, session.Lifetime.DisposeCalls); Assert.AreEqual(0, probe.ScopeDisposals);
            Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsFalse(runtime.ResourcesReleased.IsCompleted); Assert.IsFalse(runtime.Completion.IsCompleted);
            session.WriteGate.Release(); await runtime.StopAsync().WaitAsync(Deadline);
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await first.Ticket.Completion).Progress["P"].Stage);
            Assert.AreEqual(CommunicationWriteFailure.Stopping, (await second.Ticket.Completion).Progress["P"].Failure);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.IsFalse(session.StopOverlappedWrite); Assert.IsFalse(session.DisposeOverlappedWrite); Assert.IsTrue(probe.FactoryDisposedAfterSession);
            CollectionAssert.AreEqual(new[] { "write-enter", "write-exit", "stop-enter", "stop-exit", "dispose" }, session.Events.ToArray());
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedCommandTests 的场景 ReturnedWriteStillRetainsScopeAndPermitUntilSdkCancellationCallbackEnds，核对触发条件和可观察结果。
    /// <para>Checks that returned Write Still Retains Scope And Permit Until Sdk Cancellation Callback Ends.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReturnedWriteStillRetainsScopeAndPermitUntilSdkCancellationCallbackEnds()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true, HoldWriteCancellationCallback = true }); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await session.WriteGate.Reached.WaitAsync(Deadline); var stop = runtime.StopAsync();
            await session.WriteCancellationGate.Reached.WaitAsync(Deadline); session.WriteGate.Release(); await session.WriteFinished.WaitAsync(Deadline);
            Assert.AreEqual(0, session.ActiveWrites); Assert.AreEqual(1, session.ActiveWriteCallbacks);
            Assert.AreEqual(0, session.Lifetime.StopCalls); Assert.AreEqual(0, probe.FactoryDisposals); Assert.IsFalse(submission.Ticket.Completion.IsCompleted);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationIoBudget>().GetSnapshot().Active); Assert.IsFalse(stop.IsCompleted);
            session.WriteCancellationGate.Release(); await stop.WaitAsync(Deadline);
            Assert.IsFalse(session.StopOverlappedWrite); Assert.IsFalse(session.DisposeOverlappedWrite); Assert.AreEqual(1, probe.ScopeDisposals);
            var events = session.Events.ToList(); Assert.IsTrue(events.IndexOf("callback-exit") < events.IndexOf("stop-enter"));
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedCommandTests 的场景 StopGraceCanAbortWhileCommandDrainIsBlockedAndAbortIsNotFakeCompletion，核对触发条件和可观察结果。
    /// <para>Checks that stop Grace Can Abort While Command Drain Is Blocked And Abort Is Not Fake Completion.</para>
    /// </summary>
    /// <param name="abortUnblocksWrite">用于初始化 ReleaseWriteOnAbort 的 bool 值。 / bool value used to initialize ReleaseWriteOnAbort.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task StopGraceCanAbortWhileCommandDrainIsBlockedAndAbortIsNotFakeCompletion(bool abortUnblocksWrite)
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true, ReleaseWriteOnAbort = abortUnblocksWrite });
        var (host, probe) = Build([session], ownerOptions: new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await session.WriteGate.Reached.WaitAsync(Deadline); var stop = runtime.StopAsync();
            await session.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            if (!abortUnblocksWrite)
            {
                Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, session.Lifetime.StopCalls); Assert.AreEqual(0, probe.ScopeDisposals);
                Assert.AreEqual(1, session.ActiveWrites); Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationIoBudget>().GetSnapshot().Active);
                session.WriteGate.Release();
            }
            await stop.WaitAsync(Deadline);
            Assert.AreEqual(1, session.Lifetime.AbortCalls); Assert.AreEqual(1, session.Lifetime.DisposeCalls);
            Assert.IsFalse(session.StopOverlappedWrite); Assert.IsFalse(session.DisposeOverlappedWrite);
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await submission.Ticket.Completion).Progress["P"].Stage);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedCommandTests 的场景 SiblingRuntimeFailureRetainsTheWritingDevicesScopeUntilItsCallEnds，核对触发条件和可观察结果。
    /// <para>Checks that sibling Runtime Failure Retains The Writing Devices Scope Until Its Call Ends.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SiblingRuntimeFailureRetainsTheWritingDevicesScopeUntilItsCallEnds()
    {
        var writer = new ControlledWriteSession(new() { HoldWrite = true }); var other = new ControlledSessionLifetime(); var (host, probe) = Build([writer, other]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await writer.WriteGate.Reached.WaitAsync(Deadline); other.ConfirmStopped();
            using var timeout = new CancellationTokenSource(Deadline);
            while (runtime.GetSnapshot().State != CommunicationSupervisorState.Stopping) await Task.Delay(1, timeout.Token);
            Assert.IsTrue(runtime.GetSnapshot().Devices[0].HasScope); Assert.AreEqual(0, writer.Lifetime.StopCalls); Assert.IsFalse(runtime.Completion.IsCompleted);
            writer.WriteGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Deadline));
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(2, probe.ScopeDisposals);
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await submission.Ticket.Completion).Progress["P"].Stage);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedCommand 场景结束时 <c>budget.GetSnapshot().Stopping</c> 为真。
    /// <para>Checks that Root Host Async Dispose Retains Scope And Budget Until The Owned Write Actually Finishes. The final condition <c>budget.GetSnapshot().Stopping</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RootHostAsyncDisposeRetainsScopeAndBudgetUntilTheOwnedWriteActuallyFinishes()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true }); var (host, probe) = Build([session]); Task? disposal = null;
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>(); runtime.TryEnqueue(Request(Identity(runtime))); await session.WriteGate.Reached.WaitAsync(Deadline);
            disposal = ((IAsyncDisposable)host).DisposeAsync().AsTask();
            Assert.IsFalse(disposal.IsCompleted); Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(1, budget.GetSnapshot().Active);
            Assert.IsFalse(budget.GetSnapshot().Stopping); // Budget must be disposed after supervisor-owned sessions.
            session.WriteGate.Release(); await disposal.WaitAsync(Deadline);
            Assert.AreEqual(1, session.Lifetime.DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals); Assert.IsTrue(probe.FactoryDisposedAfterSession);
            Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.IsTrue(budget.GetSnapshot().Stopping);
        }
        finally { Release(probe); await (disposal ?? ((IAsyncDisposable)host).DisposeAsync().AsTask()).WaitAsync(Deadline); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedCommand 场景结束时 <c>one.Ticket.Completion.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Shared Budget Waiting Command Is Cancelled Unsent When Host Stops. The final condition <c>one.Ticket.Completion.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SharedBudgetWaitingCommandIsCancelledUnsentWhenHostStops()
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true }); var second = new ControlledWriteSession();
        var (host, probe) = Build([first, second], budget: new(1, 1), kinds: [CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>(); var one = runtime.TryEnqueue(Request(Identity(runtime))); await first.WriteGate.Reached.WaitAsync(Deadline);
            var two = runtime.TryEnqueue(Request(Identity(runtime, 1))); using var timeout = new CancellationTokenSource(Deadline);
            while (budget.GetSnapshot().Waiting == 0) await Task.Delay(1, timeout.Token);
            var stop = runtime.StopAsync();
            var unsent = await two.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, unsent.Progress["P"].Stage);
            Assert.AreEqual(0, second.Writes); Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.IsFalse(stop.IsCompleted);
            first.WriteGate.Release(); await stop.WaitAsync(Deadline); Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.IsTrue(one.Ticket.Completion.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>budget.GetSnapshot().PeakSynchronousActive</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Factory Io Classification Uses Shared Total And Synchronous Sub Budget by comparing <c>budget.GetSnapshot().PeakSynchronousActive</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FactoryIoClassificationUsesSharedTotalAndSynchronousSubBudget()
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true }); var second = new ControlledWriteSession(); var third = new ControlledWriteSession();
        var (host, probe) = Build([first, second, third], budget: new(2, 1), kinds: [CommunicationIoKind.SynchronousFallback, CommunicationIoKind.Asynchronous, CommunicationIoKind.SynchronousFallback]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>(); var a = runtime.TryEnqueue(Request(Identity(runtime))); await first.WriteGate.Reached.WaitAsync(Deadline);
            var c = runtime.TryEnqueue(Request(Identity(runtime, 2))); using var timeout = new CancellationTokenSource(Deadline);
            while (budget.GetSnapshot().Waiting == 0) await Task.Delay(1, timeout.Token);
            var b = runtime.TryEnqueue(Request(Identity(runtime, 1))); await b.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(0, third.Writes); Assert.AreEqual(2, budget.GetSnapshot().PeakActive); Assert.AreEqual(1, budget.GetSnapshot().PeakSynchronousActive);
            first.WriteGate.Release(); await Task.WhenAll(a.Ticket.Completion, c.Ticket.Completion).WaitAsync(Deadline);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedCommand 场景结束时 <c>probe.FactoryDisposedAfterSession</c> 为真。
    /// <para>Checks that Command Failure Keeps Its Evidence And Duplicate Id Cannot Replay Before Clean Shutdown. The final condition <c>probe.FactoryDisposedAfterSession</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CommandFailureKeepsItsEvidenceAndDuplicateIdCannotReplayBeforeCleanShutdown()
    {
        var session = new ControlledWriteSession(new() { FailWrite = true }); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var request = Request(Identity(runtime)); var result = await runtime.TryEnqueue(request).Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandFailure.ExecutorFailed, result.Failure); Assert.AreEqual(CommunicationWriteStage.Indeterminate, result.Progress["P"].Stage);
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, runtime.TryEnqueue(request).Admission); Assert.AreEqual(1, session.Writes);
            await host.StopAsync().WaitAsync(Deadline); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.IsTrue(probe.FactoryDisposedAfterSession);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>probe.ScopeDisposals</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stop During Open Cannot Publish AQueue Or Send After Handshake Returns by comparing <c>probe.ScopeDisposals</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopDuringOpenCannotPublishAQueueOrSendAfterHandshakeReturns()
    {
        var session = new ControlledWriteSession(new() { Lifetime = new() { HoldOpen = true } }); var (host, probe) = Build([session]);
        try
        {
            await host.StartAsync(); await session.Lifetime.OpenGate.Reached.WaitAsync(Deadline); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            var stop = runtime.StopAsync(); session.Lifetime.OpenGate.Release(); await stop.WaitAsync(Deadline);
            Assert.IsNull(runtime.GetSnapshot().Devices[0].Commands); Assert.AreEqual(0, session.Writes);
            Assert.AreEqual(CommunicationCommandAdmission.Stopping, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, probe.ScopeDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>first.Writes</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Host Does Not Admit Writes Until Every Required Session Is Ready by comparing <c>first.Writes</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostDoesNotAdmitWritesUntilEveryRequiredSessionIsReady()
    {
        var first = new ControlledWriteSession(); var second = new ControlledWriteSession(new() { Lifetime = new() { HoldOpen = true } });
        var (host, probe) = Build([first, second]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await second.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
            using var timeout = new CancellationTokenSource(Deadline);
            while (runtime.GetSnapshot().Devices[0].Commands is null) await Task.Delay(1, timeout.Token);
            Assert.IsFalse(runtime.Ready.IsCompleted); Assert.AreEqual(CommunicationCommandAdmission.NotReady, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            Assert.AreEqual(0, first.Writes); second.Lifetime.OpenGate.Release(); await runtime.Ready.WaitAsync(Deadline);
            await runtime.TryEnqueue(Request(Identity(runtime))).Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(1, first.Writes);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedCommand 场景结束时 <c>session.DisposeOverlappedWrite</c> 为假。
    /// <para>Checks that Write Callback Still In Flight Gets Grace Abort Even After The Executor Returned. The final condition <c>session.DisposeOverlappedWrite</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task WriteCallbackStillInFlightGetsGraceAbortEvenAfterTheExecutorReturned()
    {
        var clock = new ManualCommunicationTimeProvider(); var session = new ControlledWriteSession(new() { HoldWrite = true, HoldWriteCancellationCallback = true });
        var (host, probe) = Build([session], ownerOptions: new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(3)), clock: clock);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await session.WriteGate.Reached.WaitAsync(Deadline); var stop = runtime.StopAsync();
            await session.WriteCancellationGate.Reached.WaitAsync(Deadline); session.WriteGate.Release(); await session.WriteFinished.WaitAsync(Deadline);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Deadline); clock.Advance(TimeSpan.FromSeconds(3));
            await session.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.AreEqual(0, session.ActiveWrites); Assert.AreEqual(1, session.ActiveWriteCallbacks); Assert.IsFalse(stop.IsCompleted);
            Assert.AreEqual(0, session.Lifetime.StopCalls); Assert.AreEqual(0, probe.ScopeDisposals);
            session.WriteCancellationGate.Release(); await stop.WaitAsync(Deadline);
            Assert.IsTrue(submission.Ticket.Completion.IsCompletedSuccessfully); Assert.AreEqual(1, session.Lifetime.AbortCalls); Assert.IsFalse(session.DisposeOverlappedWrite);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 检查 CommunicationOwnedCommand 场景结束时 <c>first.DisposeOverlappedWrite</c> 为假。
    /// <para>Checks that Failure On Writing Device Stops Its Sibling Before The Failed Devices Blocked Write Drains. The final condition <c>first.DisposeOverlappedWrite</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FailureOnWritingDeviceStopsItsSiblingBeforeTheFailedDevicesBlockedWriteDrains()
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true }); var sibling = new ControlledSessionLifetime(); var (host, probe) = Build([first, sibling]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await first.WriteGate.Reached.WaitAsync(Deadline);
            first.Lifetime.ConfirmStopped(); // Deliberately broken early Stopped signal cannot override the live command.
            await sibling.StopFinished.WaitAsync(Deadline);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, first.Lifetime.StopCalls); Assert.AreEqual(0, first.Lifetime.DisposeCalls); Assert.IsTrue(runtime.GetSnapshot().Devices[0].HasScope);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationIoBudget>().GetSnapshot().Active);
            first.WriteGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Deadline));
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await submission.Ticket.Completion).Progress["P"].Stage);
            Assert.IsFalse(first.DisposeOverlappedWrite);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 验证 CommunicationOwnedCommandTests 的场景 UnexpectedDriverGetterFailureClosesAndDrainsPublishedQueueWithoutReportingSuccessfulCompletion，核对触发条件和可观察结果。
    /// <para>Checks that unexpected Driver Getter Failure Closes And Drains Published Queue Without Reporting Successful Completion.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnexpectedDriverGetterFailureClosesAndDrainsPublishedQueueWithoutReportingSuccessfulCompletion()
    {
        var broken = new ThrowingStoppedWriter(); var (host, probe) = Build([broken]);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            await broken.WatchReadEntered.Task.WaitAsync(Deadline);
            var submission = runtime.TryEnqueue(Request(Identity(runtime))); await broken.Inner.WriteGate.Reached.WaitAsync(Deadline);
            broken.ReleaseRead(); using var timeout = new CancellationTokenSource(Deadline);
            while (runtime.GetSnapshot().State != CommunicationSupervisorState.Stopping) await Task.Delay(1, timeout.Token);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.AreEqual(0, probe.FactoryDisposals);
            Assert.AreEqual(CommunicationCommandAdmission.Stopping, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            broken.Inner.WriteGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Deadline));
            Assert.IsTrue(runtime.ResourcesReleased.IsFaulted); Assert.IsTrue(runtime.GetSnapshot().Devices[0].HasScope);
            Assert.IsTrue(runtime.GetSnapshot().Devices[0].Owner!.Failures.Contains(CommunicationSessionFailure.ControlFailed));
            Assert.AreEqual(CommunicationSessionState.Faulted, runtime.GetSnapshot().Devices[0].Owner!.State);
            Assert.AreEqual(0, broken.Inner.Lifetime.DisposeCalls); Assert.AreEqual(0, probe.ScopeDisposals);
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await submission.Ticket.Completion).Progress["P"].Stage);
        }
        finally { broken.ReleaseRead(); broken.Inner.WriteGate.Release(); await Cleanup(host, probe); broken.DisposeGate(); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommand 场景下核对 <c>runtime.GetSnapshot().Devices[0].Commands!.Outstanding</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Host Queue Options Bound In Flight Commands And Stop Submission Race Has No Extra Io by comparing <c>runtime.GetSnapshot().Devices[0].Commands!.Outstanding</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostQueueOptionsBoundInFlightCommandsAndStopSubmissionRaceHasNoExtraIo()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true }); var (host, probe) = Build([session], queue: new(1));
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var identity = Identity(runtime); var first = runtime.TryEnqueue(Request(identity)); await session.WriteGate.Reached.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.QueueFull, runtime.TryEnqueue(Request(identity)).Admission);
            var racing = Enumerable.Range(0, 32).Select(_ => Task.Run(() => runtime.TryEnqueue(Request(identity)))).ToArray(); var stop = runtime.StopAsync();
            var submissions = await Task.WhenAll(racing).WaitAsync(Deadline);
            Assert.IsTrue(submissions.All(s => s.Admission is CommunicationCommandAdmission.QueueFull or CommunicationCommandAdmission.Stopping));
            Assert.AreEqual(1, session.Writes); session.WriteGate.Release(); await stop.WaitAsync(Deadline);
            Assert.IsTrue(first.Ticket.Completion.IsCompletedSuccessfully); Assert.AreEqual(0, runtime.GetSnapshot().Devices[0].Commands!.Outstanding);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 在 CommunicationOwnedCommandTests 中隔离 ThrowingStoppedWriter 的命令执行与状态回报。
    /// <para>Isolates command execution and status for ThrowingStoppedWriter within CommunicationOwnedCommandTests.</para>
    /// </summary>
    public sealed class ThrowingStoppedWriter : ICommunicationSessionLifetime, ICommunicationWriteExecutor
    {
        private readonly ManualResetEventSlim _release = new();
        private int _reads;
        /// <summary>
        /// 记录 ThrowingStoppedWriter 场景中的 Inner，用于核对预期和实际行为。
        /// <para>Captures inner for comparing expected and observed behavior in ThrowingStoppedWriter.</para>
        /// </summary>
        public ControlledWriteSession Inner { get; } = new(new() { HoldWrite = true });
        /// <summary>
        /// 供等待方观察 ThrowingStoppedWriter 的 Watch Read Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Watch Read Entered milestone in ThrowingStoppedWriter without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource WatchReadEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Increment(ref _reads) == 2</c>。 / Rejected when a guard holds, including <c>Interlocked.Increment(ref _reads) == 2</c>.</exception>
        public Task Stopped
        {
            get
            {
                if (Interlocked.Increment(ref _reads) == 2)
                { WatchReadEntered.TrySetResult(); _release.Wait(); throw new InvalidOperationException("fixture-sensitive-stopped-getter"); }
                return Inner.Stopped;
            }
        }
        /// <summary>
        /// 在 ThrowingStoppedWriter 中核对 Release Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release read scenario in ThrowingStoppedWriter within the supplied test conditions.</para>
        /// </summary>
        public void ReleaseRead() => _release.Set();
        /// <summary>
        /// 在 ThrowingStoppedWriter 中核对 Dispose Gate 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the dispose gate scenario in ThrowingStoppedWriter within the supplied test conditions.</para>
        /// </summary>
        public void DisposeGate() => _release.Dispose();
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        public Task OpenAsync(CancellationToken token) => Inner.OpenAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 在 ThrowingStoppedWriter 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in ThrowingStoppedWriter within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token) => Inner.ExecuteAsync(attempt, token);
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Inner.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken token) => Inner.StopAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Inner.DisposeAsync();
    }

    /// <summary>
    /// 在 CommunicationOwnedCommandTests 中隔离 Probe 的命令执行与状态回报。
    /// <para>Isolates command execution and status for Probe within CommunicationOwnedCommandTests.</para>
    /// </summary>
    /// <param name="sessions">本次调用的 sessions 输入，按 ICommunicationSessionLifetime[] 约定处理。 / ICommunicationSessionLifetime[] input for sessions in this operation.</param>
    public sealed class Probe(ICommunicationSessionLifetime[] sessions)
    {
        /// <summary>
        /// 记录 Probe 场景中的 Sessions，用于核对预期和实际行为。
        /// <para>Captures sessions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public ICommunicationSessionLifetime[] Sessions { get; } = sessions;
        /// <summary>
        /// 记录 Probe 场景中的 FactoryConstructions，用于核对预期和实际行为。
        /// <para>Captures factory constructions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public int FactoryConstructions, FactoryDisposals, ScopeDisposals;
        /// <summary>
        /// 供 Probe 在处理 Factory Disposed After Session 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for factory disposed after session in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FactoryDisposedAfterSession = true;
    }
    /// <summary>
    /// 在 CommunicationOwnedCommandTests 中隔离 Sentinel 的命令执行与状态回报。
    /// <para>Isolates command execution and status for Sentinel within CommunicationOwnedCommandTests.</para>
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
    /// 在 CommunicationOwnedCommandTests 中隔离 Factory 的命令执行与状态回报。
    /// <para>Isolates command execution and status for Factory within CommunicationOwnedCommandTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="sentinel">本次调用的 sentinel 输入，按 Sentinel 约定处理。 / Sentinel input for sentinel in this operation.</param>
    public sealed class Factory(Probe probe, Sentinel sentinel) : ICommunicationSessionFactory, IDisposable
    {
        private readonly Sentinel _sentinel = sentinel;
        private readonly Probe _probe = Construct(probe);
        private ICommunicationSessionLifetime? _session;
        private static Probe Construct(Probe probe) { Interlocked.Increment(ref probe.FactoryConstructions); return probe; }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => _session = _probe.Sessions[int.Parse(definition.DeviceId.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture)];
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            _ = _sentinel;
            if (_session is ControlledWriteSession writer && (writer.ActiveWrites != 0 || writer.ActiveWriteCallbacks != 0 || writer.Lifetime.DisposeCalls != 1)) _probe.FactoryDisposedAfterSession = false;
            Interlocked.Increment(ref _probe.FactoryDisposals);
        }
    }
}
