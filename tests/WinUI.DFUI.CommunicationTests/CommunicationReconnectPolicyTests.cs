using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationReconnectPolicyTests
{
    private static CommunicationSessionFault Fault(CommunicationFailureKind kind = CommunicationFailureKind.TransientTransport,
        CommunicationSessionFailure failure = CommunicationSessionFailure.OpenFailed) => new(failure, kind);
    private static CommunicationReconnectPolicy Policy(int retries = 3) => new(new(enabled: true, maximumRetries: retries));

    [TestMethod]
    public void DefaultPolicyIsDisabledAndDoesNotEnumerateEvidence()
    {
        static IEnumerable<CommunicationSessionFault> Unusable() { throw new InvalidOperationException("Disabled policy must not enumerate."); }
        Assert.AreEqual(CommunicationReconnectDecision.Disabled, new CommunicationReconnectPolicy().Evaluate(UnusableDeferred(), 0).Decision);
        static IEnumerable<CommunicationSessionFault> UnusableDeferred() { foreach (var fault in Unusable()) yield return fault; }
    }

    [TestMethod]
    public void EmptyEvidenceIsNotAReasonToReconnect()
    {
        var result = Policy().Evaluate([], 0);
        Assert.AreEqual(CommunicationReconnectDecision.NoFailure, result.Decision); Assert.AreEqual(0, result.RetryNumber); Assert.AreEqual(TimeSpan.Zero, result.Delay);
    }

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

    [TestMethod]
    [DataRow(CommunicationFailureKind.TransientTransport)]
    [DataRow(CommunicationFailureKind.Timeout)]
    public void OnlyExplicitTransientOrTimeoutTransportEvidenceIsEligible(CommunicationFailureKind kind)
    {
        var result = Policy().Evaluate([Fault(kind)], 0);
        Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, result.Decision); Assert.AreEqual(1, result.RetryNumber);
        Assert.AreEqual(TimeSpan.FromMilliseconds(500), result.Delay); Assert.IsNull(result.BlockingFault);
    }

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

    [TestMethod]
    [DataRow(CommunicationSessionFailure.ReadNotSupported)]
    [DataRow(CommunicationSessionFailure.ReadEvidenceInvalid)]
    [DataRow(CommunicationSessionFailure.ReadStreamUnavailable)]
    [DataRow(CommunicationSessionFailure.ReadBudgetUnavailable)]
    public void NonTransportFailuresDoNotRetryEvenWithAnIncorrectTransientLabel(CommunicationSessionFailure failure)
    {
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([Fault(failure: failure)], 0).Decision);
    }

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

    [TestMethod]
    public void RetryCountExcludesInitialAttemptAndIsNeverImplicitlyReset()
    {
        var policy = Policy(3);
        for (var used = 0; used < 3; used++) Assert.AreEqual(used + 1, policy.Evaluate([Fault()], used).RetryNumber);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, policy.Evaluate([Fault()], 3).Decision);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, policy.Evaluate([Fault()], int.MaxValue).Decision);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, Policy(0).Evaluate([Fault()], 0).Decision);
    }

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

    [TestMethod]
    [DataRow(0.0, 750)]
    [DataRow(0.5, 1000)]
    [DataRow(1.0, 1250)]
    public void ExplicitJitterInputMakesPolicyDeterministic(double unit, int milliseconds)
    {
        var policy = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromSeconds(1), maximumDelay: TimeSpan.FromSeconds(2), jitterFraction: 0.25));
        Assert.AreEqual(TimeSpan.FromMilliseconds(milliseconds), policy.Evaluate([Fault()], 0, unit).Delay);
    }

    [TestMethod]
    public void JitterCannotExceedConfiguredCapOrCreateAZeroDelayRetryLoop()
    {
        var cap = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromSeconds(1), maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 1));
        Assert.AreEqual(TimeSpan.FromSeconds(1), cap.Evaluate([Fault()], 0, 1).Delay);
        var floor = new CommunicationReconnectPolicy(new(true, initialDelay: TimeSpan.FromMilliseconds(10), jitterFraction: 1));
        Assert.AreEqual(TimeSpan.FromMilliseconds(10), floor.Evaluate([Fault()], 0, 0).Delay);
    }

    [TestMethod]
    public void InfiniteEvidenceEnumerationIsBoundedAndFailsClosed()
    {
        var count = 0;
        IEnumerable<CommunicationSessionFault> Infinite() { while (true) { count++; yield return Fault(); } }
        Assert.AreEqual(CommunicationReconnectDecision.EvidenceLimitExceeded, Policy().Evaluate(Infinite(), 0).Decision);
        Assert.AreEqual(129, count);
    }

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
