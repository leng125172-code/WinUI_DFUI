// ============================================================================
// 文件名称 / File Name   : ICommunicationMessageAdmissionReceiver.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 适用于宿主先接纳再应答的协议。重复帧由驱动在有限状态内处理，不能重复递交消息。
//                          For protocols acknowledging only after admission. Drivers handle duplicate frames with bounded state without resubmitting their payloads.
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
/// 适用于宿主先接纳再应答的协议。重复帧由驱动在有限状态内处理，不能重复递交消息。
/// <para>For protocols acknowledging only after admission. Drivers handle duplicate frames with bounded state without resubmitting their payloads.</para>
/// </summary>
public interface ICommunicationMessageAdmissionReceiver
{
    /// <summary>
    /// 每条新消息调用一次准入回调。拒绝时不得应答，必须停止接收并关闭会话。
    /// <para>Call admission once per new message. On rejection withhold acknowledgement, stop receiving and close the session.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="tryAdmit">仅返回真时允许向对端确认。 / Only a true result permits acknowledging the peer.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>所有回调与应答读写结束后才完成的任务。 / Task completing only after all callbacks and acknowledgement I/O finish.</returns>
    Task ReceiveWithAdmissionAsync(CommunicationSessionId session,
        Func<CommunicationMessageEnvelope, bool> tryAdmit, CancellationToken cancellationToken);
}
