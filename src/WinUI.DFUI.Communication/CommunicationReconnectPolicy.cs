// ============================================================================
// 文件名称 / File Name   : CommunicationReconnectPolicy.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationReconnectPolicy 中的断线重连。
//                          Handles connection recovery in CommunicationReconnectPolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationReconnectPolicy 的数据边界。
//                          Coordinates data exchanged with CommunicationReconnectPolicy in Communication.
// 关键约束 / Constraints : 旧会话释放前不得重复占用端口，不能自动重放写入。
//                          Release the prior session before reacquiring its port. Never replay writes implicitly.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationReconnectPolicy 中的断线重连。
/// <para>Pure bounded retry eligibility/backoff calculation, NOT a reconnect loop or release proof. It starts no task/timer/connection and transfers no command. Supervisor invokes it only after actual owner Completion, ResourcesReleased and factory-scope/lease cleanup for a retry. Earlier evaluation may only reject a terminal fault. Configured through Options.Reconnect; disabled by default.</para>
/// </summary>
/// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
public sealed class CommunicationReconnectPolicy(CommunicationReconnectOptions? options = null)
{
    /// <summary>
    /// 供 CommunicationReconnectPolicy 处理断线重连时使用的 Options，按 CommunicationReconnectOptions 契约传递。
    /// <para>Carries options as CommunicationReconnectOptions for connection recovery in CommunicationReconnectPolicy.</para>
    /// </summary>
    public CommunicationReconnectOptions Options { get; } = options ?? new();

    /// <summary>
    /// CommunicationReconnectPolicy 处理 Evaluate 时使用 IsFinite，结果受本次调用上下文约束。
    /// <para>Uses IsFinite in the CommunicationReconnectPolicy path for evaluate.</para>
    /// </summary>
    /// <param name="faults">本次处理使用的 faults 集合，调用期间保持内容稳定。不可为空。 / Input sequence for faults. Keep it stable during the call. Required.</param>
    /// <param name="retriesUsed">传给 Evaluate 的 int 输入。 / int input to Evaluate.</param>
    /// <param name="jitterUnit">传给 IsFinite 的 double 输入。省略时为 <c>0.5</c>。 / double input to IsFinite. Defaults to <c>0.5</c>.</param>
    /// <returns>供调用方继续处理的 CommunicationReconnectPlan 结果。 / CommunicationReconnectPlan result for the caller of evaluate.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>retriesUsed &lt; 0</c>, <c>!double.IsFinite(jitterUnit) || jitterUnit is &lt; 0 or &gt; 1</c>。 / Rejected when a guard holds, including <c>retriesUsed &lt; 0</c>, <c>!double.IsFinite(jitterUnit) || jitterUnit is &lt; 0 or &gt; 1</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
