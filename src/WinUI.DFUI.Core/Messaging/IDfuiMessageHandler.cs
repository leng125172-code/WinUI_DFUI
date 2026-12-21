// ============================================================================
// 文件名称 / File Name   : IDfuiMessageHandler.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 MessageHandler 中的消息接收和投递。
//                          Handles message reception and delivery in MessageHandler.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageHandler 的数据边界。
//                          Coordinates data exchanged with MessageHandler in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace WinUI.DFUI.Messaging;

/// <summary>
/// 处理 MessageHandler 中的消息接收和投递。
/// <para>A DI-created handler. Each delivery owns a new asynchronous dependency scope.</para>
/// </summary>
/// <typeparam name="TMessage">约束 IDfuiMessageHandler 所用的 TMessage 类型。 / Type used for the TMessage contract in IDfuiMessageHandler.</typeparam>
public interface IDfuiMessageHandler<in TMessage> where TMessage : class
{
    /// <summary>
    /// 在 IDfuiMessageHandler 中调度 Handle，调用方需要观察异步结果及异常。
    /// <para>Coordinates handle in IDfuiMessageHandler. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task HandleAsync(TMessage message, CancellationToken cancellationToken);
}
