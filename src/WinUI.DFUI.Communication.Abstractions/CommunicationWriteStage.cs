// ============================================================================
// 文件名称 / File Name   : CommunicationWriteStage.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationWriteAttempt.cs 拆分 / Extracted from CommunicationWriteAttempt.cs
// 功能说明 / Description : 逐点记录最强的可用写入证据。
//                          Records the strongest available write evidence per point.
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
/// 逐点记录最强的可用写入证据。
/// <para>Records the strongest available write evidence per point.</para>
/// </summary>
public enum CommunicationWriteStage
{
    /// <summary>尚未进入发送阶段，不能据此认定已入队。 / Local intent awaiting send, without proof of queue admission.</summary>
    PendingSend,
    /// <summary>已明确拒绝，未开始对外发送。 / Rejected before any external send.</summary>
    RejectedBeforeSend,
    /// <summary>已进入可能产生外部影响的阶段，送达情况待核实。 / External effects are possible, but delivery is unconfirmed.</summary>
    Sent,
    /// <summary>收到写入应答，尚不能证明设备值已改变。 / Write acknowledgement received without proof of a device value change.</summary>
    Acknowledged,
    /// <summary>发送后证据不足，重试前须核查实际结果。 / Unresolved after send. Verify the outcome before retrying.</summary>
    Indeterminate
}
