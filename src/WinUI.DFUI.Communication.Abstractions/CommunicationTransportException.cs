// ============================================================================
// 文件名称 / File Name   : CommunicationTransportException.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationFailure.cs 拆分 / Extracted from CommunicationFailure.cs
// 功能说明 / Description : 在驱动边界传递故障分类，避免将厂商异常、地址、凭据或原始载荷交给上层。
//                          Passes failure categories across the driver boundary without vendor exceptions, addresses, credentials or raw payloads.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 便于宿主区分配置、权限、传输和协议故障。
//                          Allows hosts to distinguish configuration, permission, transport and protocol faults.
// 关键约束 / Constraints : 不得从厂商异常文本推断故障，也不得转发地址、凭据或原始报文。
//                          Never classify by vendor message text or forward addresses, credentials or frames.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 在驱动边界传递故障分类，避免将厂商异常、地址、凭据或原始载荷交给上层。
/// <para>Passes failure categories across the driver boundary without vendor exceptions, addresses, credentials or raw payloads.</para>
/// </summary>
/// <remarks>
/// 分类不代表资源已经释放，也不授予重试权限。
/// <para>Classification neither certifies resource release nor authorizes a retry.</para>
/// </remarks>
public sealed class CommunicationTransportException : Exception
{
    /// <summary>
    /// 仅用已定义的类别构造可上报的异常。
    /// <para>Builds a reportable exception from a defined failure category alone.</para>
    /// </summary>
    /// <param name="kind">驱动核实的类别，依据不足时使用 Unknown。 / Confirmed driver category, or Unknown when evidence is insufficient.</param>
    /// <exception cref="ArgumentOutOfRangeException">类别未在故障枚举中定义。 / The category is outside the defined enumeration.</exception>
    public CommunicationTransportException(CommunicationFailureKind kind)
        : base($"Communication transport failed ({kind}).")
    {
        // [AI-Note] 拒绝未定义的枚举值，防止无效分类进入重连策略。
        // [AI-Note] Reject undefined values before they reach the reconnect policy.
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Kind = kind;
    }

    /// <summary>
    /// 供宿主选择故障处理策略，调用方无需解析异常文本。
    /// <para>Lets the host select a failure policy without parsing exception text.</para>
    /// </summary>
    public CommunicationFailureKind Kind { get; }
}
