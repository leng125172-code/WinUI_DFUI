// ============================================================================
// 文件名称 / File Name   : IDfuiMessageBus.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 MessageBus 中的消息接收和投递。
//                          Handles message reception and delivery in MessageBus.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Messaging 内协调调用方和 MessageBus 的数据边界。
//                          Coordinates data exchanged with MessageBus in Messaging.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Messaging;

/// <summary>
/// 处理 MessageBus 中的消息接收和投递。
/// <para>A host-local message publisher. Publishing awaits delivery to all current subscriptions.</para>
/// </summary>
public interface IDfuiMessageBus
{
    /// <summary>
    /// 建立独立的依赖解析范围，关联服务使用完毕后由调用方释放。
    /// <para>Creates a dependency scope that the caller releases after its services are no longer needed.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IDfuiMessageScope 结果。 / IDfuiMessageScope result for the caller of create scope.</returns>
    IDfuiMessageScope CreateScope();
    /// <summary>
    /// 异步提交消息，按协议区分本地接纳和对端应答。
    /// <para>Submits a message asynchronously while distinguishing local admission from remote acknowledgement.</para>
    /// </summary>
    /// <typeparam name="TMessage">约束 PublishAsync 所用的 TMessage 类型。 / Type used for the TMessage contract in PublishAsync.</typeparam>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task PublishAsync<TMessage>(TMessage message, string? channel = null,
        CancellationToken cancellationToken = default) where TMessage : class;
}
