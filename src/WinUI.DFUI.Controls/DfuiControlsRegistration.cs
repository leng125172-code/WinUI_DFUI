// ============================================================================
// 文件名称 / File Name   : DfuiControlsRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ControlsRegistration 的界面状态和数据绑定。
//                          Coordinates view state and data binding for ControlsRegistration in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ControlsRegistration。
//                          Map view data and interaction results to ControlsRegistration.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using Windows.UI;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ControlsRegistration 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for ControlsRegistration in Controls.</para>
/// </summary>
public static class DfuiControlsRegistration
{
    /// <summary>
    /// 将 Dfui Controls 注册到当前宿主的依赖容器，保留指定的服务作用域。
    /// <para>Registers the industrial theme and the window-scoped access behavior.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。不可为空。 / Dependency injection context of the current host. Required.</param>
    /// <returns>已追加服务注册的原集合。 / The same collection with service registrations added.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IServiceCollection AddDfuiControls(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddWinUiDfui();
        services.AddDfuiNotifications();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiThemeContribution, IndustrialThemeContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, AccessWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, NotificationWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, DialogWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, ShortcutWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, TaskPanelWindowContribution>());
        return services;
    }
}
