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
#endif

namespace WinUI.DFUI.Demo;

/// <summary>Registers the workbench's views, policies and background services as one reusable module.</summary>
public sealed class WorkbenchModule : IDfuiModule
{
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
        services.AddDfuiAlarms(options =>
        {
            options.Capacity = 64;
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
        services.AddSingleton<DemoCommunicationConnectionService>();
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
