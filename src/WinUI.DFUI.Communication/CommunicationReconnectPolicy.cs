using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public sealed class CommunicationReconnectOptions
{
    public CommunicationReconnectOptions(bool enabled = false, int maximumRetries = 3,
        TimeSpan? initialDelay = null, TimeSpan? maximumDelay = null, double jitterFraction = 0.2)
    {
        InitialDelay = initialDelay ?? TimeSpan.FromMilliseconds(500); MaximumDelay = maximumDelay ?? TimeSpan.FromSeconds(30);
        if (maximumRetries is < 0 or > 32) throw new ArgumentOutOfRangeException(nameof(maximumRetries));
        if (InitialDelay < TimeSpan.FromMilliseconds(10) || InitialDelay > TimeSpan.FromMinutes(5)) throw new ArgumentOutOfRangeException(nameof(initialDelay));
        if (MaximumDelay < InitialDelay || MaximumDelay > TimeSpan.FromMinutes(5)) throw new ArgumentOutOfRangeException(nameof(maximumDelay));
        if (!double.IsFinite(jitterFraction) || jitterFraction is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(jitterFraction));
        Enabled = enabled; MaximumRetries = maximumRetries; JitterFraction = jitterFraction;
    }
    public bool Enabled { get; }
    /// <summary>Retries after the initial attempt, never an implicit reset when a connection opens.</summary>
    public int MaximumRetries { get; }
    public TimeSpan InitialDelay { get; }
    public TimeSpan MaximumDelay { get; }
    public double JitterFraction { get; }
}

public enum CommunicationReconnectDecision { Disabled, NoFailure, NotRetryable, UnsafeLifecycle, EvidenceLimitExceeded, RetryLimitReached, RetryEligible }
public sealed record CommunicationReconnectPlan(CommunicationReconnectDecision Decision, int RetryNumber,
    TimeSpan Delay, CommunicationSessionFault? BlockingFault);

/// <summary>
/// Pure bounded retry eligibility/backoff calculation, NOT a reconnect loop or release proof.
/// It starts no task/timer/connection and transfers no command. Supervisor invokes it only after
/// actual owner Completion, ResourcesReleased and factory-scope/lease cleanup for a retry. Earlier
/// evaluation may only reject a terminal fault. Configured through Options.Reconnect; disabled by default.
/// </summary>
public sealed class CommunicationReconnectPolicy(CommunicationReconnectOptions? options = null)
{
    public CommunicationReconnectOptions Options { get; } = options ?? new();

    public CommunicationReconnectPlan Evaluate(IEnumerable<CommunicationSessionFault> faults, int retriesUsed, double jitterUnit = 0.5)
    {
        ArgumentNullException.ThrowIfNull(faults);
        if (retriesUsed < 0) throw new ArgumentOutOfRangeException(nameof(retriesUsed));
        if (!double.IsFinite(jitterUnit) || jitterUnit is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(jitterUnit));
        if (!Options.Enabled) return Stop(CommunicationReconnectDecision.Disabled);
        CommunicationSessionFault? blocking = null, unsafeFault = null;
        var count = 0;
        // Inspect all bounded evidence: a late permanent error must dominate an earlier timeout.
        foreach (var fault in faults)
        {
            if (++count > 128) return Stop(CommunicationReconnectDecision.EvidenceLimitExceeded);
            ArgumentNullException.ThrowIfNull(fault);
            if (IsUnsafeLifecycle(fault)) unsafeFault ??= fault;
            if (fault.Failure is not (CommunicationSessionFailure.FactoryFailed or CommunicationSessionFailure.FactoryTimedOut or
                CommunicationSessionFailure.OpenFailed or CommunicationSessionFailure.OpenTimedOut or
                CommunicationSessionFailure.ReadFailed or CommunicationSessionFailure.ReadTimedOut or
                CommunicationSessionFailure.TransportStoppedUnexpectedly or CommunicationSessionFailure.TransportReportedFailure)) blocking ??= fault;
            if (fault.Kind is not (CommunicationFailureKind.TransientTransport or CommunicationFailureKind.Timeout)) blocking ??= fault;
        }
        if (count == 0) return Stop(CommunicationReconnectDecision.NoFailure);
        if (unsafeFault is not null) return Stop(CommunicationReconnectDecision.UnsafeLifecycle, unsafeFault);
        if (blocking is not null) return Stop(CommunicationReconnectDecision.NotRetryable, blocking);
        if (retriesUsed >= Options.MaximumRetries) return Stop(CommunicationReconnectDecision.RetryLimitReached);
        var ticks = Options.InitialDelay.Ticks;
        for (var i = 0; i < retriesUsed && ticks < Options.MaximumDelay.Ticks; i++)
            ticks = ticks > Options.MaximumDelay.Ticks / 2 ? Options.MaximumDelay.Ticks : ticks * 2;
        var factor = 1 - Options.JitterFraction + 2 * Options.JitterFraction * jitterUnit;
        var jittered = (long)Math.Clamp(ticks * factor, TimeSpan.FromMilliseconds(10).Ticks, Options.MaximumDelay.Ticks);
        return new(CommunicationReconnectDecision.RetryEligible, retriesUsed + 1, TimeSpan.FromTicks(jittered), null);
    }

    private static CommunicationReconnectPlan Stop(CommunicationReconnectDecision decision, CommunicationSessionFault? fault = null)
        => new(decision, 0, TimeSpan.Zero, fault);

    internal static bool IsUnsafeLifecycle(CommunicationSessionFault fault) => fault.Failure is
        CommunicationSessionFailure.StopFailed or CommunicationSessionFailure.StoppedSignalFailed or CommunicationSessionFailure.DisposeFailed or
        CommunicationSessionFailure.AbortFailed or CommunicationSessionFailure.CancellationCallbackFailed or
        CommunicationSessionFailure.ControlFailed or CommunicationSessionFailure.CommandDrainFailed or
        CommunicationSessionFailure.ReadDrainFailed or CommunicationSessionFailure.ReadCancellationCallbackFailed;
}
