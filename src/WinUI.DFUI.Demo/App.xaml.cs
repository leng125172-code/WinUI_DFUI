// ============================================================================
// 文件名称 / File Name   : App.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 Demo App 的界面状态和数据绑定。
//                          Coordinates view state and data binding for Demo App in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Demo App。
//                          Map view data and interaction results to Demo App.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Demo 中组织 Demo App 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for Demo App in Demo.</para>
/// </summary>
public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;

    /// <summary>
    /// 由当前实例的 <c>_lifecycle.Host</c> 计算，读取时以 App 的状态为准。
    /// <para>Derived from <c>_lifecycle.Host</c> in the current App context.</para>
    /// </summary>
    public IHost Host => _lifecycle.Host;

    /// <summary>
    /// 为 App 约定 Get Service 的调用边界，依据组件调用与数据传递的当前状态处理。
    /// <para>Defines the get service operation for component calls and data flow within App.</para>
    /// </summary>
    /// <typeparam name="T">约束 GetService 所用的 T 类型。 / Type used for the T contract in GetService.</typeparam>
    /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get service.</returns>
    public static T GetService<T>() where T : notnull =>
        ((App)Current)._lifecycle.GetRequiredService<T>();

    /// <summary>
    /// 载入 App 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for App. Access named elements only after initialization.</para>
    /// </summary>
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

    /// <inheritdoc />
    /// <remarks>
    /// 处理框架启动回调，按应用生命周期初始化窗口和所需服务。
    /// <para>Handles application activation and prepares the window and its services.</para>
    /// </remarks>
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
