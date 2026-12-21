// ============================================================================
// 文件名称 / File Name   : CommunicationFailureClassificationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationFailureClassification 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationFailureClassification.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 将 CommunicationTests 的实际输出与场景预期比对。
//                          Compare the observed CommunicationTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationFailureClassification 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationFailureClassification.</para>
/// </summary>
[TestClass]
public sealed class CommunicationFailureClassificationTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

    /// <summary>
    /// 在 CommunicationFailureClassification 场景下核对 <c>h.Driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Explicit Open Marker Preserves Kind Without Copying Sdk Data by comparing <c>h.Driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <param name="kind">传给 AreEqual 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown)]
    [DataRow(CommunicationFailureKind.TransientTransport)]
    [DataRow(CommunicationFailureKind.Timeout)]
    [DataRow(CommunicationFailureKind.AuthenticationDenied)]
    [DataRow(CommunicationFailureKind.AuthorizationDenied)]
    [DataRow(CommunicationFailureKind.LicenseDenied)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration)]
    [DataRow(CommunicationFailureKind.UnsupportedOperation)]
    [DataRow(CommunicationFailureKind.ProtocolViolation)]
    [DataRow(CommunicationFailureKind.ResourceFailure)]
    public async Task ExplicitOpenMarkerPreservesKindWithoutCopyingSdkData(CommunicationFailureKind kind)
    {
        var marker = new CommunicationTransportException(kind); marker.Data["endpoint"] = "fixture-secret";
        await using var h = new Harness("open", marker); await h.Owner.StartAsync();
        var ready = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Ready.WaitAsync(Deadline));
        await h.FinishFailure(); var snapshot = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationSessionFailure.OpenFailed, ready.Failure); Assert.AreEqual(kind, ready.Kind);
        Assert.AreEqual(kind, snapshot.Faults.Single().Kind); Assert.AreEqual(CommunicationSessionFailure.OpenFailed, await h.Owner.FailureObserved);
        Assert.IsNull(ready.InnerException); Assert.AreEqual(0, ready.Data.Count);
        Assert.IsFalse(ready.ToString().Contains("fixture-secret")); Assert.IsFalse(JsonSerializer.Serialize(snapshot).Contains("fixture-secret"));
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 GenericErrorTextIsNeverUsedToGuessTransportOrLicenseCategory，核对触发条件和可观察结果。
    /// <para>Checks that generic Error Text Is Never Used To Guess Transport Or License Category.</para>
    /// </summary>
    /// <param name="phase">传给 Harness 的 string 输入。 / string input to Harness.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow("factory")]
    [DataRow("open")]
    [DataRow("read")]
    public async Task GenericErrorTextIsNeverUsedToGuessTransportOrLicenseCategory(string phase)
    {
        await using var h = new Harness(phase, new InvalidOperationException("fixture-secret transient network license denied", new Exception("fixture-secret")));
        await h.Owner.StartAsync();
        if (phase == "read") { await h.Owner.Ready.WaitAsync(Deadline); await h.Driver.ReadGate.Reached.WaitAsync(Deadline); h.Driver.ReadGate.Release(); }
        await h.FinishFailure(); var snapshot = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationFailureKind.Unknown, snapshot.Faults.Single().Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(snapshot.Faults, 0).Decision);
        Assert.IsFalse(JsonSerializer.Serialize(snapshot).Contains("fixture-secret"));
    }

    /// <summary>
    /// 在 CommunicationFailureClassification 场景下核对 <c>h.Driver.Lifetime.OpenCalls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Explicit Factory Failure Is Preserved But Cannot Start Another Factory By Itself by comparing <c>h.Driver.Lifetime.OpenCalls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitFactoryFailureIsPreservedButCannotStartAnotherFactoryByItself()
    {
        await using var h = new Harness("factory", new CommunicationTransportException(CommunicationFailureKind.TransientTransport));
        await h.Owner.StartAsync(); await h.FinishFailure();
        Assert.AreEqual(CommunicationSessionFailure.FactoryFailed, h.Owner.GetSnapshot().Faults.Single().Failure);
        Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
        h.Clock.Advance(TimeSpan.FromHours(1)); Assert.AreEqual(1, h.Factory.CreateCalls); Assert.AreEqual(0, h.Driver.Lifetime.OpenCalls);
    }

    /// <summary>
    /// 在 CommunicationFailureClassification 场景下核对 <c>h.Owner.GetSnapshot().Faults.Single().Kind</c>，期望结果为 <c>CommunicationFailureKind.AuthenticationDenied</c>。
    /// <para>Checks that Explicit Read Marker Reaches Final Snapshot And Completion Exception by comparing <c>h.Owner.GetSnapshot().Faults.Single().Kind</c> with <c>CommunicationFailureKind.AuthenticationDenied</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitReadMarkerReachesFinalSnapshotAndCompletionException()
    {
        await using var h = new Harness("read", new CommunicationTransportException(CommunicationFailureKind.AuthenticationDenied));
        await h.StartReading(); h.Driver.ReadGate.Release();
        var error = await h.FinishFailure(); Assert.AreEqual(CommunicationFailureKind.AuthenticationDenied, error.Kind);
        Assert.AreEqual(CommunicationSessionFailure.ReadFailed, error.Failure);
        Assert.AreEqual(CommunicationFailureKind.AuthenticationDenied, h.Owner.GetSnapshot().Faults.Single().Kind);
    }

    /// <summary>
    /// 检查 CommunicationFailureClassification 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Late License Failure After Timeout Cannot Be Hidden And Make Retry Eligible. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LateLicenseFailureAfterTimeoutCannotBeHiddenAndMakeRetryEligible()
    {
        await using var h = new Harness("read", new CommunicationTransportException(CommunicationFailureKind.LicenseDenied)); await h.StartReading();
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        var before = h.Owner.GetSnapshot(); Assert.AreEqual(CommunicationFailureKind.Timeout, before.Faults.Single().Kind);
        Assert.IsFalse(h.Owner.ResourcesReleased.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        h.Driver.ReadGate.Release(); var error = await h.FinishFailure(); var after = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationFailureKind.Timeout, error.Kind); // First error is historical, not the entire retry decision.
        Assert.AreEqual(1, before.Faults.Count); Assert.AreEqual(2, after.Faults.Count);
        Assert.AreEqual(CommunicationFailureKind.LicenseDenied, after.Faults[1].Kind);
        var plan = Policy().Evaluate(after.Faults, 0);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, plan.Decision); Assert.AreEqual(CommunicationFailureKind.LicenseDenied, plan.BlockingFault!.Kind);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<CommunicationSessionFault>)after.Faults).Clear());
        Assert.AreEqual(1, h.Factory.CreateCalls); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 UnexpectedLateReadExceptionDuringRequestedStopStillRemainsFailureEvidence，核对触发条件和可观察结果。
    /// <para>Checks that unexpected Late Read Exception During Requested Stop Still Remains Failure Evidence.</para>
    /// </summary>
    /// <param name="errorKind">传给 UnexpectedLateReadExceptionDuringRequestedStopStillRemainsFailureEvidence 的 int 输入。 / int input to UnexpectedLateReadExceptionDuringRequestedStopStillRemainsFailureEvidence.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task UnexpectedLateReadExceptionDuringRequestedStopStillRemainsFailureEvidence(int errorKind)
    {
        Exception failure = errorKind == 0 ? new InvalidOperationException("fixture-secret") :
            errorKind == 1 ? new OperationCanceledException() : new OperationCanceledException(new CancellationToken(true));
        await using var h = new Harness("read", failure); await h.StartReading();
        var stop = h.Owner.StopAsync(); h.Driver.ReadGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationFailureKind.Unknown, error.Kind); Assert.AreEqual(CommunicationSessionFailure.ReadFailed, error.Failure);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 UnrelatedCancellationAfterReadTimeoutBlocksRetry，核对触发条件和可观察结果。
    /// <para>Checks that unrelated Cancellation After Read Timeout Blocks Retry.</para>
    /// </summary>
    /// <param name="foreignToken">传给 Harness 的 bool 输入。 / bool input to Harness.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnrelatedCancellationAfterReadTimeoutBlocksRetry(bool foreignToken)
    {
        await using var h = new Harness("read", foreignToken ? new OperationCanceledException(new CancellationToken(true)) : new OperationCanceledException());
        await h.StartReading(); await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        h.Driver.ReadGate.Release(); await h.FinishFailure();
        Assert.AreEqual(2, h.Owner.GetSnapshot().Faults.Count);
        Assert.AreEqual(CommunicationFailureKind.Unknown, h.Owner.GetSnapshot().Faults[1].Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 UnrelatedOpenCancellationDuringStopIsNotSilentlyDiscarded，核对触发条件和可观察结果。
    /// <para>Checks that unrelated Open Cancellation During Stop Is Not Silently Discarded.</para>
    /// </summary>
    /// <param name="foreignToken">传给 Harness 的 bool 输入。 / bool input to Harness.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnrelatedOpenCancellationDuringStopIsNotSilentlyDiscarded(bool foreignToken)
    {
        await using var h = new Harness("open", foreignToken ? new OperationCanceledException(new CancellationToken(true)) : new OperationCanceledException(), holdOpen: true);
        await h.Owner.StartAsync(); await h.Driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        var stop = h.Owner.StopAsync(); h.Driver.Lifetime.OpenGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationSessionFailure.OpenFailed, error.Failure); Assert.AreEqual(CommunicationFailureKind.Unknown, error.Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    /// <summary>
    /// 检查 CommunicationFailureClassification 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Expected Open Cancellation With Exact Owner Token Does Not Create AFault. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExpectedOpenCancellationWithExactOwnerTokenDoesNotCreateAFault()
    {
        await using var h = new Harness("open", holdOpen: true, honorOpenCancellation: true);
        await h.Owner.StartAsync(); await h.Driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Owner.GetSnapshot().Faults.Count); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 检查 CommunicationFailureClassification 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Read Timeout With Exact Token Cancellation Preserves Only Its Timeout Evidence. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ReadTimeoutWithExactTokenCancellationPreservesOnlyItsTimeoutEvidence()
    {
        await using var h = new Harness("read", honorCancellation: true); await h.StartReading();
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.Timeout, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, Policy().Evaluate([fault], 0).Decision);
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 检查 CommunicationFailureClassification 场景结束时 <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Expected Read Cancellation During Stop Does Not Create AFault. The final condition <c>h.Owner.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExpectedReadCancellationDuringStopDoesNotCreateAFault()
    {
        await using var h = new Harness("read", honorCancellation: true); await h.StartReading(); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Owner.GetSnapshot().Faults.Count); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 InvalidReadEvidenceHasExplicitProtocolViolationCategory，核对触发条件和可观察结果。
    /// <para>Checks that invalid Read Evidence Has Explicit Protocol Violation Category.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task InvalidReadEvidenceHasExplicitProtocolViolationCategory()
    {
        await using var h = new Harness("read", invalidValue: true); await h.StartReading(); h.Driver.ReadGate.Release(); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.ProtocolViolation, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([fault], 0).Decision);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 的场景 UnexplainedStoppedSignalRemainsUnknownInsteadOfGuessingNetworkFailure，核对触发条件和可观察结果。
    /// <para>Checks that unexplained Stopped Signal Remains Unknown Instead Of Guessing Network Failure.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnexplainedStoppedSignalRemainsUnknownInsteadOfGuessingNetworkFailure()
    {
        await using var h = new Harness("none"); await h.Owner.StartAsync(); await h.Owner.Ready.WaitAsync(Deadline);
        h.Driver.Lifetime.ConfirmStopped(); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.TransportStoppedUnexpectedly, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.Unknown, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([fault], 0).Decision);
    }

    /// <summary>
    /// 在 CommunicationFailureClassification 场景下核对 <c>h.Driver.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Transient Label Cannot Make Failed Disposal Or Unknown Release Safe For Retry by comparing <c>h.Driver.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TransientLabelCannotMakeFailedDisposalOrUnknownReleaseSafeForRetry()
    {
        await using var h = new Harness("open", new CommunicationTransportException(CommunicationFailureKind.TransientTransport), failDispose: true);
        await h.Owner.StartAsync(); await h.FinishFailure();
        Assert.IsFalse(h.Owner.ResourcesReleased.IsCompletedSuccessfully); Assert.IsTrue(h.Owner.GetSnapshot().HasOwnedSession);
        Assert.AreEqual(CommunicationReconnectDecision.UnsafeLifecycle, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
        Assert.AreEqual(1, h.Factory.CreateCalls); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
    }

    /// <summary>
    /// 验证 CommunicationFailureClassificationTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Runtime Known Fault Kinds Remain Compatible With Existing Lifecycle Constructor by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void RuntimeKnownFaultKindsRemainCompatibleWithExistingLifecycleConstructor()
    {
        Assert.AreEqual(CommunicationFailureKind.Timeout, new CommunicationSessionLifecycleException(CommunicationSessionFailure.OpenTimedOut).Kind);
        Assert.AreEqual(CommunicationFailureKind.Timeout, new CommunicationSessionLifecycleException(CommunicationSessionFailure.FactoryTimedOut).Kind);
        Assert.AreEqual(CommunicationFailureKind.UnsupportedOperation, new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadNotSupported).Kind);
        Assert.AreEqual(CommunicationFailureKind.ResourceFailure, new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadBudgetUnavailable).Kind);
        Assert.AreEqual(CommunicationFailureKind.Unknown, new CommunicationSessionLifecycleException(CommunicationSessionFailure.OpenFailed).Kind);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSessionLifecycleException((CommunicationSessionFailure)99));
    }

    private static CommunicationReconnectPolicy Policy() => new(new(enabled: true));
    private sealed class Harness : IAsyncDisposable
    {
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（phase, error, honorCancellation, invalidValue）。
        /// <para>Initializes Harness with the supplied phase, error, honorCancellation, invalidValue context.</para>
        /// </summary>
        /// <param name="phase">传给 Harness 的 string 输入。 / string input to Harness.</param>
        /// <param name="error">传给 Harness 的 Exception? 输入。省略时为 <c>null</c>。 / Exception? input to Harness. Defaults to <c>null</c>.</param>
        /// <param name="honorCancellation">传给 Harness 的 bool 输入。省略时为 <c>false</c>。 / bool input to Harness. Defaults to <c>false</c>.</param>
        /// <param name="invalidValue">本次调用的 invalidValue 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for invalid value in this operation. Defaults to <c>false</c>.</param>
        /// <param name="failDispose">本次调用的 failDispose 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for fail dispose in this operation. Defaults to <c>false</c>.</param>
        /// <param name="holdOpen">本次调用的 holdOpen 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for hold open in this operation. Defaults to <c>false</c>.</param>
        /// <param name="honorOpenCancellation">本次调用的 honorOpenCancellation 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for honor open cancellation in this operation. Defaults to <c>false</c>.</param>
        public Harness(string phase, Exception? error = null, bool honorCancellation = false, bool invalidValue = false, bool failDispose = false,
            bool holdOpen = false, bool honorOpenCancellation = false)
        {
            Driver = new(phase == "open" ? error : null, phase == "read" ? error : null, honorCancellation, invalidValue, failDispose, holdOpen, honorOpenCancellation);
            Factory = new((_, _) => phase == "factory" ? throw error! : Driver);
            var identity = new CommunicationSessionId("D", 1, Guid.NewGuid());
            Owner = new(Factory, new("D", "Fixture", "fixture"), identity,
                new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1)), Clock, null, null,
                phase == "read" ? new(new([new CommunicationReadPoint("P", "A", CommunicationValueKind.Int64)]), Budget, Hub, new(readTimeout: ReadTimeout)) : null);
        }
        /// <summary>
        /// 记录 Harness 场景中的 Clock，用于核对预期和实际行为。
        /// <para>Captures clock for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ManualCommunicationTimeProvider Clock { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Hub，用于核对预期和实际行为。
        /// <para>Captures hub for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public CommunicationSampleHub Hub { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Budget，用于核对预期和实际行为。
        /// <para>Captures budget for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public CommunicationIoBudget Budget { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Factory，用于核对预期和实际行为。
        /// <para>Captures factory for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ControlledSessionFactory Factory { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Driver，用于核对预期和实际行为。
        /// <para>Captures driver for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Driver Driver { get; }
        /// <summary>
        /// 当前连接代次的会话快照，尚未建立或已移除时可为空。
        /// <para>Snapshot of the current session generation, absent before creation or after removal.</para>
        /// </summary>
        public CommunicationSessionOwner Owner { get; }
        /// <summary>
        /// 在 Harness 中核对 Start Reading 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start reading scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task StartReading() { await Owner.StartAsync(); await Owner.Ready.WaitAsync(Deadline); await Driver.ReadGate.Reached.WaitAsync(Deadline); }
        /// <summary>
        /// 在 Harness 中核对 Finish Failure 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the finish failure scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>异步完成后提供 FinishFailure 的处理结果。 / Await for the result of finish failure.</returns>
        public Task<CommunicationSessionLifecycleException> FinishFailure() => Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => Owner.Completion.WaitAsync(Deadline));
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync()
        {
            var stop = Owner.StopAsync(); Driver.ReadGate.Release(); Driver.Lifetime.OpenGate.Release();
            try { await stop.WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            try { await Owner.DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            await Hub.DisposeAsync(); await Budget.DisposeAsync();
        }
    }
    private sealed class Driver(Exception? openError, Exception? readError, bool honorCancellation, bool invalidValue, bool failDispose, bool holdOpen, bool honorOpenCancellation)
        : ICommunicationSessionLifetime, ICommunicationReadExecutor
    {
        /// <summary>
        /// 记录 Driver 场景中的 Lifetime，用于核对预期和实际行为。
        /// <para>Captures lifetime for comparing expected and observed behavior in Driver.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime { get; } = new(new() { HoldOpen = holdOpen, HonorOpenCancellation = honorOpenCancellation,
            Faults = failDispose ? ControlledSessionFaults.Dispose : ControlledSessionFaults.None });
        /// <summary>
        /// 记录 Driver 场景中的 ReadGate，用于核对预期和实际行为。
        /// <para>Captures read gate for comparing expected and observed behavior in Driver.</para>
        /// </summary>
        public Gate ReadGate { get; } = new();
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
        public async Task OpenAsync(CancellationToken token)
        { await Lifetime.OpenAsync(token); if (openError is not null) throw openError; }
        /// <inheritdoc />
        /// <remarks>
        /// 在 Driver 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in Driver within the supplied test conditions.</para>
        /// </remarks>
        public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken token)
        {
            await ReadGate.WaitAsync(honorCancellation ? token : CancellationToken.None); if (readError is not null) throw readError;
            return new(session, [new(session, "P", 0, CommunicationQuality.Good,
                invalidValue ? CommunicationValue.FromBoolean(true) : CommunicationValue.FromInt64(1), DateTimeOffset.UnixEpoch)]);
        }
        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken token) => Lifetime.StopAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Lifetime.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();
    }
    private sealed class Gate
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
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitAsync(CancellationToken token) { _reached.TrySetResult(); return _release.Task.WaitAsync(token); }
    }
}
