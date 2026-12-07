using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Modules;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Demo.Paging;
using WinUI.DFUI.Demo.DataLists;
using WinUI.DFUI.Demo.Hierarchy;
using WinUI.DFUI.Demo.Forms;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Demo.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Demo.Alarms;
using WinUI.DFUI.Trends;
using WinUI.DFUI.Demo.Trends;
using WinUI.DFUI.Demo.Parameters;

namespace WinUI.DFUI.Demo;

/// <summary>Registers the workbench's views, policies and background services as one reusable module.</summary>
public sealed class WorkbenchModule : IDfuiModule
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddDfuiControls();
        services.TryAddSingleton<WorkspaceGalleryPersistence>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, WorkspaceGalleryLifetime>());
        services.AddDfuiPage<ControlLabPage>(WorkbenchRoutes.ControlLab, ServiceLifetime.Singleton);
        services.AddDfuiPage<WorkspaceGalleryPage>(WorkbenchRoutes.Workspace, ServiceLifetime.Singleton);
        services.AddDfuiPage<StepGalleryPage>(WorkbenchRoutes.Steps, ServiceLifetime.Singleton);
        services.AddDfuiPage<LedMatrixGalleryPage>(WorkbenchRoutes.LedMatrix, ServiceLifetime.Singleton);
        services.AddDfuiPage<HmiGalleryPage>(WorkbenchRoutes.Hmi, ServiceLifetime.Singleton);
        services.AddDfuiPage<NumPadGalleryPage>(WorkbenchRoutes.NumPad, ServiceLifetime.Singleton);
        services.AddDfuiPage<ConfirmationGalleryPage>(WorkbenchRoutes.Confirmation, ServiceLifetime.Singleton);
        services.AddDfuiLogBuffer();
        services.AddSingleton(s => new DemoParameterAdapter(s.GetRequiredService<IDfuiAuthorizationService>(), s.GetRequiredService<IDfuiAuthService>(), Localization.DemoText.Get));
        services.AddDfuiPage<ParameterGalleryPage,ParameterGalleryViewModel>(WorkbenchRoutes.Parameters,ServiceLifetime.Singleton);
        services.AddDfuiTrends(options => { options.Definitions.Add(new("wave","演示波形","°C")); options.Definitions.Add(new("cycle","实时节拍","s")); options.Definitions.Add(new("pressure","实时气压","MPa")); });
        services.AddDfuiPage<TrendGalleryPage, TrendGalleryViewModel>(WorkbenchRoutes.Trends, ServiceLifetime.Singleton);
        services.AddDfuiAlarms(options => { options.Capacity = 64; for(int i=0;i<128;i++) options.Definitions.Add(new($"ALM-{i:0000}", $"设备告警 ALM-{i:0000}", "装配线 A", (DfuiAlarmSeverity)(i % 3))); });
        services.AddDfuiPage<AlarmGalleryPage, AlarmGalleryViewModel>(WorkbenchRoutes.Alarms, ServiceLifetime.Singleton);
        services.AddDfuiPage<LogGalleryPage, LogGalleryViewModel>(WorkbenchRoutes.Logs, ServiceLifetime.Singleton);
        services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        services.AddDfuiAuthenticator<DemoAuthenticator>();
        services.Configure<DfuiAuthorizationOptions>(options => options.Grant(DfuiRole.Engineer, "Recipe.Edit", "Parameters.Write"));
        services.AddDfuiStartupTask<LineCatalog>();
        services.AddDfuiTask<DemoExportTask>("demo.export");
        services.AddDfuiMessageHandler<DfuiTaskEvent, DemoTaskNotificationHandler>();
        services.AddSingleton<LineTelemetryService>();
        services.AddHostedService(provider => provider.GetRequiredService<LineTelemetryService>());
        services.AddDfuiPage<OverviewPage, OverviewViewModel>(WorkbenchRoutes.Overview, ServiceLifetime.Singleton);
        services.AddDfuiPage<StationsPage, StationsViewModel>(WorkbenchRoutes.Stations, ServiceLifetime.Singleton);
        services.AddDfuiPage<NoticesPage, NoticesViewModel>(WorkbenchRoutes.Notices, ServiceLifetime.Singleton);
        services.AddDfuiPage<NoticeDetailPage, NoticeDetailViewModel>(WorkbenchRoutes.Detail);
        services.AddDfuiPage<SettingsPage, SettingsViewModel>(WorkbenchRoutes.Settings, ServiceLifetime.Singleton);
        services.AddDfuiPage<TasksPage>(WorkbenchRoutes.Tasks, ServiceLifetime.Singleton);
        services.AddDfuiPage<TaskDetailPage, TaskDetailViewModel>(WorkbenchRoutes.TaskDetail);
        services.AddDfuiPage<InputGalleryPage, InputGalleryViewModel>(WorkbenchRoutes.Inputs, ServiceLifetime.Singleton);
        services.AddDfuiPage<FeedbackGalleryPage, FeedbackGalleryViewModel>(WorkbenchRoutes.Feedback, ServiceLifetime.Singleton);
        services.AddDfuiPage<PopupGalleryPage, PopupGalleryViewModel>(WorkbenchRoutes.Popups, ServiceLifetime.Singleton);
        services.AddDfuiPage<InteractionGalleryPage>(WorkbenchRoutes.Interactions, ServiceLifetime.Singleton);
        services.AddDfuiPage<NavigationGalleryPage, NavigationGalleryViewModel>(WorkbenchRoutes.Navigation, ServiceLifetime.Singleton);
        services.AddSingleton<IDevicePageSource, DemoDevicePageSource>();
        services.AddDfuiPage<PaginationGalleryPage, PagedDevicesViewModel>(WorkbenchRoutes.Pagination, ServiceLifetime.Singleton);
        services.AddSingleton<IDeviceListSource, DemoDeviceListSource>();
        services.AddDfuiPage<DataListGalleryPage, DeviceListViewModel>(WorkbenchRoutes.DataList, ServiceLifetime.Singleton);
        services.AddSingleton<IHierarchySource, DemoHierarchySource>();
        services.AddSingleton<IDeviceSettingsStore, DemoDeviceSettingsStore>();
        services.AddDfuiPage<TableGalleryPage, TableGalleryViewModel>(WorkbenchRoutes.Table, ServiceLifetime.Singleton);
        services.AddDfuiPage<FormGalleryPage, DeviceFormViewModel>(WorkbenchRoutes.Form, ServiceLifetime.Singleton);
        services.AddDfuiPage<TreeGalleryPage, HierarchyViewModel>(WorkbenchRoutes.Tree, ServiceLifetime.Singleton);
        services.AddDfuiWindow<MainWindow>();
        services.AddDfuiWindow<TelemetryWindow>(ServiceLifetime.Transient);
    }
}
