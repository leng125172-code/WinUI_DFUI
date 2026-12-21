// ============================================================================
// 文件名称 / File Name   : CommunicationSessionLifecycleException.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSessionOwner.cs 拆分 / Extracted from CommunicationSessionOwner.cs
// 功能说明 / Description : 向调用方报告 CommunicationSessionOwner 中的 CommunicationSessionLifecycle 故障。
//                          Identifies CommunicationSessionLifecycle failures originating in CommunicationSessionOwner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSessionOwner 的数据边界。
//                          Coordinates data exchanged with CommunicationSessionOwner in Communication.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationSessionOwner 中隔离 CommunicationSessionLifecycleException 的会话所有权。
/// <para>A sanitized lifecycle error. Vendor exception messages/inner exceptions are not copied.</para>
/// </summary>
public sealed class CommunicationSessionLifecycleException : Exception
{
    /// <summary>
    /// 为 CommunicationSessionLifecycleException 绑定本次使用的依赖与初始条件（failure）。
    /// <para>Initializes CommunicationSessionLifecycleException with the supplied failure context.</para>
    /// </summary>
    /// <param name="failure">传给 DefaultKind 的 CommunicationSessionFailure 输入。 / CommunicationSessionFailure input to DefaultKind.</param>
    public CommunicationSessionLifecycleException(CommunicationSessionFailure failure) : this(failure, CommunicationSessionFault.DefaultKind(failure)) { }
    /// <summary>
    /// 为 CommunicationSessionLifecycleException 绑定本次使用的依赖与初始条件（failure, kind）。
    /// <para>Initializes CommunicationSessionLifecycleException with the supplied failure, kind context.</para>
    /// </summary>
    /// <param name="failure">用于初始化 Failure 的 CommunicationSessionFailure 值。 / CommunicationSessionFailure value used to initialize Failure.</param>
    /// <param name="kind">用于初始化 Kind 的 CommunicationFailureKind 值。 / CommunicationFailureKind value used to initialize Kind.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(failure)</c>, <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(failure)</c>, <c>!Enum.IsDefined(kind)</c>.</exception>
    public CommunicationSessionLifecycleException(CommunicationSessionFailure failure, CommunicationFailureKind kind)
        : base($"Communication session lifecycle failed ({failure}).")
    {
        if (!Enum.IsDefined(failure)) throw new ArgumentOutOfRangeException(nameof(failure));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Failure = failure; Kind = kind;
    }
    /// <summary>
    /// 供 CommunicationSessionLifecycleException 处理会话所有权时使用的 Failure，按 CommunicationSessionFailure 契约传递。
    /// <para>Carries failure as CommunicationSessionFailure for session ownership in CommunicationSessionLifecycleException.</para>
    /// </summary>
    public CommunicationSessionFailure Failure { get; }
    /// <summary>
    /// 供 CommunicationSessionLifecycleException 处理会话所有权时使用的 Kind，按 CommunicationFailureKind 契约传递。
    /// <para>Carries kind as CommunicationFailureKind for session ownership in CommunicationSessionLifecycleException.</para>
    /// </summary>
    public CommunicationFailureKind Kind { get; }
}
