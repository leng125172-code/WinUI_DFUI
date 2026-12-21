// ============================================================================
// 文件名称 / File Name   : CommunicationCommandFailure.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 区分 CommunicationCommandQueue 中的 None, AdmissionRejected, Cancelled, Stopping 等取值，供调用方选择处理分支。
//                          Distinguishes None, AdmissionRejected, Cancelled, Stopping in CommunicationCommandQueue for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandQueue in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 限定 CommunicationCommandQueue 可识别的 CommunicationCommandFailure 分支，调用方须处理不支持的取值。
/// <para>Defines the Communication Command Failure cases recognized by CommunicationCommandQueue. Callers must handle unsupported values.</para>
/// </summary>
public enum CommunicationCommandFailure {
    /// <summary>未指定额外状态或原因。 / No additional state or reason is specified.</summary>
    None,
    /// <summary>准入条件不满足，不继续执行。 / Admission failed. Do not proceed.</summary>
    AdmissionRejected,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Cancelled,
    /// <summary>正在结束已有工作，不应接纳新请求。 / Outstanding work is draining. Avoid new admissions.</summary>
    Stopping,
    /// <summary>Executor 阶段失败，保留该阶段错误。 / Executor failed. Retain the stage error.</summary>
    ExecutorFailed,
    /// <summary>当前信息不足以确认最终结果。 / Available evidence cannot establish the final outcome.</summary>
    IncompleteEvidence,
    /// <summary>执行预算不足，暂不能开始操作。 / No execution capacity is available to begin work.</summary>
    BudgetUnavailable,
    /// <summary>Cancellation Callback 阶段失败，保留该阶段错误。 / Cancellation Callback failed. Retain the stage error.</summary>
    CancellationCallbackFailed }
