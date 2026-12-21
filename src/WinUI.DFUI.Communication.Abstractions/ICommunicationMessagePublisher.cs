// ============================================================================
// 文件名称 / File Name   : ICommunicationMessagePublisher.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 已打开会话的可选发布接口。授权、队列准入和操作去重由所有者负责。
//                          Optional publisher on an open session. The owner handles authorization, admission and operation deduplication.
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
/// 已打开会话的可选发布接口。授权、队列准入和操作去重由所有者负责。
/// <para>Optional publisher on an open session. The owner handles authorization, admission and operation deduplication.</para>
/// </summary>
public interface ICommunicationMessagePublisher
{
    /// <summary>
    /// 发布已获准的消息，按协议模式登记实际应答。
    /// <para>Publishes an admitted message and records evidence appropriate to the protocol mode.</para>
    /// </summary>
    /// <param name="attempt">跟踪发送前后状态的发布记录。 / Tracks evidence before and after sending.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>原始读写实际结束后才完成的任务。 / Task completing only after the original I/O ends.</returns>
    Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken);
}
