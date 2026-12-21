// ============================================================================
// 文件名称 / File Name   : CommunicationPublishStage.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 描述发布证据能确认到哪一步，不承诺业务交付。
//                          Distinguishes levels of publication evidence without guaranteeing application delivery.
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
/// 描述发布证据能确认到哪一步，不承诺业务交付。
/// <para>Distinguishes levels of publication evidence without guaranteeing application delivery.</para>
/// </summary>
public enum CommunicationPublishStage
{
    /// <summary>尚未进入发送阶段，不能据此认定已入队。 / Local intent awaiting send, without proof of queue admission.</summary>
    PendingSend,
    /// <summary>已明确拒绝，未开始对外发送。 / Rejected before any external send.</summary>
    RejectedBeforeSend,
    /// <summary>已进入可能产生外部影响的阶段，送达情况待核实。 / External effects are possible, but delivery is unconfirmed.</summary>
    Sent,
    /// <summary>协议应答已到达，下游处理仍未确认。 / Protocol acknowledgement received without proof of downstream processing.</summary>
    ProtocolAcknowledged,
    /// <summary>发送后证据不足，重试前须核查实际结果。 / Unresolved after send. Verify the outcome before retrying.</summary>
    Indeterminate,
    /// <summary>无应答模式下本地传输已接受，远端接收未确认。 / A local send succeeded in a mode without acknowledgements. Remote receipt remains unconfirmed.</summary>
    TransportAccepted
}
