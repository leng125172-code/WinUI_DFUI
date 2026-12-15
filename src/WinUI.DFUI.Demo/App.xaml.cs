using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Modules;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Demo;

public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;

    public IHost Host => _lifecycle.Host;

    public static T GetService<T>() where T : notnull =>
        ((App)Current)._lifecycle.GetRequiredService<T>();

    public App()
    {
        string? requestedLanguage = Environment.GetCommandLineArgs()
            .FirstOrDefault(argument => argument.StartsWith("--dfui-language=", StringComparison.OrdinalIgnoreCase))?
            .Split('=', 2)[1];
#if DFUI_DEMO_ACCEPTANCE
        requestedLanguage ??= Environment.GetEnvironmentVariable("DFUI_DEMO_ACCEPTANCE_LANGUAGE");
#endif
        string dataDirectory = Environment.GetEnvironmentVariable("DfuiStorage__DataDirectory")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WinUI.DFUI.Demo");
        var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
        {
            options.AppId = "WinUI.DFUI.Demo";
            options.DefaultTheme = DfuiThemeMode.Light;
            options.AccentColor = DfuiAccentPresets.SignalYellow;
            options.AutoLoadThemeResources = true;
        });
        builder.Services.AddDfuiLanguageResources(typeof(App).Assembly, "Dfui.Demo.",
            Path.Combine(dataDirectory, "ui-language.txt"), requestedLanguage);
        builder.Services.Configure<DfuiHostOptions>(options => options.DisplayName = DemoText.Get("AppDisplayName"));
        InitializeComponent();

        builder.AddDfuiSqlite();
        builder.Services.AddDfuiDiagnosticsBundles();
        builder.Services.Configure<DemoOptions>(builder.Configuration.GetSection("Demo"));
        builder.Services.AddDfuiModule<WorkbenchModule>();

        // Automatically initializes DFUI Industrial.xaml resources & global theme/accent before window creation
        _lifecycle = new DfuiHostLifecycle(builder.Build(), this);
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        var logger = _lifecycle.GetRequiredService<ILogger<App>>();
        try
        {
            string? instanceKey = null;
#if DFUI_DEMO_ACCEPTANCE
            // Acceptance builds use their own activation namespace so an interactive test
            // cannot redirect activation to the user's retained ordinary Demo.
            if (Environment.GetEnvironmentVariable("DFUI_DEMO_ACCEPTANCE_INSTANCE_KEY") is { } testKey)
            {
                if (!Guid.TryParseExact(testKey, "N", out var identity))
                    throw new ArgumentException("The acceptance instance key must be a GUID in N format.");
                instanceKey = "WinUI.DFUI.Demo.Acceptance." + identity.ToString("N");
            }
#endif
            if (!await _lifecycle.UseSingleInstance(instanceKey))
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
            var mainWindow = await _lifecycle.LaunchWindowAsync<MainWindow>(
                onWindowStarted: (window, token) => window.LoadAsync(token),
                onHostStartFailed: (window, _) => window.ReportHostFailure());
#if DFUI_DEMO_ACCEPTANCE
            CachedThemeObserver.Attach(mainWindow);
#endif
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
