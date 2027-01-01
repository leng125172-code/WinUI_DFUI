// ============================================================================
// 文件名称 / File Name   : WorkbenchModule.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 在界面线程选定模拟温度趋势标题 / Resolve the simulator trend title before background polling
//                          2026-12-29 Codex 为设备页注入宿主调度器 / Bind the connection page to the host dispatcher
//                          2026-12-29 Codex 将模拟连接计数接入工作台诊断包 / Include simulator counters in the workbench diagnostics bundle
//                          2026-12-29 Codex 将模拟告警与通知接入工作台，按连接隔离来源修订 / Route simulator transitions to the shell and isolate revisions by connection
//                          2027-01-02 Codex 向可选通讯页提供本机偏好 / Provide local preferences to the optional communication page
// 功能说明 / Description : 在 Demo 中组织 WorkbenchModule 的界面状态和数据绑定。
//                          Coordinates view state and data binding for WorkbenchModule in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkbenchModule。
//                          Map view data and interaction results to WorkbenchModule.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Modules;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Trends;
using WinUI.DFUI.Demo.Localization;
#if DFUI_DEMO_COMMUNICATION
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Diagnostics;
#endif

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 WorkbenchModule 的界面状态和数据绑定。
/// <para>Registers the workbench's views, policies and background services as one reusable module.</para>
/// </summary>
public sealed class WorkbenchModule : IDfuiModule
{
    /// <summary>
    /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
    /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDfuiControls();
        services.AddDfuiLogBuffer();
        services.AddDfuiTrends(options =>
        {
            options.Definitions.Add(new("wave", DemoText.Get("TrendDemoWave"), "°C"));
            options.Definitions.Add(new("cycle", DemoText.Get("TrendCycleTime"), "s"));
            options.Definitions.Add(new("pressure", DemoText.Get("TrendAirPressure"), "MPa"));
        });
#if DFUI_DEMO_COMMUNICATION
        var simulatorAlarms = new DemoCommunicationAlarmCatalog(DemoText.Get);
#endif
        services.AddDfuiAlarms(options =>
        {
            options.Capacity = 64;
#if DFUI_DEMO_COMMUNICATION
            foreach (var definition in simulatorAlarms.Definitions)
                options.Definitions.Add(definition);
#endif
            for (int i = 0; i < 128; i++)
                options.Definitions.Add(new($"ALM-{i:0000}",
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, DemoText.Get("AlarmName"), i),
                    DemoText.Get("AlarmArea"), (DfuiAlarmSeverity)(i % 3)));
        });
        services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        services.AddDfuiAuthenticator<DemoAuthenticator>();
        services.Configure<DfuiAuthorizationOptions>(options => options.Grant(DfuiRole.Engineer, "Recipe.Edit", "Parameters.Write"));
        services.AddDfuiStartupTask<LineCatalog>();
        services.AddDfuiTask<DemoExportTask>("demo.export");
        services.AddDfuiMessageHandler<DfuiTaskEvent, DemoTaskNotificationHandler>();
        services.AddSingleton<LineTelemetryService>();
        services.AddSingleton<DemoBackdropService>();
        services.AddHostedService(provider => provider.GetRequiredService<LineTelemetryService>());
        services.AddDfuiPage<OverviewPage, OverviewViewModel>(WorkbenchRoutes.Overview, ServiceLifetime.Singleton);
        services.AddDfuiPage<StationsPage, StationsViewModel>(WorkbenchRoutes.Stations, ServiceLifetime.Singleton);
#if DFUI_DEMO_COMMUNICATION
        services.AddSingleton(provider => new DemoCommunicationConnectionService(
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DemoCommunicationConnectionService>>())
        {
            Preferences = provider.GetRequiredService<IDfuiConfigStore>(),
            AlarmCatalog = simulatorAlarms,
            WorkbenchAlarms = provider.GetRequiredService<IDfuiAlarmService>(),
            WorkbenchNotifications = new DemoCommunicationNotifications(
                provider.GetRequiredService<IDfuiNotificationService>(), DemoText.Get),
            TrendTitle = DemoText.Get("CommunicationTemperature")
        });
        services.AddSingleton<IDfuiDiagnosticsSource, DemoCommunicationDiagnosticsSource>();
        services.AddTransient(provider => new CommunicationPage(
            provider.GetRequiredService<DemoCommunicationConnectionService>(),
            provider.GetRequiredService<IDfuiAuditStore>(),
            provider.GetRequiredService<IDfuiAuthService>())
        {
            SnapshotDispatcher = new(provider.GetRequiredService<IDfuiDispatcher>())
        });
        services.AddDfuiPage<CommunicationPage>(WorkbenchRoutes.Communication);
#endif
        services.AddDfuiPage<NoticesPage, NoticesViewModel>(WorkbenchRoutes.Notices, ServiceLifetime.Singleton);
        services.AddDfuiPage<NoticeDetailPage, NoticeDetailViewModel>(WorkbenchRoutes.Detail);
        services.AddDfuiPage<SettingsPage, SettingsViewModel>(WorkbenchRoutes.Settings, ServiceLifetime.Singleton);
        services.AddDfuiPage<TasksPage>(WorkbenchRoutes.Tasks, ServiceLifetime.Singleton);
        services.AddDfuiPage<TaskDetailPage, TaskDetailViewModel>(WorkbenchRoutes.TaskDetail);
        services.AddDfuiWindow<MainWindow>();
        services.AddDfuiWindow<TelemetryWindow>(ServiceLifetime.Transient);
    }
}
