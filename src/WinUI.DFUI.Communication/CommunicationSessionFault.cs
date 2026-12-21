// ============================================================================
// 文件名称 / File Name   : CommunicationSessionFault.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationSessionFault 中的会话所有权。
//                          Handles session ownership in CommunicationSessionFault.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSessionFault 的数据边界。
//                          Coordinates data exchanged with CommunicationSessionFault in Communication.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationSessionFault 中的会话所有权。
/// <para>Handles session ownership in CommunicationSessionFault.</para>
/// </summary>
public sealed record CommunicationSessionFault
{
    /// <summary>
    /// 为 CommunicationSessionFault 绑定本次使用的依赖与初始条件（failure, kind）。
    /// <para>Initializes CommunicationSessionFault with the supplied failure, kind context.</para>
    /// </summary>
    /// <param name="failure">用于初始化 Failure 的 CommunicationSessionFailure 值。 / CommunicationSessionFailure value used to initialize Failure.</param>
    /// <param name="kind">用于初始化 Kind 的 CommunicationFailureKind 值。 / CommunicationFailureKind value used to initialize Kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(failure)</c>, <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(failure)</c>, <c>!Enum.IsDefined(kind)</c>.</exception>
    public CommunicationSessionFault(CommunicationSessionFailure failure, CommunicationFailureKind kind)
    {
        if (!Enum.IsDefined(failure)) throw new ArgumentOutOfRangeException(nameof(failure));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Failure = failure; Kind = kind;
    }
    /// <summary>
    /// 供 CommunicationSessionFault 处理会话所有权时使用的 Failure，按 CommunicationSessionFailure 契约传递。
    /// <para>Carries failure as CommunicationSessionFailure for session ownership in CommunicationSessionFault.</para>
    /// </summary>
    public CommunicationSessionFailure Failure { get; }
    /// <summary>
    /// 供 CommunicationSessionFault 处理会话所有权时使用的 Kind，按 CommunicationFailureKind 契约传递。
    /// <para>Carries kind as CommunicationFailureKind for session ownership in CommunicationSessionFault.</para>
    /// </summary>
    public CommunicationFailureKind Kind { get; }

    internal static CommunicationFailureKind Classify(Exception error) => error is CommunicationTransportException marker
        ? marker.Kind : CommunicationFailureKind.Unknown;

    internal static CommunicationFailureKind DefaultKind(CommunicationSessionFailure failure) => failure switch
    {
        CommunicationSessionFailure.FactoryTimedOut or CommunicationSessionFailure.OpenTimedOut or CommunicationSessionFailure.ReadTimedOut => CommunicationFailureKind.Timeout,
        CommunicationSessionFailure.ReadNotSupported or CommunicationSessionFailure.MessageNotSupported or
            CommunicationSessionFailure.PublisherNotSupported => CommunicationFailureKind.UnsupportedOperation,
        CommunicationSessionFailure.ReadEvidenceInvalid => CommunicationFailureKind.ProtocolViolation,
        CommunicationSessionFailure.ReadStreamUnavailable or CommunicationSessionFailure.ReadBudgetUnavailable or
            CommunicationSessionFailure.MessageBufferRejected => CommunicationFailureKind.ResourceFailure,
        _ => CommunicationFailureKind.Unknown
    };
}
