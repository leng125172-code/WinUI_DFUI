// ============================================================================
// 文件名称 / File Name   : CommunicationPublishFailure.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 解释发布被拒绝或结果无法核实的原因。
//                          Explains rejection or lack of conclusive publication evidence.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 按连接和操作标识跟踪消息准入及应答。
//                          Tracks admission and acknowledgements by connection and operation identity.
// 关键约束 / Constraints : 只有宿主接纳新消息后才能确认，协议应答不证明下游已处理。
//                          Acknowledge new messages only after host admission. Protocol replies do not prove downstream processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 解释发布被拒绝或结果无法核实的原因。
/// <para>Explains rejection or lack of conclusive publication evidence.</para>
/// </summary>
public enum CommunicationPublishFailure
{
    /// <summary>当前阶段没有记录失败原因。 / No failure recorded at this stage.</summary>
    None,
    /// <summary>调用方请求取消，已经发送的操作不能撤回。 / Caller requested cancellation without undoing prior sends.</summary>
    Cancelled,
    /// <summary>等待超过期限，不能据此判断对端执行情况。 / Deadline expired without establishing remote execution.</summary>
    TimedOut,
    /// <summary>队列已达容量上限，不再接收本次请求。 / No queue capacity remains for this request.</summary>
    QueueFull,
    /// <summary>所有者正在停机，停止接收新请求。 / The owner is shutting down and admission is closed.</summary>
    Stopping,
    /// <summary>发起方没有本次操作权限。 / The initiator lacks permission for this operation.</summary>
    PermissionDenied,
    /// <summary>传输失败，须结合发送阶段判断影响。 / Transport failed. Assess possible effects using the send stage.</summary>
    TransportFailure,
    /// <summary>请求绑定的连接与当前所有者不符。 / The request belongs to a different connection.</summary>
    WrongSession,
    /// <summary>操作标识已登记，不能重复提交。 / An existing operation ID prevents duplicate submission.</summary>
    DuplicateOperation,
    /// <summary>会话尚未达到可执行状态。 / The session is not ready for the operation.</summary>
    NotReady,
    /// <summary>当前驱动或模式不提供所需操作。 / The driver or mode lacks the required operation.</summary>
    UnsupportedOperation,
    /// <summary>执行所需的资源预算暂不可用。 / Required execution capacity is unavailable.</summary>
    BudgetUnavailable,
    /// <summary>缺少判定最终状态所需的证据。 / Evidence is insufficient to establish the final state.</summary>
    IncompleteEvidence,
    /// <summary>取消回调出现异常，仍须确认底层任务结束。 / A cancellation callback failed. Verify completion of the underlying work.</summary>
    CancellationCallbackFailed,
    /// <summary>去重记录已满，不能安全登记新标识。 / Deduplication storage cannot safely admit another ID.</summary>
    DeduplicationCapacityReached
}
