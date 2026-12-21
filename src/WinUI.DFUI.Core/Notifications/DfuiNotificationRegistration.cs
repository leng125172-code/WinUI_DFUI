// ============================================================================
// 文件名称 / File Name   : DfuiNotificationRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 为 IDfuiNotificationService 提供 AddDfuiNotifications 操作，调用范围由 DfuiNotificationRegistration 限定。
//                          Provides AddDfuiNotifications operations for IDfuiNotificationService through DfuiNotificationRegistration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Notifications 内协调调用方和 NotificationService 的数据边界。
//                          Coordinates data exchanged with NotificationService in Notifications.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Notifications;

/// <summary>
/// 在 NotificationService 中隔离 DfuiNotificationRegistration 的通知分发与显示。
/// <para>Isolates notification delivery and display for DfuiNotificationRegistration within NotificationService.</para>
/// </summary>
public static class DfuiNotificationRegistration
{
    /// <summary>
    /// 将 Dfui Notifications 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Notifications in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。省略时为 <c>null</c>。 / Caller delegate applied to this configuration. Defaults to <c>null</c>.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiNotifications(this IServiceCollection services, Action<DfuiNotificationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging();
        services.AddOptions<DfuiNotificationOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DfuiNotificationService>();
        services.TryAddSingleton<IDfuiNotificationService>(provider => provider.GetRequiredService<DfuiNotificationService>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiNotificationHostedService>());
        return services;
    }
}
