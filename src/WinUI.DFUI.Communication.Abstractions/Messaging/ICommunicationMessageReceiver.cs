// ============================================================================
// 文件名称 / File Name   : ICommunicationMessageReceiver.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 供单个所有者消费的有界消息流。适配器不得隐藏无界回调队列或遗留接收任务。
//                          Bounded stream for one owner. Adapters must not hide unbounded callback queues or leave detached receive tasks.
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
/// 供单个所有者消费的有界消息流。适配器不得隐藏无界回调队列或遗留接收任务。
/// <para>Bounded stream for one owner. Adapters must not hide unbounded callback queues or leave detached receive tasks.</para>
/// </summary>
public interface ICommunicationMessageReceiver
{
    /// <summary>
    /// 按会话接收消息，由所有者执行序号检查和下游容量控制。
    /// <para>Receives messages under owner-enforced sequence and downstream capacity limits.</para>
    /// </summary>
    /// <param name="session">绑定消息的连接代次。 / Connection generation bound to this message.</param>
    /// <param name="cancellationToken">请求结束操作，仍须等待在途工作结束。 / Requests cancellation while retaining ownership of pending work.</param>
    /// <returns>随会话停止而结束的有界消息流。 / Bounded stream that terminates with the session.</returns>
    IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
        CancellationToken cancellationToken);
}
