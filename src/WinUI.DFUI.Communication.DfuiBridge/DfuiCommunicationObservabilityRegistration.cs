// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilityRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityBridge.cs 拆分 / Extracted from DfuiCommunicationObservabilityBridge.cs
//                          2026-12-29 Codex 每个宿主只注册一次通知停机服务 / Register notification shutdown once per host
// 功能说明 / Description : 处理 CommunicationObservabilityBridge 中的通讯健康状态与告警。
//                          Handles communication health and alarms in CommunicationObservabilityBridge.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityBridge 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityBridge in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 处理 CommunicationObservabilityBridge 中的通讯健康状态与告警。
/// <para>Handles communication health and alarms in CommunicationObservabilityBridge.</para>
/// </summary>
public static class DfuiCommunicationObservabilityRegistration
{
    /// <summary>
    /// 将 Dfui Communication Observability 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers Dfui Communication Observability in the current host with the configured service lifetimes.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <param name="configure">应用于当前配置的调用方委托。不可为空。 / Caller delegate applied to this configuration. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiCommunicationObservability(this IServiceCollection services,
        Action<DfuiCommunicationObservabilityOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        services.AddOptions<DfuiCommunicationObservabilityOptions>().Configure(configure);
        services.AddDfuiAlarms();
        services.AddDfuiTrends();
        services.AddDfuiNotifications();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<DfuiAlarmOptions>, DfuiCommunicationAlarmOptionsConfiguration>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IPostConfigureOptions<DfuiTrendOptions>, DfuiCommunicationTrendOptionsConfiguration>());
        services.TryAddSingleton<DfuiCommunicationObservabilityBridge>();
        services.TryAddSingleton<IDfuiCommunicationObservabilityBridge>(provider =>
            provider.GetRequiredService<DfuiCommunicationObservabilityBridge>());
        services.AddHostedService<DfuiCommunicationNotificationLifetime>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiDiagnosticsSource,
            DfuiCommunicationObservabilityDiagnosticsSource>());
        return services;
    }
}
