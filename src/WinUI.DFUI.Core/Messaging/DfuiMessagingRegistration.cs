// ============================================================================
// 文件名称 / File Name   : DfuiMessagingRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Messaging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiMessageBus.cs 拆分 / Extracted from IDfuiMessageBus.cs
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
/// <para>Handles message reception and delivery in MessageBus.</para>
/// </summary>
public static class DfuiMessagingRegistration
{
    /// <summary>
    /// 将 Dfui Messaging 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers one messenger and bus per service provider. Repeated registrations are safe.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiMessaging(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging();
        services.TryAddSingleton<IDfuiDispatcher, DfuiDispatcher>();
        services.TryAddSingleton<IMessenger>(_ => new WeakReferenceMessenger());
        services.TryAddSingleton<IDfuiMessageBus, DfuiMessageBus>();
        return services;
    }
}
