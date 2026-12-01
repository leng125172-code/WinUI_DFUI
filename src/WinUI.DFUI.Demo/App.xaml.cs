using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Demo;

public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;

    public IHost Host => _lifecycle.Host;

    public static T GetService<T>() where T : notnull =>
        ((App)Current)._lifecycle.GetRequiredService<T>();

    public App()
    {
        InitializeComponent();

        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            options.AppId = "WinUI.DFUI.Demo";
            options.DisplayName = "工序台 · 装配线 A";
            options.DefaultTheme = DfuiThemeMode.Light;
            options.AccentColor = DfuiAccentPresets.SignalYellow;
            options.AutoLoadThemeResources = true;
        });

        builder.Services.AddDfuiControls();
        builder.AddDfuiSqlite();
        builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection("Demo"));
        builder.Services.AddDfuiAuthenticator<DemoAuthenticator>();
        builder.Services.Configure<DfuiAuthorizationOptions>(options => options.Grant(DfuiRole.Engineer, "Recipe.Edit"));
        builder.Services.AddDfuiStartupTask<LineCatalog>();
        builder.Services.AddSingleton<LineTelemetryService>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<LineTelemetryService>());
        builder.Services.AddDfuiPage<OverviewPage, OverviewViewModel>(WorkbenchRoutes.Overview, ServiceLifetime.Singleton);
        builder.Services.AddDfuiPage<StationsPage, StationsViewModel>(WorkbenchRoutes.Stations, ServiceLifetime.Singleton);
        builder.Services.AddDfuiPage<NoticesPage, NoticesViewModel>(WorkbenchRoutes.Notices, ServiceLifetime.Singleton);
        builder.Services.AddDfuiPage<NoticeDetailPage, NoticeDetailViewModel>(WorkbenchRoutes.Detail);
        builder.Services.AddDfuiPage<SettingsPage, SettingsViewModel>(WorkbenchRoutes.Settings, ServiceLifetime.Singleton);
        builder.Services.AddDfuiWindow<MainWindow>();
        builder.Services.AddDfuiWindow<TelemetryWindow>(ServiceLifetime.Transient);

        // Automatically initializes DFUI Industrial.xaml resources & global theme/accent before window creation
        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var logger = _lifecycle.GetRequiredService<ILogger<App>>();
        try
        {
            if (!await _lifecycle.UseSingleInstance())
            {
                await _lifecycle.DisposeAsync();
                Exit();
                return;
            }

            _lifecycle.ActivationRedirected += (_, activation) =>
            {
                int argumentLength = (activation.Data as Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs)?.Arguments?.Length ?? 0;
                logger.LogInformation("Primary workbench received a redirected activation of kind {Kind} with {ArgumentLength} argument characters",
                    activation.Kind, argumentLength);
            };
            var mainWindow = _lifecycle.LaunchWindow<MainWindow>(
                onWindowStarted: (window, token) => window.LoadAsync(token),
                onHostStartFailed: (window, _) => window.ReportHostFailure());
            mainWindow.StartupRequested -= _lifecycle.RunStartupAsync;
            mainWindow.StartupRequested += _lifecycle.RunStartupAsync;
        }
        catch (Exception error)
        {
            logger.LogCritical(error, "The DFUI workbench could not launch");
            await _lifecycle.DisposeAsync();
            Exit();
        }
    }
}
