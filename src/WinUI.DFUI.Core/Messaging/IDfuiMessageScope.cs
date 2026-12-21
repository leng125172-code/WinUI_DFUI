// ============================================================================
// 文件名称 / File Name   : IDfuiMessageScope.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageBus.cs 拆分 / Extracted from IDfuiMessageBus.cs
// 功能说明 / Description : 为 IDfuiMessageBus 提供 Subscribe, SubscribeAsync 操作，调用范围由 IDfuiMessageScope 限定。
//                          Provides Subscribe, SubscribeAsync operations for IDfuiMessageBus through IDfuiMessageScope.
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
/// 在 MessageBus 中隔离 IDfuiMessageScope 的消息接收和投递。
/// <para>Owns subscriptions for one activation of a page, ViewModel, or module.</para>
/// </summary>
public interface IDfuiMessageScope : IDisposable
{
    /// <summary>
    /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
    /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
    /// </summary>
    /// <typeparam name="TMessage">约束 Subscribe 所用的 TMessage 类型。 / Type used for the TMessage contract in Subscribe.</typeparam>
    /// <param name="handler">本次调用使用的 handler 委托，由调用方提供。 / Caller-provided delegate for handler.</param>
    /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
    /// <param name="delivery">决定消息处理程序的调用方式与调度位置。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / Dispatch policy controlling handler invocation. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
    void Subscribe<TMessage>(Action<TMessage> handler, string? channel = null,
        DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class;
    /// <summary>
    /// 为 IDfuiMessageScope 约定 Subscribe 的调用边界，依据消息接收和投递的当前状态处理。
    /// <para>Defines the subscribe operation for message reception and delivery within IDfuiMessageScope.</para>
    /// </summary>
    /// <typeparam name="TMessage">约束 SubscribeAsync 所用的 TMessage 类型。 / Type used for the TMessage contract in SubscribeAsync.</typeparam>
    /// <param name="handler">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
    /// <param name="delivery">决定消息处理程序的调用方式与调度位置。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / Dispatch policy controlling handler invocation. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
    void SubscribeAsync<TMessage>(Func<TMessage, CancellationToken, Task> handler, string? channel = null,
        DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where TMessage : class;
}
