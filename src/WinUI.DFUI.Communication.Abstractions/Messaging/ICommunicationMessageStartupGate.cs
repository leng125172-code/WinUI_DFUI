// ============================================================================
// 文件名称 / File Name   : ICommunicationMessageStartupGate.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 对需要订阅确认的会话，宿主先启动接收任务和有界收件箱，以接纳订阅应答前到达的消息。
//                          For subscriptions requiring confirmation, the host starts its receive worker and bounded inbox first to admit early messages.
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
/// 对需要订阅确认的会话，宿主先启动接收任务和有界收件箱，以接纳订阅应答前到达的消息。
/// <para>For subscriptions requiring confirmation, the host starts its receive worker and bounded inbox first to admit early messages.</para>
/// </summary>
public interface ICommunicationMessageStartupGate
{
    /// <summary>
    /// 等到协议实际确认订阅后才可报告就绪，停机时不得遗留任务。
    /// <para>Waits for actual subscription confirmation before reporting readiness. No work may outlive shutdown.</para>
    /// </summary>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>与协议订阅结果一致的可取消任务。 / Cancellable task reflecting the protocol subscription outcome.</returns>
    Task WaitForMessageReadyAsync(CancellationToken cancellationToken);
}
