// ============================================================================
// 文件名称 / File Name   : CommunicationReconnectPolicyTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationReconnectPolicy 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationReconnectPolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对断线重连。
//                          Checks connection recovery using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationReconnectPolicy 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationReconnectPolicy.</para>
/// </summary>
[TestClass]
public sealed class CommunicationReconnectPolicyTests
{
    private static CommunicationSessionFault Fault(CommunicationFailureKind kind = CommunicationFailureKind.TransientTransport,
        CommunicationSessionFailure failure = CommunicationSessionFailure.OpenFailed) => new(failure, kind);
    private static CommunicationReconnectPolicy Policy(int retries = 3) => new(new(enabled: true, maximumRetries: retries));

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 DefaultPolicyIsDisabledAndDoesNotEnumerateEvidence，核对触发条件和可观察结果。
    /// <para>Checks that default Policy Is Disabled And Does Not Enumerate Evidence.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">当前状态无法完成 DefaultPolicyIsDisabledAndDoesNotEnumerateEvidence 所要求的操作。 / The current state prevents completion of default policy is disabled and does not enumerate evidence.</exception>
    [TestMethod]
    public void DefaultPolicyIsDisabledAndDoesNotEnumerateEvidence()
    {
        static IEnumerable<CommunicationSessionFault> Unusable() { throw new InvalidOperationException("Disabled policy must not enumerate."); }
        Assert.AreEqual(CommunicationReconnectDecision.Disabled, new CommunicationReconnectPolicy().Evaluate(UnusableDeferred(), 0).Decision);
        static IEnumerable<CommunicationSessionFault> UnusableDeferred() { foreach (var fault in Unusable()) yield return fault; }
    }

    /// <summary>
    /// 在 CommunicationReconnectPolicy 场景下核对 <c>result.Delay</c>，期望结果为 <c>TimeSpan.Zero</c>。
    /// <para>Checks that Empty Evidence Is Not AReason To Reconnect by comparing <c>result.Delay</c> with <c>TimeSpan.Zero</c>.</para>
    /// </summary>
    [TestMethod]
    public void EmptyEvidenceIsNotAReasonToReconnect()
    {
        var result = Policy().Evaluate([], 0);
        Assert.AreEqual(CommunicationReconnectDecision.NoFailure, result.Decision); Assert.AreEqual(0, result.RetryNumber); Assert.AreEqual(TimeSpan.Zero, result.Delay);
    }

    /// <summary>
    /// 在 CommunicationReconnectPolicy 场景下核对 <c>result.RetryNumber</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Permanent And Unknown Categories Never Become Retry Eligible by comparing <c>result.RetryNumber</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="kind">传给 AreEqual 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to AreEqual.</param>
    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown)]
    [DataRow(CommunicationFailureKind.AuthenticationDenied)]
    [DataRow(CommunicationFailureKind.AuthorizationDenied)]
    [DataRow(CommunicationFailureKind.LicenseDenied)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration)]
    [DataRow(CommunicationFailureKind.UnsupportedOperation)]
    [DataRow(CommunicationFailureKind.ProtocolViolation)]
    [DataRow(CommunicationFailureKind.ResourceFailure)]
    public void PermanentAndUnknownCategoriesNeverBecomeRetryEligible(CommunicationFailureKind kind)
    {
        var result = Policy().Evaluate([Fault(kind)], 0);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, result.Decision); Assert.AreEqual(kind, result.BlockingFault!.Kind);
        Assert.AreEqual(TimeSpan.Zero, result.Delay); Assert.AreEqual(0, result.RetryNumber);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 OnlyExplicitTransientOrTimeoutTransportEvidenceIsEligible，核对触发条件和可观察结果。
    /// <para>Checks that only Explicit Transient Or Timeout Transport Evidence Is Eligible.</para>
    /// </summary>
    /// <param name="kind">传给 Fault 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to Fault.</param>
    [TestMethod]
    [DataRow(CommunicationFailureKind.TransientTransport)]
    [DataRow(CommunicationFailureKind.Timeout)]
    public void OnlyExplicitTransientOrTimeoutTransportEvidenceIsEligible(CommunicationFailureKind kind)
    {
        var result = Policy().Evaluate([Fault(kind)], 0);
        Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, result.Decision); Assert.AreEqual(1, result.RetryNumber);
        Assert.AreEqual(TimeSpan.FromMilliseconds(500), result.Delay); Assert.IsNull(result.BlockingFault);
    }

    /// <summary>
    /// 在 CommunicationReconnectPolicy 场景下核对 <c>result.BlockingFault!.Failure</c>，期望结果为 <c>failure</c>。
    /// <para>Checks that Unsafe Lifecycle Phase Cannot Be Made Retryable By ATransient Label by comparing <c>result.BlockingFault!.Failure</c> with <c>failure</c>.</para>
    /// </summary>
    /// <param name="failure">传给 AreEqual 的 CommunicationSessionFailure 输入。 / CommunicationSessionFailure input to AreEqual.</param>
    [TestMethod]
    [DataRow(CommunicationSessionFailure.StopFailed)]
    [DataRow(CommunicationSessionFailure.StoppedSignalFailed)]
    [DataRow(CommunicationSessionFailure.DisposeFailed)]
    [DataRow(CommunicationSessionFailure.AbortFailed)]
    [DataRow(CommunicationSessionFailure.CancellationCallbackFailed)]
    [DataRow(CommunicationSessionFailure.ControlFailed)]
    [DataRow(CommunicationSessionFailure.CommandDrainFailed)]
    [DataRow(CommunicationSessionFailure.ReadDrainFailed)]
    [DataRow(CommunicationSessionFailure.ReadCancellationCallbackFailed)]
    public void UnsafeLifecyclePhaseCannotBeMadeRetryableByATransientLabel(CommunicationSessionFailure failure)
    {
        var result = Policy().Evaluate([Fault(failure: failure)], 0);
        Assert.AreEqual(CommunicationReconnectDecision.UnsafeLifecycle, result.Decision); Assert.AreEqual(failure, result.BlockingFault!.Failure);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 NonTransportFailuresDoNotRetryEvenWithAnIncorrectTransientLabel，核对触发条件和可观察结果。
    /// <para>Checks that non Transport Failures Do Not Retry Even With An Incorrect Transient Label.</para>
    /// </summary>
    /// <param name="failure">传给 Fault 的 CommunicationSessionFailure 输入。 / CommunicationSessionFailure input to Fault.</param>
    [TestMethod]
    [DataRow(CommunicationSessionFailure.ReadNotSupported)]
    [DataRow(CommunicationSessionFailure.ReadEvidenceInvalid)]
    [DataRow(CommunicationSessionFailure.ReadStreamUnavailable)]
    [DataRow(CommunicationSessionFailure.ReadBudgetUnavailable)]
    public void NonTransportFailuresDoNotRetryEvenWithAnIncorrectTransientLabel(CommunicationSessionFailure failure)
    {
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([Fault(failure: failure)], 0).Decision);
    }

    /// <summary>
    /// 在 CommunicationReconnectPolicy 场景下核对 <c>result.BlockingFault</c>，期望结果为 <c>denied</c>。
    /// <para>Checks that Late Permanent Evidence Dominates Timeout Regardless Of Order by comparing <c>result.BlockingFault</c> with <c>denied</c>.</para>
    /// </summary>
    [TestMethod]
    public void LatePermanentEvidenceDominatesTimeoutRegardlessOfOrder()
    {
        var timeout = Fault(CommunicationFailureKind.Timeout, CommunicationSessionFailure.ReadTimedOut);
        var denied = Fault(CommunicationFailureKind.LicenseDenied, CommunicationSessionFailure.ReadFailed);
        foreach (var faults in new[] { new[] { timeout, denied }, new[] { denied, timeout } })
        {
            var result = Policy().Evaluate(faults, 0);
            Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, result.Decision); Assert.AreEqual(denied, result.BlockingFault);
        }
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 RetryCountExcludesInitialAttemptAndIsNeverImplicitlyReset，核对触发条件和可观察结果。
    /// <para>Checks that retry Count Excludes Initial Attempt And Is Never Implicitly Reset.</para>
    /// </summary>
    [TestMethod]
    public void RetryCountExcludesInitialAttemptAndIsNeverImplicitlyReset()
    {
        var policy = Policy(3);
        for (var used = 0; used < 3; used++) Assert.AreEqual(used + 1, policy.Evaluate([Fault()], used).RetryNumber);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, policy.Evaluate([Fault()], 3).Decision);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, policy.Evaluate([Fault()], int.MaxValue).Decision);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, Policy(0).Evaluate([Fault()], 0).Decision);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 ExponentialBackoffCapsWithoutOverflowAtMaximumRetryCount，核对触发条件和可观察结果。
    /// <para>Checks that exponential Backoff Caps Without Overflow At Maximum Retry Count.</para>
    /// </summary>
    [TestMethod]
    public void ExponentialBackoffCapsWithoutOverflowAtMaximumRetryCount()
    {
        var policy = new CommunicationReconnectPolicy(new(true, 32, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2), 0));
        for (var used = 0; used < 32; used++)
        {
            var result = policy.Evaluate([Fault()], used);
            Assert.AreEqual(TimeSpan.FromMilliseconds(used == 0 ? 500 : used == 1 ? 1000 : 2000), result.Delay);
        }
        var hard = new CommunicationReconnectPolicy(new(true, 32, TimeSpan.FromMilliseconds(10), TimeSpan.FromMinutes(5), 1));
        Assert.AreEqual(TimeSpan.FromMinutes(5), hard.Evaluate([Fault()], 31, 1).Delay);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 ExplicitJitterInputMakesPolicyDeterministic，核对触发条件和可观察结果。
    /// <para>Checks that explicit Jitter Input Makes Policy Deterministic.</para>
    /// </summary>
    /// <param name="unit">传给 ExplicitJitterInputMakesPolicyDeterministic 的 double 输入。 / double input to ExplicitJitterInputMakesPolicyDeterministic.</param>
    /// <param name="milliseconds">传给 FromMilliseconds 的 int 输入。 / int input to FromMilliseconds.</param>
    [TestMethod]
    [DataRow(0.0, 750)]
    [DataRow(0.5, 1000)]
    [DataRow(1.0, 1250)]
    public void ExplicitJitterInputMakesPolicyDeterministic(double unit, int milliseconds)
    {
        var policy = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromSeconds(1), maximumDelay: TimeSpan.FromSeconds(2), jitterFraction: 0.25));
        Assert.AreEqual(TimeSpan.FromMilliseconds(milliseconds), policy.Evaluate([Fault()], 0, unit).Delay);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 的场景 JitterCannotExceedConfiguredCapOrCreateAZeroDelayRetryLoop，核对触发条件和可观察结果。
    /// <para>Checks that jitter Cannot Exceed Configured Cap Or Create AZero Delay Retry Loop.</para>
    /// </summary>
    [TestMethod]
    public void JitterCannotExceedConfiguredCapOrCreateAZeroDelayRetryLoop()
    {
        var cap = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromSeconds(1), maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 1));
        Assert.AreEqual(TimeSpan.FromSeconds(1), cap.Evaluate([Fault()], 0, 1).Delay);
        var floor = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromMilliseconds(10), jitterFraction: 1));
        Assert.AreEqual(TimeSpan.FromMilliseconds(10), floor.Evaluate([Fault()], 0, 0).Delay);
    }

    /// <summary>
    /// 在 CommunicationReconnectPolicy 场景下核对 <c>count</c>，期望结果为 <c>129</c>。
    /// <para>Checks that Infinite Evidence Enumeration Is Bounded And Fails Closed by comparing <c>count</c> with <c>129</c>.</para>
    /// </summary>
    [TestMethod]
    public void InfiniteEvidenceEnumerationIsBoundedAndFailsClosed()
    {
        var count = 0;
        IEnumerable<CommunicationSessionFault> Infinite() { while (true) { count++; yield return Fault(); } }
        Assert.AreEqual(CommunicationReconnectDecision.EvidenceLimitExceeded, Policy().Evaluate(Infinite(), 0).Decision);
        Assert.AreEqual(129, count);
    }

    /// <summary>
    /// 验证 CommunicationReconnectPolicyTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Retry Options And Inputs Reject Invalid Counts Durations And Non Finite Jitter by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void RetryOptionsAndInputsRejectInvalidCountsDurationsAndNonFiniteJitter()
    {
        foreach (var count in new[] { -1, 33 }) Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReconnectOptions(maximumRetries: count));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReconnectOptions(initialDelay: TimeSpan.Zero));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReconnectOptions(maximumDelay: TimeSpan.FromMinutes(6)));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReconnectOptions(initialDelay: TimeSpan.FromSeconds(2), maximumDelay: TimeSpan.FromSeconds(1)));
        foreach (var jitter in new[] { double.NaN, double.PositiveInfinity, -0.1, 1.1 })
        {
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationReconnectOptions(jitterFraction: jitter));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Policy().Evaluate([Fault()], 0, jitter));
        }
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Policy().Evaluate([Fault()], -1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Fault((CommunicationFailureKind)99));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => Fault(failure: (CommunicationSessionFailure)99));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationTransportException((CommunicationFailureKind)99));
    }
}
