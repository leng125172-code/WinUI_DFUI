using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;
// #if (with-communication)
using DFUI_APP_NAMESPACE.Communication;
// #endif
// #if (with-sqlite)
using WinUI.DFUI.Storage;
// #endif

namespace DFUI_APP_NAMESPACE;

public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;

    public App()
    {
        InitializeComponent();
        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            // Independent of the localized display name; generated uniquely for this app.
            options.AppId = "Dfui.Workbench.781c71db-3481-4807-8a23-911d83c2ee7a";
            options.DisplayName = "DfuiWorkbench";
        });
        builder.Services.AddDfuiControls();
        builder.Services.AddDfuiLogBuffer();
        // #if (with-communication)
        builder.Services.AddTemplateCommunication();
        // #endif
        builder.Services.AddDfuiTask<SampleTask>("sample.task");
        builder.Services.AddDfuiPage<Pages.HomePage>("home");
        builder.Services.AddDfuiPage<Pages.MonitorPage>("monitor");
        builder.Services.AddDfuiWindow<MainWindow>();
        // #if (with-sqlite)
        builder.AddDfuiSqlite();
        builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        // #endif
        builder.Services.AddDfuiPage<Pages.SettingsPage>("settings");
        // #if (with-auth)
        builder.Services.AddDfuiAuthenticator<WorkbenchAuthenticator>();
        // #endif
        // With authentication enabled, connect WorkbenchAuthenticator to your identity provider.
        // The supplied adapter rejects every account until you implement it.
        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            if (!await _lifecycle.UseSingleInstance())
            {
                await _lifecycle.DisposeAsync();
                Exit();
                return;
            }
            await _lifecycle.LaunchWindowAsync<MainWindow>(
                onWindowStarted: (window, token) => window.StartAsync(token),
                onHostStartFailed: (window, _) => window.ShowStartupFailure());
        }
        catch (Exception error)
        {
            _lifecycle.GetRequiredService<ILogger<App>>().LogCritical(error, "Application launch failed");
            await _lifecycle.DisposeAsync();
            Exit();
        }
    }
}
