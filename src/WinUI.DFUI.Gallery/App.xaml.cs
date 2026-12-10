using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Gallery.Pages;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Gallery.Communication;

namespace WinUI.DFUI.Gallery;

public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;
    public App()
    {
        InitializeComponent();
        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            options.AppId = "WinUI.DFUI.Gallery";
            options.DisplayName = "DFUI Gallery";
        });
        builder.Services.AddDfuiControls();
        builder.Services.AddDfuiLogBuffer();
        builder.Services.AddDfuiDiagnosticsBundles();
        builder.AddDfuiSqlite();
        builder.Services.Configure<DfuiSqliteOptions>(o => o.EnableAuditHashChain = true);
        builder.AddDfuiWritableOptions<GallerySampleOptions>("GallerySample");
        builder.Services.AddDfuiSqliteAudit();
        builder.Services.AddDfuiAuthenticator<GalleryAuthenticator>();
        builder.Services.Configure<DfuiAuthorizationOptions>(o => o.Grant(DfuiRole.Engineer, "Parameters.Write"));
        builder.Services.AddSingleton<GallerySession>();
        builder.Services.AddDfuiTask<GalleryTask>("gallery.task");
        builder.Services.AddGalleryCommunicationSimulation();
        builder.Services.AddDfuiPage<GalleryHomePage>("home");
        builder.Services.AddDfuiPage<GallerySamplePage>("sample");
        builder.Services.AddDfuiPage<GalleryCommunicationSimulationPage>("communication-simulation");
        builder.Services.AddDfuiWindow<MainWindow>();
        builder.Services.AddDfuiWindow<GalleryExperienceWindow>(ServiceLifetime.Transient);
        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        try
        {
            if (!await _lifecycle.UseSingleInstance())
            { await _lifecycle.DisposeAsync(); Exit(); return; }
            await _lifecycle.LaunchWindowAsync<MainWindow>(
                onWindowStarted: (window, token) => window.StartAsync(token));
        }
        catch (Exception error)
        {
            _lifecycle.GetRequiredService<ILogger<App>>().LogCritical(error, "Gallery launch failed");
            await _lifecycle.DisposeAsync(); Exit();
        }
    }
}
