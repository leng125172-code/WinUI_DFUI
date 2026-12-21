// ============================================================================
// 文件名称 / File Name   : DfuiMessageHandlerRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageHandler.cs 拆分 / Extracted from IDfuiMessageHandler.cs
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
/// <para>Handles message reception and delivery in MessageHandler.</para>
/// </summary>
public static class DfuiMessageHandlerRegistration
{
    /// <summary>
    /// 将 Dfui Message Handler 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers a host-lifetime subscription activated by Host.StartAsync.</para>
    /// </summary>
    /// <typeparam name="TMessage">约束 AddDfuiMessageHandler 所用的 TMessage 类型。 / Type used for the TMessage contract in AddDfuiMessageHandler.</typeparam>
    /// <typeparam name="THandler">约束 AddDfuiMessageHandler 所用的 THandler 类型。 / Type used for the THandler contract in AddDfuiMessageHandler.</typeparam>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
    /// <param name="delivery">传给 InvalidOperationException 的 DfuiMessageDelivery 输入。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / DfuiMessageDelivery input to InvalidOperationException. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(delivery)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(delivery)</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>previous.Delivery != delivery</c>。 / Rejected when a guard holds, including <c>previous.Delivery != delivery</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiMessageHandler<TMessage, THandler>(this IServiceCollection services,
        string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller)
        where TMessage : class where THandler : class, IDfuiMessageHandler<TMessage>
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!Enum.IsDefined(delivery))
            throw new ArgumentOutOfRangeException(nameof(delivery));
        string key = channel ?? string.Empty;
        var previous = services.Select(item => item.ImplementationInstance)
            .OfType<HandlerRegistration<TMessage, THandler>>().FirstOrDefault(item => item.Channel == key);
        if (previous is not null)
        {
            if (previous.Delivery != delivery)
                throw new InvalidOperationException("A message handler registration cannot have conflicting delivery modes.");
            return services;
        }

        services.AddDfuiMessaging();
        services.TryAddTransient<THandler>();
        services.AddSingleton<IMessageHandlerRegistration>(new HandlerRegistration<TMessage, THandler>(key, delivery));
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiMessageHandlerService>());
        return services;
    }

    private sealed record HandlerRegistration<TMessage, THandler>(string Channel, DfuiMessageDelivery Delivery)
        : IMessageHandlerRegistration where TMessage : class where THandler : class, IDfuiMessageHandler<TMessage>
    {
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="scope">传给 Attach 的 IDfuiMessageScope 输入。 / IDfuiMessageScope input to Attach.</param>
        /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
        /// <param name="lifetime">本次调用的 lifetime 输入，按 DfuiMessageHandlerService 约定处理。 / DfuiMessageHandlerService input for lifetime in this operation.</param>
        public void Attach(IDfuiMessageScope scope, IServiceScopeFactory services, DfuiMessageHandlerService lifetime) =>
            scope.SubscribeAsync<TMessage>((message, cancellation) => lifetime.DeliverAsync(async token =>
            {
                var dependencies = services.CreateAsyncScope();
                await using (dependencies.ConfigureAwait(false))
                {
                    var handler = dependencies.ServiceProvider.GetRequiredService<THandler>();
                    await handler.HandleAsync(message, token).ConfigureAwait(false);
                }
            }, cancellation), Channel, Delivery);
    }
}
