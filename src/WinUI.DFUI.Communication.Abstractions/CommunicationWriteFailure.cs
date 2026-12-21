// ============================================================================
// 文件名称 / File Name   : CommunicationWriteFailure.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationWriteAttempt.cs 拆分 / Extracted from CommunicationWriteAttempt.cs
// 功能说明 / Description : 结合点位阶段解释拒绝或结果不确定的原因。
//                          Explains rejection or uncertainty in the context of a point's send stage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在同一把锁下核对会话归属并推进点位状态。
//                          Checks ownership and advances point states under one lock.
// 关键约束 / Constraints : 进入发送阶段后不能改记为未发送，也不自动重放。
//                          Never relabel a potential send as unsent or replay it automatically.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Collections.ObjectModel;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 结合点位阶段解释拒绝或结果不确定的原因。
/// <para>Explains rejection or uncertainty in the context of a point's send stage.</para>
/// </summary>
public enum CommunicationWriteFailure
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
    /// <summary>当前应用版本与请求前置条件不符。 / Current application revision differs from the precondition.</summary>
    RevisionConflict,
    /// <summary>发起方没有本次操作权限。 / The initiator lacks permission for this operation.</summary>
    PermissionDenied,
    /// <summary>传输失败，须结合发送阶段判断影响。 / Transport failed. Assess possible effects using the send stage.</summary>
    TransportFailure,
    /// <summary>请求绑定的连接与当前所有者不符。 / The request belongs to a different connection.</summary>
    WrongSession,
    /// <summary>操作标识已登记，不能重复提交。 / An existing operation ID prevents duplicate submission.</summary>
    DuplicateOperation,
    /// <summary>去重记录已满，不能安全登记新标识。 / Deduplication storage cannot safely admit another ID.</summary>
    DeduplicationCapacityReached,
    /// <summary>会话尚未达到可执行状态。 / The session is not ready for the operation.</summary>
    NotReady,
    /// <summary>当前驱动或模式不提供所需操作。 / The driver or mode lacks the required operation.</summary>
    UnsupportedOperation
}
