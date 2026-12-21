// ============================================================================
// 文件名称 / File Name   : CommunicationSessionOwnerTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationSessionOwner 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationSessionOwner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对会话所有权。
//                          Checks session ownership using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationSessionOwner 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationSessionOwner.</para>
/// </summary>
[TestClass]
public sealed class CommunicationSessionOwnerTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);
    private static CommunicationDeviceDefinition Definition() => new("sim-device", "模拟设备", "test:lifetime");
    private static CommunicationSessionOwner Owner(ICommunicationSessionFactory factory,
        CommunicationSessionOwnerOptions? options = null, TimeProvider? clock = null,
        ILogger<CommunicationSessionOwner>? logger = null) => new(factory, Definition(),
            new("sim-device", 1, Guid.NewGuid()), options ?? new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)), clock, logger);
    private static ControlledSessionFactory Factory(ControlledSessionLifetime session) => new((_, _) => session);

    private static async Task Cleanup(CommunicationSessionOwner owner, ControlledSessionLifetime session)
    {
        session.OpenGate.Release(); session.StopGate.Release(); session.AbortGate.Release(); session.DisposeGate.Release(); session.CancellationGate.Release();
        session.ConfirmStopped();
        try { await owner.DisposeAsync().AsTask().WaitAsync(Budget); }
        catch (CommunicationSessionLifecycleException) { /* Expected adversarial fixture failure, no real handles. */ }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>owner.GetSnapshot().State</c>，期望结果为 <c>CommunicationSessionState.Online</c>。
    /// <para>Checks that Construction Does Not Create ASession And Explicit Start Does Not Wait For Handshake by comparing <c>owner.GetSnapshot().State</c> with <c>CommunicationSessionState.Online</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConstructionDoesNotCreateASessionAndExplicitStartDoesNotWaitForHandshake()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var factory = Factory(session);
        var owner = Owner(factory);
        try
        {
            Assert.AreEqual(0, factory.CreateCalls);
            await owner.StartAsync().WaitAsync(Budget);
            await session.OpenGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(owner.Ready.IsCompleted);
            Assert.AreEqual(1, factory.CreateCalls);
            Assert.AreEqual(CommunicationSessionState.Opening, owner.GetSnapshot().State);
            Assert.AreEqual(1, owner.GetSnapshot().ActiveLifecycleCalls);
            await owner.StartAsync();
            Assert.AreEqual(1, factory.CreateCalls);
            session.OpenGate.Release();
            await owner.Ready.WaitAsync(Budget);
            Assert.AreEqual(CommunicationSessionState.Online, owner.GetSnapshot().State);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Transport Already Stopped During Open Cannot Become Ready Or Dispose Before Open Returns by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TransportAlreadyStoppedDuringOpenCannotBecomeReadyOrDisposeBeforeOpenReturns()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            session.ConfirmStopped();
            Assert.IsFalse(owner.Ready.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.IsFalse(owner.Ready.IsCompletedSuccessfully); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.TransportStoppedUnexpectedly));
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 检查 CommunicationSessionOwner 场景结束时 <c>owner.GetSnapshot().HasOwnedSession</c> 为假。
    /// <para>Checks that Stop Waits For The Actual Stop Method Even If Stopped Was Signalled Early. The final condition <c>owner.GetSnapshot().HasOwnedSession</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopWaitsForTheActualStopMethodEvenIfStoppedWasSignalledEarly()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
            session.ConfirmStopped(); // Deliberately inconsistent fixture: method itself is still in flight.
            Assert.IsFalse(stop.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(1, session.ActiveStopCalls);
            session.StopGate.Release(); await stop.WaitAsync(Budget);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsFalse(owner.GetSnapshot().HasOwnedSession);
            CollectionAssert.AreEqual(new[] { "open-enter", "open-exit", "stop-enter", "stop-exit", "dispose-enter", "dispose-exit" }, session.Events.ToArray());
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stop Method Returning Without Stopped Does Not Release Or Dispose by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopMethodReturningWithoutStoppedDoesNotReleaseOrDispose()
    {
        var session = new ControlledSessionLifetime(new() { HoldStoppedSignal = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopFinished.WaitAsync(Budget);
            Assert.IsFalse(stop.IsCompleted); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.AreEqual(0, session.DisposeCalls);
            session.ConfirmStopped(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 检查 CommunicationSessionOwner 场景结束时 <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Cancelling One Stop Wait Keeps The Same Underlying Teardown And Does Not Dispose An Open Call. The final condition <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellingOneStopWaitKeepsTheSameUnderlyingTeardownAndDoesNotDisposeAnOpenCall()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true });
        var factory = Factory(session); var owner = Owner(factory, new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            using var cancel = new CancellationTokenSource(); var first = owner.StopAsync(cancel.Token);
            await session.AbortGate.Reached.WaitAsync(Budget);
            cancel.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await first);
            session.ConfirmStopped(); // Cannot override the unfinished Open call.
            Assert.IsFalse(owner.Completion.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.IsTrue(owner.Ready.IsCanceled);
            Assert.AreEqual(0, session.StopCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.AreEqual(1, session.ActiveOpenCalls); Assert.IsTrue(owner.GetSnapshot().StopRequested);
            var second = owner.StopAsync();
            Assert.IsFalse(second.IsCompleted); Assert.AreEqual(1, factory.CreateCalls);
            session.OpenGate.Release(); await second.WaitAsync(Budget);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.AbortCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.AreEqual(0, owner.GetSnapshot().ActiveLifecycleCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>owner.GetSnapshot().Failures.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that ACooperative Open Unwinds On Startup Cancellation And Rolls Back Once by comparing <c>owner.GetSnapshot().Failures.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ACooperativeOpenUnwindsOnStartupCancellationAndRollsBackOnce()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true, HonorOpenCancellation = true });
        var owner = Owner(Factory(session)); using var startup = new CancellationTokenSource();
        try
        {
            await owner.StartAsync(startup.Token); await session.OpenGate.Reached.WaitAsync(Budget);
            startup.Cancel();
            await owner.Completion.WaitAsync(Budget);
            Assert.IsTrue(owner.Ready.IsCanceled);
            Assert.AreEqual(0, session.ActiveOpenCalls); Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that AStill Running Cancellation Callback Must Return Before Session Disposal by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AStillRunningCancellationCallbackMustReturnBeforeSessionDisposal()
    {
        var session = new ControlledSessionLifetime(new() { HoldCancellationCallback = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stopping = owner.StopAsync();
            await session.CancellationGate.Reached.WaitAsync(Budget); await session.StopFinished.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.ActiveCancellationCallbacks); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(stopping.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            session.CancellationGate.Release(); await stopping.WaitAsync(Budget);
            Assert.AreEqual(0, session.ActiveCancellationCallbacks); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.ActiveCancellationCallbacks</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancellation Callback Failure Is Observed Without Skipping Real Resource Cleanup by comparing <c>session.ActiveCancellationCallbacks</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellationCallbackFailureIsObservedWithoutSkippingRealResourceCleanup()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.CancellationCallback }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.CancellationCallbackFailed));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, session.ActiveCancellationCallbacks);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.StopCalls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancelling The Startup Token After Ready Does Not Stop An Online Session by comparing <c>session.StopCalls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellingTheStartupTokenAfterReadyDoesNotStopAnOnlineSession()
    {
        var session = new ControlledSessionLifetime(); var owner = Owner(Factory(session));
        using var startup = new CancellationTokenSource();
        try
        {
            await owner.StartAsync(startup.Token); await owner.Ready.WaitAsync(Budget);
            startup.Cancel();
            Assert.AreEqual(CommunicationSessionState.Online, owner.GetSnapshot().State);
            Assert.IsFalse(owner.GetSnapshot().StopRequested); Assert.AreEqual(0, session.StopCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>owner.GetSnapshot().Failures.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Slow Cold Creation Does Not Use The Opening Deadline Before Open Was Called by comparing <c>owner.GetSnapshot().Failures.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SlowColdCreationDoesNotUseTheOpeningDeadlineBeforeOpenWasCalled()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(10)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(10)).WaitAsync(Budget);
            clock.Advance(TimeSpan.FromSeconds(3));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
            Assert.IsFalse(owner.Ready.IsCompleted); Assert.IsFalse(owner.GetSnapshot().StopRequested);
            release.TrySetResult(); await session.OpenGate.Reached.WaitAsync(Budget);
            session.OpenGate.Release(); await owner.Ready.WaitAsync(Budget);
            Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    /// <summary>
    /// 检查 CommunicationSessionOwner 场景结束时 <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Cold Factory Deadline Is Separate And Cannot Fabricate Completion Of The Original Create. The final condition <c>owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ColdFactoryDeadlineIsSeparateAndCannotFabricateCompletionOfTheOriginalCreate()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(5)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(5)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(5));
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.FactoryTimedOut, error.Failure);
            Assert.IsFalse(owner.Completion.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(1, owner.GetSnapshot().ActiveLifecycleCalls);
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(0, session.AbortCalls);
            release.TrySetResult();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Delayed Timer Dispatch Cannot Turn An Expired Open Into Online Success by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DelayedTimerDispatchCannotTurnAnExpiredOpenIntoOnlineSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(3), TimeSpan.Zero), clock);
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget);
            clock.ElapseWithoutRunningTimers(TimeSpan.FromSeconds(3)); // Exact deadline is not success.
            session.OpenGate.Release();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenTimedOut, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Delayed Timer Dispatch Cannot Start Opening After Cold Creation Exceeded Its Budget by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DelayedTimerDispatchCannotStartOpeningAfterColdCreationExceededItsBudget()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(5)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(5)).WaitAsync(Budget);
            clock.ElapseWithoutRunningTimers(TimeSpan.FromSeconds(6)); release.TrySetResult();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.FactoryTimedOut, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.AbortCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Abort Grace Also Applies To Cancellation Callbacks After Stop And Stopped Have Returned by comparing <c>session.AbortCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AbortGraceAlsoAppliesToCancellationCallbacksAfterStopAndStoppedHaveReturned()
    {
        var session = new ControlledSessionLifetime(new() { HoldCancellationCallback = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(4)), clock);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopFinished.WaitAsync(Budget);
            await session.CancellationGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(4)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(4));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully); Assert.IsFalse(stop.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(1, session.ActiveCancellationCallbacks);
            session.CancellationGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, session.AbortCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 验证 CommunicationSessionOwnerTests 的场景 OpeningFailureRollsBackAndNeverCopiesTheVendorExceptionIntoDiagnostics，核对触发条件和可观察结果。
    /// <para>Checks that opening Failure Rolls Back And Never Copies The Vendor Exception Into Diagnostics.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OpeningFailureRollsBackAndNeverCopiesTheVendorExceptionIntoDiagnostics()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Open });
        var logger = new CapturingLogger(); var owner = Owner(Factory(session), logger: logger);
        try
        {
            await owner.StartAsync();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenFailed, error.Failure);
            Assert.IsFalse(error.ToString().Contains("fixture-sensitive-driver-detail", StringComparison.Ordinal));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            await owner.ResourcesReleased.WaitAsync(Budget);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.AreEqual(CommunicationSessionState.Faulted, owner.GetSnapshot().State);
            Assert.IsFalse(logger.Messages.Any(message => message.Contains("fixture-sensitive-driver-detail", StringComparison.Ordinal)));
            Assert.IsTrue(logger.Messages.Any(message => message.Contains("OpenFailed", StringComparison.Ordinal)));
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 验证 CommunicationSessionOwnerTests 拒绝不符合约束的输入，预期抛出 CommunicationSessionLifecycleException。
    /// <para>Checks that Factory Throw And Null Result Are Observable Failures Without Inventing An Owned Session by requiring CommunicationSessionLifecycleException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 FactoryThrowAndNullResultAreObservableFailuresWithoutInventingAnOwnedSession 所要求的操作。 / The current state prevents completion of factory throw and null result are observable failures without inventing an owned session.</exception>
    [TestMethod]
    public async Task FactoryThrowAndNullResultAreObservableFailuresWithoutInventingAnOwnedSession()
    {
        foreach (var returnsNull in new[] { false, true })
        {
            var factory = new ControlledSessionFactory((_, _) => returnsNull ? null! : throw new InvalidOperationException("fixture-sensitive-driver-detail"));
            var owner = Owner(factory);
            try
            {
                await owner.StartAsync();
                var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
                Assert.AreEqual(CommunicationSessionFailure.FactoryFailed, error.Failure);
                Assert.IsFalse(owner.GetSnapshot().HasOwnedSession);
                Assert.AreEqual(0, owner.GetSnapshot().DisposeAttempts);
                Assert.AreEqual(1, factory.CreateCalls);
                Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            }
            finally
            {
                await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            }
        }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Virtual Open Deadline Requests Abort But Keeps The Original Call And Ownership Until It Really Ends by comparing <c>clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task VirtualOpenDeadlineRequestsAbortButKeepsTheOriginalCallAndOwnershipUntilItReallyEnds()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(2)), clock);
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(3));
            await session.AbortGate.Reached.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenTimedOut, error.Failure);
            Assert.IsTrue(owner.GetSnapshot().HasOwnedSession); Assert.AreEqual(1, session.ActiveOpenCalls);
            Assert.AreEqual(0, session.StopCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted); Assert.IsFalse(owner.Completion.IsCompleted);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, session.AbortCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, clock.PendingTimers);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Virtual Stop Grace Requests Abort Exactly Once Without Returning False Shutdown Success by comparing <c>clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task VirtualStopGraceRequestsAbortExactlyOnceWithoutReturningFalseShutdownSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(4)), clock);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(4)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(4));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, session.DisposeCalls);
            Assert.AreEqual(1, session.ActiveStopCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            session.StopGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.AbortCalls); Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, clock.PendingTimers);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>owner.GetSnapshot().ActiveAbortCalls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that ABroken Blocking Abort Must Also Return Before Disposal Can Begin by comparing <c>owner.GetSnapshot().ActiveAbortCalls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ABrokenBlockingAbortMustAlsoReturnBeforeDisposalCanBegin()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true, HoldAbort = true });
        var owner = Owner(Factory(session), new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget); await session.AbortGate.Reached.WaitAsync(Budget);
            session.StopGate.Release(); await session.StopFinished.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.ActiveAbortCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted); Assert.IsFalse(stop.IsCompleted);
            session.AbortGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, owner.GetSnapshot().ActiveAbortCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Stop And Abort Failures Remain Observable Even When Resources Can Finally Be Released by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopAndAbortFailuresRemainObservableEvenWhenResourcesCanFinallyBeReleased()
    {
        foreach (var fault in new[] { ControlledSessionFaults.Stop, ControlledSessionFaults.Abort })
        {
            var session = new ControlledSessionLifetime(new() { HoldStop = true, Faults = fault });
            var owner = Owner(Factory(session), new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
            try
            {
                await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
                var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
                await session.AbortGate.Reached.WaitAsync(Budget); session.StopGate.Release();
                await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await stop.WaitAsync(Budget));
                Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, session.DisposeCalls);
                Assert.IsTrue(owner.GetSnapshot().Failures.Contains(fault == ControlledSessionFaults.Stop
                    ? CommunicationSessionFailure.StopFailed : CommunicationSessionFailure.AbortFailed));
            }
            finally { await Cleanup(owner, session); }
        }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>owner.GetSnapshot().State</c>，期望结果为 <c>CommunicationSessionState.Faulted</c>。
    /// <para>Checks that Faulted Stopped Signal Is Not Permission To Dispose Unknown Background Resources by comparing <c>owner.GetSnapshot().State</c> with <c>CommunicationSessionState.Faulted</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FaultedStoppedSignalIsNotPermissionToDisposeUnknownBackgroundResources()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.StoppedSignal }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.StoppedSignalFailed, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.ResourcesReleased);
            Assert.AreEqual(0, session.DisposeCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.AreEqual(CommunicationSessionState.Faulted, owner.GetSnapshot().State);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>session.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Disposal Failure Is Not Retried And Does Not Pretend That Ownership Was Released by comparing <c>session.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisposalFailureIsNotRetriedAndDoesNotPretendThatOwnershipWasReleased()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Dispose }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.DisposeFailed, error.Failure);
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.IsTrue(owner.ResourcesReleased.IsFaulted);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 验证 CommunicationSessionOwnerTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Disposal Waits For The Actual Dispose Call And Is Idempotent Across Concurrent Callers by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DisposalWaitsForTheActualDisposeCallAndIsIdempotentAcrossConcurrentCallers()
    {
        var session = new ControlledSessionLifetime(new() { HoldDispose = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var first = owner.DisposeAsync().AsTask(); var second = owner.DisposeAsync().AsTask();
            await session.DisposeGate.Reached.WaitAsync(Budget);
            Assert.AreSame(first, second); Assert.IsFalse(first.IsCompleted);
            Assert.AreEqual(1, session.ActiveDisposeCalls); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            session.DisposeGate.Release(); await first.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.ThrowsExactly<InvalidOperationException>(() => owner.StartAsync());
        }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 验证 CommunicationSessionOwnerTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Stop Before Start And Pre Cancelled Start Never Create ASession by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopBeforeStartAndPreCancelledStartNeverCreateASession()
    {
        var session = new ControlledSessionLifetime(); var factory = Factory(session); var owner = Owner(factory);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        Assert.ThrowsExactly<OperationCanceledException>(() => owner.StartAsync(cancel.Token));
        Assert.AreEqual(0, factory.CreateCalls);
        await owner.StopAsync(); await owner.DisposeAsync();
        Assert.AreEqual(0, factory.CreateCalls); Assert.IsTrue(owner.Ready.IsCanceled);
        Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.ThrowsExactly<InvalidOperationException>(() => owner.StartAsync());
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>factory.CreateCalls</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Independent Owners Have Different Connection Identities And Stopping One Does Not Affect The Other by comparing <c>factory.CreateCalls</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task IndependentOwnersHaveDifferentConnectionIdentitiesAndStoppingOneDoesNotAffectTheOther()
    {
        var sessions = new ConcurrentDictionary<Guid, ControlledSessionLifetime>();
        var factory = new ControlledSessionFactory((_, id) => { var s = new ControlledSessionLifetime(); sessions[id.ConnectionId] = s; return s; });
        var first = Owner(factory); var second = Owner(factory);
        try
        {
            await first.StartAsync(); await second.StartAsync(); await Task.WhenAll(first.Ready, second.Ready).WaitAsync(Budget);
            Assert.AreNotEqual(first.Session.ConnectionId, second.Session.ConnectionId);
            await first.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(1, sessions[first.Session.ConnectionId].DisposeCalls);
            Assert.AreEqual(0, sessions[second.Session.ConnectionId].StopCalls);
            Assert.AreEqual(CommunicationSessionState.Online, second.GetSnapshot().State);
            await second.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(2, factory.CreateCalls);
        }
        finally
        {
            await first.DisposeAsync(); await second.DisposeAsync();
        }
    }

    /// <summary>
    /// 在 CommunicationSessionOwner 场景下核对 <c>snapshot.ActiveLifecycleCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Driver Factory Can Query State From Another Thread Without The Owners State Lock Being Held by comparing <c>snapshot.ActiveLifecycleCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DriverFactoryCanQueryStateFromAnotherThreadWithoutTheOwnersStateLockBeingHeld()
    {
        var session = new ControlledSessionLifetime(); CommunicationSessionOwner? owner = null;
        var factory = new ControlledSessionFactory((_, _) =>
        {
            var snapshot = Task.Run(() => owner!.GetSnapshot()).WaitAsync(Budget).GetAwaiter().GetResult();
            Assert.AreEqual(1, snapshot.ActiveLifecycleCalls);
            return session;
        });
        owner = Owner(factory);
        try { await owner.StartAsync(); await owner.Ready.WaitAsync(Budget); }
        finally { await Cleanup(owner, session); }
    }

    /// <summary>
    /// 检查 CommunicationSessionOwner 场景结束时 <c>owner.GetSnapshot().DiagnosticFailures &gt;= 1</c> 为真。
    /// <para>Checks that Diagnostic Provider Failure Does Not Skip Physical Rollback. The final condition <c>owner.GetSnapshot().DiagnosticFailures &gt;= 1</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DiagnosticProviderFailureDoesNotSkipPhysicalRollback()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Open });
        var owner = Owner(Factory(session), logger: new CapturingLogger { Throw = true });
        try
        {
            await owner.StartAsync();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().DiagnosticFailures >= 1);
        }
        finally { await Cleanup(owner, session); }
    }

    private sealed class CapturingLogger : ILogger<CommunicationSessionOwner>
    {
        /// <summary>
        /// 记录 CapturingLogger 场景中的 Messages，用于核对预期和实际行为。
        /// <para>Captures messages for comparing expected and observed behavior in CapturingLogger.</para>
        /// </summary>
        public ConcurrentQueue<string> Messages { get; } = new();
        /// <summary>
        /// 供 CapturingLogger 在处理 Throw 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for throw in CapturingLogger. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Throw { get; init; }
        /// <summary>
        /// 在 CapturingLogger 中核对 Begin Scope 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the begin scope scenario in CapturingLogger within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="TState">约束 BeginScope 所用的 TState 类型。 / Type used for the TState contract in BeginScope.</typeparam>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <returns>可用时返回 IDisposable，否则为空。 / A IDisposable when available, otherwise null.</returns>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        /// <summary>
        /// 在 CapturingLogger 中核对 Is Enabled 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the is enabled scenario in CapturingLogger within the supplied test conditions.</para>
        /// </summary>
        /// <param name="logLevel">传给 IsEnabled 的 LogLevel 输入。 / LogLevel input to IsEnabled.</param>
        /// <returns>满足 IsEnabled 判定条件时为真。 / True when the is enabled condition holds.</returns>
        public bool IsEnabled(LogLevel logLevel) => true;
        /// <summary>
        /// 在 CapturingLogger 中核对 Log 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the log scenario in CapturingLogger within the supplied test conditions.</para>
        /// </summary>
        /// <typeparam name="TState">约束 Log 所用的 TState 类型。 / Type used for the TState contract in Log.</typeparam>
        /// <param name="logLevel">本次调用的 logLevel 输入，按 LogLevel 约定处理。 / LogLevel input for log level in this operation.</param>
        /// <param name="eventId">用于关联诊断事件的标识，不能依赖本地化消息文本。 / Identifier for correlating diagnostic events independently of localized messages.</param>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <param name="exception">保留原始故障原因，向用户展示或记录前需去除敏感内容。 / Original cause for diagnostics. Redact sensitive data before display or logging.</param>
        /// <param name="formatter">本次调用使用的 formatter 委托，由调用方提供。 / Caller-provided delegate for formatter.</param>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Throw</c>。 / Rejected when a guard holds, including <c>Throw</c>.</exception>
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        { if (Throw) throw new InvalidOperationException("fixture-logger-failure"); Messages.Enqueue(formatter(state, exception)); }
    }
}
