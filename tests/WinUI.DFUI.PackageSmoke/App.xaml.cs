// ============================================================================
// 文件名称 / File Name   : App.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 检查受限宽度下标题的实际换行及操作区 / Check title wrapping next to actions at a constrained width
//                          2026-12-29 Codex 测量登录标题在图标旁的可见范围 / Measure sign-in titles beside the logo
//                          2026-12-29 Codex 逐次核对扫码入口提示 / Verify scan actions in both directions
//                          2026-12-30 Codex 检查高行中状态点与标签的中心 / Check the badge centers in a tall row
// 功能说明 / Description : 验证 PackageSmoke App 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for PackageSmoke App.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，补充说明和标题模板检查 / Documentation and title template check
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Globalization;
using Rectangle = Microsoft.UI.Xaml.Shapes.Rectangle;
using Windows.UI;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
#if SMOKE_DIAGNOSTICS
using WinUI.DFUI.Diagnostics;
#endif
using Windows.Foundation;
using Windows.Storage.Streams;
#if SMOKE_CONTROLS
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Controls;
#endif

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 PackageSmoke App 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within PackageSmoke App.</para>
/// </summary>
public partial class App : Application
{
    private readonly DfuiHostLifecycle _lifecycle;
    private readonly string? _shutdownMode = Environment.GetEnvironmentVariable("DFUI_SMOKE_SHUTDOWN");
    private readonly string? _navigationSoakResults = ModeResultsDirectory("--navigation-soak");
    private readonly string? _startupThemeResults = ModeResultsDirectory("--startup-theme");
    private readonly string? _packageSmokeResults = ModeResultsDirectory("--package-smoke");
    private readonly string? _controlLabResults = ModeResultsDirectory("--control-lab");
    private readonly string? _activityLocalizationResults = ModeResultsDirectory("--activity-localization");

    /// <summary>
    /// 载入 App 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for App. Access named elements only after initialization.</para>
    /// </summary>
    public App()
    {
        ApplicationLanguages.PrimaryLanguageOverride = Environment.GetEnvironmentVariable("DFUI_SMOKE_LANGUAGE") ?? "en-US";
        InitializeComponent();
        if (_packageSmokeResults is not null) Directory.CreateDirectory(_packageSmokeResults);
        if (_controlLabResults is not null) Directory.CreateDirectory(_controlLabResults);
        _lifecycle = CreateHost("First");
    }

    private DfuiHostLifecycle CreateHost(string name)
    {
        var builder = DfuiHost.CreateApplicationBuilder(configure: options => options.AppId = "WinUI.DFUI.PackageSmoke." + name);
        string data = Path.Combine(_activityLocalizationResults ?? _controlLabResults ?? _packageSmokeResults ?? _startupThemeResults ?? _navigationSoakResults ?? Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, name);
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = data);
        if (_startupThemeResults is not null)
        {
            builder.Services.Configure<DfuiHostOptions>(options => options.DefaultTheme = DfuiThemeMode.Light);
            builder.Services.Replace(ServiceDescriptor.Singleton<IDfuiConfigStore>(new StartupThemeConfigStore()));
        }
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_PLACEMENT") == "true")
            builder.Services.Configure<DfuiWindowPlacementOptions>(options => options.SaveDelay = TimeSpan.FromSeconds(30));
#if SMOKE_CONTROLS
        if (_controlLabResults is not null || Environment.GetEnvironmentVariable("DFUI_SMOKE_CONTROL_LAB") == "true")
            builder.Services.AddDfuiAuthenticator<WinUI.DFUI.Demo.DemoAuthenticator>();
        else
#endif
            builder.Services.AddDfuiAuthenticator<SmokeAuthenticator>();
        builder.Services.AddSingleton<NavigationProbeLog>();
        builder.Services.AddDfuiWindow<PlacementProbeWindow>();
        builder.Services.AddDfuiWindow<PlacementChildWindow>(ServiceLifetime.Transient);
        builder.Services.AddDfuiPage<NavigationProbePage, NavigationProbeViewModel>("List", ServiceLifetime.Singleton);
        builder.Services.AddDfuiPage<NavigationProbeDetailPage, NavigationProbeDetailViewModel>("Detail");
        if (_shutdownMode is not null)
        {
            builder.Services.AddSingleton<ShutdownProbeService>();
            builder.Services.AddHostedService(provider => provider.GetRequiredService<ShutdownProbeService>());
            builder.Services.AddSingleton<IDfuiWindowContribution, ShutdownWindowContribution>();
        }
#if SMOKE_SQLITE
        builder.AddDfuiSqlite();
        builder.Services.AddDfuiSqliteAudit();
#if SMOKE_DIAGNOSTICS
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_DIAGNOSTICS") == "true")
            builder.Services.Configure<DfuiSqliteOptions>(options => options.EnableAuditHashChain = true);
#endif
#endif
#if SMOKE_DIAGNOSTICS
        builder.Services.AddDfuiDiagnosticsBundles().AddDfuiDiagnosticsBundles();
        builder.Services.AddSingleton<IDfuiDiagnosticsSource, NativeDiagnosticsProbe>();
#endif
#if SMOKE_CONTROLS
        builder.Services.AddDfuiControls().AddDfuiControls();
        if (_activityLocalizationResults is not null) builder.Services.AddDfuiTask<ActivityLocalizationTask>("activity.localization");
        if (_controlLabResults is not null || Environment.GetEnvironmentVariable("DFUI_SMOKE_CONTROL_LAB") == "true")
        {
            builder.Services.AddDfuiTask<WinUI.DFUI.Demo.DemoExportTask>("demo.export");
            builder.Services.AddDfuiPage<WinUI.DFUI.Gallery.Samples.Legacy.Pages.ControlLabPage>("ControlLab", ServiceLifetime.Singleton);
            builder.Services.AddDfuiPage<NavigationProbePage>("Overview");
            WinUI.DFUI.Logging.DfuiLogRegistration.AddDfuiLogBuffer(builder.Services);
            builder.Services.Configure<DfuiAuthorizationOptions>(o => o.Grant(DfuiRole.Engineer, "Parameters.Write"));
        }
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_SHORTCUTS") == "true" || Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_COMMERCIAL") == "true")
        {
            builder.Services.AddDfuiPage<ShortcutPageA, ShortcutProbeViewModel>("ShortcutA", ServiceLifetime.Singleton);
            builder.Services.AddDfuiPage<ShortcutPageB, ShortcutProbeViewModel>("ShortcutB", ServiceLifetime.Singleton);
        }
        builder.Services.AddSingleton<SmokeReviewAudit>();
        builder.Services.AddSingleton<IDfuiReAuthAuditSink>(provider => provider.GetRequiredService<SmokeReviewAudit>());
        if (Environment.GetEnvironmentVariable("DFUI_SMOKE_CAPABILITIES") == "true")
        {
            builder.Services.AddSingleton<CapabilityState>();
            builder.Services.AddDfuiTask<CapabilityWaitTask>("capability.wait");
        }
        builder.Services.Configure<DfuiAuthorizationOptions>(options => options.Grant(
            DfuiRole.Engineer, name == "First" ? "Recipe.Edit" : "Alarm.Ack"));
#endif
        return new DfuiHostLifecycle(builder.Build(), this);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 处理框架启动回调，按应用生命周期初始化窗口和所需服务。
    /// <para>Handles application activation and prepares the window and its services.</para>
    /// </remarks>
    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        string report = Path.Combine(_activityLocalizationResults ?? _controlLabResults ?? _packageSmokeResults ?? _startupThemeResults ?? _navigationSoakResults ?? Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "result.json");
        try
        {
#if !SMOKE_CONTROLS
            if (_activityLocalizationResults is not null)
            {
                WriteReport(report, new { Result = "FAIL", Error = "--activity-localization requires SmokeControls=true." });
                Exit(); return;
            }
            if (_controlLabResults is not null)
            {
                WriteReport(report, new { Result = "FAIL", Error = "--control-lab requires a SmokeControls=true build." });
                Exit();
                return;
            }
#endif
            if (_startupThemeResults is not null) { LaunchStartupThemeProbe(report); return; }
            if (_navigationSoakResults is not null) { LaunchNavigationSoak(report); return; }
#if SMOKE_DIAGNOSTICS
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_DIAGNOSTICS") == "true") { LaunchDiagnostics(report); return; }
#endif
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_PLACEMENT") == "true")
            {
                await LaunchPlacements(report);
                return;
            }
#if SMOKE_CONTROLS
            if (_activityLocalizationResults is not null) { LaunchActivityLocalization(report); return; }
            if (_controlLabResults is not null || Environment.GetEnvironmentVariable("DFUI_SMOKE_CONTROL_LAB") == "true") { LaunchControlLab(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_A1_DIALOGS") == "true") { LaunchA1Dialogs(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_WORKSPACE") == "true") { LaunchWorkspace(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_STEPS") == "true") { LaunchSteps(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_LED_MATRIX") == "true") { LaunchLedMatrix(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_GAUGE") == "true") { LaunchGauge(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_NUMPAD") == "true") { LaunchNumPad(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_SHORTCUTS") == "true") { LaunchShortcuts(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_SYSTEM_THEME") == "true"
                || Environment.GetEnvironmentVariable("DFUI_SMOKE_LIVE_DPI") == "true") { LaunchLiveSystemTheme(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_TAB_SHORTCUTS") == "true") { LaunchTabShortcuts(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_PARAMETERS") == "true") { LaunchParameters(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_TRENDS") == "true") { LaunchTrends(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_CONFIRMATION") == "true") { LaunchConfirmation(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_ALARM_BANNER") == "true") { LaunchAlarmBanner(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_ALARMS") == "true") { LaunchAlarms(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_LOGS") == "true") { LaunchLogs(report); return; }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_TABLE") == "true")
            {
                LaunchTable(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_FORM") == "true")
            {
                LaunchForm(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_TREE") == "true")
            {
                LaunchTree(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_DATA_LIST") == "true")
            {
                LaunchDataList(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_PAGINATION") == "true")
            {
                LaunchPagination(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_NAVIGATION") == "true")
            {
                LaunchNavigation(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_POPUPS") == "true")
            {
                LaunchPopups(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_FEEDBACK") == "true")
            {
                LaunchFeedback(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_NATIVE_INPUTS") == "true")
            {
                LaunchNativeInputs(report);
                return;
            }
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_CAPABILITIES") == "true")
            {
                LaunchCapabilities(report);
                return;
            }
#endif
            if (Environment.GetEnvironmentVariable("DFUI_SMOKE_INSTANCE_KEY") is { } instanceKey)
                await LaunchInstanceProbeAsync(report, instanceKey);
            else if (Environment.GetEnvironmentVariable("DFUI_SMOKE_XAML_FAULT") is { } xamlFault)
                LaunchXamlFaultProbe(report, xamlFault);
            else if (_shutdownMode is { } mode)
                LaunchShutdownProbe(report, mode);
            else
                Launch(report);
        }
        catch (Exception error)
        {
            WriteReport(report, new { Result = "FAIL", Error = error.ToString() });
        }
    }

    private async Task LaunchInstanceProbeAsync(string report, string key)
    {
        var original = AppInstance.GetCurrent().GetActivatedEventArgs();
        bool expectPrimary = Environment.GetEnvironmentVariable("DFUI_SMOKE_INSTANCE_ROLE") == "primary";
        bool ownsKey = await _lifecycle.UseSingleInstance(key);
        if (!ownsKey)
        {
            WriteReport(report, new
            {
                Result = expectPrimary ? "FAIL" : "Redirected",
                Arguments = (original.Data as Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs)?.Arguments,
                Tokens = Environment.GetCommandLineArgs()[1..]
            });
            await _lifecycle.DisposeAsync();
            Exit();
            return;
        }

        Require(expectPrimary, "A secondary process unexpectedly acquired the activation key.");
        string directory = Path.GetDirectoryName(report)!;
        string attemptedPath = Path.Combine(directory, "attempted.json");
        int attempted = 0;
        var deliveries = new List<object>();
        _lifecycle.ActivationRedirected += (_, _) =>
        {
            WriteReport(attemptedPath, new { Count = ++attempted });
            throw new InvalidOperationException("DFUI activation observer fixture");
        };
        _lifecycle.ActivationRedirected += (_, activation) =>
        {
            var primary = _lifecycle.MainWindow;
            deliveries.Add(new
            {
                Kind = activation.Kind.ToString(),
                Arguments = (activation.Data as Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs)?.Arguments,
                OnUi = primary?.DispatcherQueue.HasThreadAccess == true,
                HasWindow = primary is not null
            });
            WriteReport(report, new { Result = "Observed", Deliveries = deliveries });
        };
        File.WriteAllText(Path.Combine(directory, "claimed"), "");
        string release = Path.Combine(directory, "allow-window");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        while (!File.Exists(release))
            await Task.Delay(35, timeout.Token);

        var window = new Window { Title = "DFUI Single-Instance Probe", Content = new TextBlock { Text = key } };
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, _) =>
        {
            File.WriteAllText(Path.Combine(directory, "window-ready"), "");
            return Task.CompletedTask;
        });
    }

    private void LaunchXamlFaultProbe(string report, string mode)
    {
        const string xamlFault = "DFUI native WinUI click fixture";
        var trigger = new Button { Content = "Raise WinUI test fault", IsEnabled = false };
        AutomationProperties.SetAutomationId(trigger, "ThrowWinUiFault");
        trigger.Click += (_, _) =>
        {
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(report)!, "native-click-received"), xamlFault);
            throw new InvalidOperationException(xamlFault);
        };
        var window = new Window { Title = "DFUI WinUI Exception Probe", Content = trigger };

        int factoryCalls = 0;
        bool loggedBeforeFactory = false;
        if (mode != "default")
        {
            _lifecycle.UseFatalErrorPage(_ =>
            {
                factoryCalls++;
                string logs = Path.Combine(Path.GetDirectoryName(report)!, "First", "logs");
                loggedBeforeFactory = Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*.jsonl").SelectMany(File.ReadLines)
                    .Any(line => line.Contains("WinUI.UnhandledException", StringComparison.Ordinal) && line.Contains(xamlFault, StringComparison.Ordinal));
                if (mode == "factory-fault")
                    throw new InvalidOperationException("DFUI error-page factory fixture");

                var page = new TextBlock { Text = "DFUI terminal error page" };
                AutomationProperties.SetAutomationId(page, "DfuiTerminalErrorPage");
                return page;
            });
        }

        UnhandledException += (_, error) => WriteReport(report, new
        {
            Result = "EventObserved", Mode = mode, error.Handled, error.Message, ExceptionMessage = error.Exception?.Message,
            FactoryCalls = factoryCalls, LoggedBeforeFactory = loggedBeforeFactory
        });
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, _) =>
        {
            trigger.IsEnabled = true;
            return Task.CompletedTask;
        });
    }

    private void LaunchShutdownProbe(string report, string mode)
    {
        _lifecycle.InitializeResources(this);
        var probe = _lifecycle.GetRequiredService<ShutdownProbeService>();
        var contribution = _lifecycle.Host.Services.GetServices<IDfuiWindowContribution>().OfType<ShutdownWindowContribution>().Single();
        var windowManager = _lifecycle.WindowManager;
        var window = new Window { Title = "DFUI Shutdown Probe", Content = new TextBlock { Text = mode, Tag = "primary" } };
        var dispatcher = window.DispatcherQueue;
        bool startupRan = false;
        bool secondaryClosed = false;
        int cancellationCallbacks = 0;
        string? startupFailure = null;
        window.Closed += (_, _) =>
        {
            bool expectedWindows = mode == "startup" ? !startupRan : startupRan && secondaryClosed;
            bool closedOnUi = dispatcher.HasThreadAccess;
            string[] expectedContributionEvents = mode == "startup"
                ? ["attach:primary", "detach:primary", "dispose"]
                : ["attach:primary", "attach:secondary", "detach:secondary", "detach:primary", "dispose"];
            bool contributionDetached = contribution.Events.SequenceEqual(expectedContributionEvents) && contribution.DetachOnUi;
            bool managedWindowsDetached = windowManager.PrimaryWindow is null && windowManager.Windows.Count == 0;
            bool passed = startupFailure is null && expectedWindows && closedOnUi && probe.StopCalls == 1 && probe.StopCompleted
                && contributionDetached && managedWindowsDetached;
#if SMOKE_SQLITE
            passed &= probe.SignOutPersisted;
#endif
            bool cancellationFaultLogged = false;
            if (mode == "callback")
            {
                string logs = Path.Combine(Path.GetDirectoryName(report)!, "First", "logs");
                cancellationFaultLogged = Directory.Exists(logs) && Directory.EnumerateFiles(logs, "*.jsonl")
                    .SelectMany(File.ReadLines).Any(line => line.Contains("DFUI shutdown callback fixture", StringComparison.Ordinal));
                passed &= cancellationCallbacks == 2 && cancellationFaultLogged;
            }
            WriteReport(report, new
            {
                Result = passed ? "PASS" : "FAIL", Mode = mode, StartupRan = startupRan, SecondaryClosed = secondaryClosed,
                ClosedOnUi = closedOnUi, probe.StopCalls, probe.StopCompleted, probe.SignOutPersisted,
                ContributionDetachedBeforeDispose = contributionDetached, ContributionEvents = contribution.Events,
                ManagedWindowsDetached = managedWindowsDetached,
                CancellationCallbacks = cancellationCallbacks, CancellationFaultLogged = cancellationFaultLogged, Error = startupFailure
            });
        };
        if (mode == "closed-fault")
        {
            const string closedFault = "DFUI Window.Closed fault fixture";
            string directory = Path.GetDirectoryName(report)!;
            _lifecycle.UseFatalErrorPage(_ =>
            {
                File.WriteAllText(Path.Combine(directory, "fatal-page-requested"), closedFault);
                return new TextBlock { Text = closedFault };
            });
            UnhandledException += (_, error) =>
            {
                if (error.Exception?.Message != closedFault)
                    return;
                error.Handled = true;
                File.WriteAllText(Path.Combine(directory, "close-fault-observed"), closedFault);
            };
            window.Closed += (_, _) =>
            {
                File.WriteAllText(Path.Combine(directory, "close-fault-raised"), closedFault);
                throw new InvalidOperationException(closedFault);
            };
        }
        _lifecycle.LaunchWindow(window, onWindowStarted:
#if SMOKE_SQLITE
        async
#endif
        (startedWindow, token) =>
        {
            startupRan = true;
#if SMOKE_SQLITE
            await _lifecycle.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { }, token);
            var auth = _lifecycle.GetRequiredService<IDfuiAuthService>();
            Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "ShutdownFixture", "fixture"), token)).Succeeded,
                "The shutdown fixture could not sign in.");
#endif
            var child = new Window { Title = "DFUI Shutdown Probe (secondary)", Content = new Grid { Tag = "secondary" } };
            child.Closed += (_, _) => { secondaryClosed = true; };
            windowManager.OpenSecondary(child);
            if (mode == "callback")
            {
                token.Register(() => cancellationCallbacks++);
                token.Register(() =>
                {
                    cancellationCallbacks++;
                    throw new InvalidOperationException("DFUI shutdown callback fixture");
                });
            }
            if (mode == "dispose")
            {
                Require(dispatcher.TryEnqueue(() => _ = Task.Run(async () =>
                {
                    try
                    {
                        var disposal = _lifecycle.DisposeAsync().AsTask();
                        await Task.WhenAll(disposal, _lifecycle.CloseAsync()).ConfigureAwait(false);
                    }
                    catch (Exception error)
                    {
                        WriteReport(report, new { Result = "FAIL", Mode = mode, Error = error.ToString() });
                    }
                })), "Could not schedule the caller-initiated disposal.");
            }
            else
            {
                probe.AllowShutdown();
            }
#if !SMOKE_SQLITE
            return Task.CompletedTask;
#endif
        }, onHostStartFailed: (_, error) =>
        {
            startupFailure = error.ToString();
            WriteReport(report, new { Result = "FAIL", Error = startupFailure });
        });
    }

    private void Launch(string report)
    {
        string progressLog = Path.Combine(Path.GetDirectoryName(report)!, "startup-progress.log");
        void MarkPhase(string phase) => File.AppendAllText(progressLog,
            $"{DateTimeOffset.UtcNow:O} {phase}{Environment.NewLine}");

        MarkPhase("Initialize WinUI resources");
        _lifecycle.InitializeResources(this);
        var status = new TextBlock { Text = "Starting DFUI" };
        AutomationProperties.SetAutomationId(status, "DfuiPackageSmokeStatus");
        var content = new StackPanel { Padding = new Thickness(24), Spacing = 12 };
        content.Children.Add(status);
        var window = new Window { Title = "DFUI Package Smoke", Content = content };
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                MarkPhase("Run startup tasks");
                string language = ApplicationLanguages.PrimaryLanguageOverride;
                bool chinese = language == "zh-CN";
                var startupMessages = new List<string>();
                await _lifecycle.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, message) => startupMessages.Add(message), token);
                Require(startupMessages.Contains(chinese ? "本地配置已就绪" : "Local preferences ready"),
                    "Core did not localize startup messages.");
                var auth = _lifecycle.GetRequiredService<IDfuiAuthService>();
                var prefs = _lifecycle.GetRequiredService<IDfuiConfigStore>();
                bool onDisk = File.Exists(prefs.FilePath);
                bool hasSqlite = Directory.EnumerateFiles(AppContext.BaseDirectory, "*", SearchOption.AllDirectories)
                    .Any(path => Path.GetFileName(path).Contains("sqlite", StringComparison.OrdinalIgnoreCase));
                bool hasDatabase = Directory.EnumerateFiles(Path.GetDirectoryName(prefs.FilePath)!, "*.db").Any();
#if SMOKE_SQLITE
                Require(onDisk && hasSqlite && hasDatabase, "The storage consumer did not initialize SQLite.");
                Require(startupMessages.Contains(chinese ? "SQLite 存储已就绪" : "SQLite storage ready")
                    && startupMessages.Contains(chinese ? "审计记录已就绪" : "Audit logging ready"),
                    "SQLite did not localize its startup messages.");
#else
                Require(onDisk && !hasSqlite && !hasDatabase, "Core or Controls unexpectedly initialized SQLite.");
#endif
                MarkPhase("Verify Frame navigation");
                await VerifyNavigation(content);
                MarkPhase("Verify navigation disposal");
                await VerifyNavigationDisposal(content);
                MarkPhase("Verify native accent controls");
                var nativeAccent = await VerifyNativeAccent(content, window, token);
#if SMOKE_CONTROLS
                MarkPhase("Verify Controls templates and localization");
                Require(_lifecycle.Host.Services.GetServices<IDfuiThemeContribution>().Count() == 1, "Controls registration duplicated.");
                bool dependentAnimations = Timeline.AllowDependentAnimations;
#if !SMOKE_NOTO
                Timeline.AllowDependentAnimations = false;
#endif
                bool accessDependentAnimations = Timeline.AllowDependentAnimations;
                bool outOfOrderUnload;
                try { outOfOrderUnload = await VerifyAccess(content, auth, token); }
                finally { Timeline.AllowDependentAnimations = dependentAnimations; }
                var industrial = Resources.MergedDictionaries.Single(d => d.Source?.AbsoluteUri.Contains("WinUI.DFUI.Controls") == true);
                await VerifyControlTemplates(content, industrial, _lifecycle.GetRequiredService<IDfuiThemeService>(), token);
                await VerifyShellTemplates(content, token);
                await VerifyContentTemplates(content, auth, Path.GetDirectoryName(report)!, token);
                await VerifyLocalization(content, chinese, token);
                var probe = new TextBlock { Text = "工序台 Assembly Ｍｇ１４２", Style = (Style)industrial["DfBody"] };
                content.Children.Add(probe);
                await WaitForLoaded(probe, probe, token);
                string font = probe.FontFamily.Source;
                bool hasNotoFile = File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets/Dfui/Fonts/NotoSansSC.ttf"));
#if SMOKE_NOTO
                bool hasLicense = File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets/Dfui/Fonts/NotoSansSC-OFL.txt"));
                Require(hasNotoFile && hasLicense && font.Contains("Noto Sans SC"),
                    "Noto Sans SC or its license was missing, or the style did not use the font.");
#else
                Require(!hasNotoFile && font == "Microsoft YaHei UI", "The controls-only consumer did not use the system fallback.");
#endif
                probe.Measure(new Size(1000, 1000));
                Require(probe.DesiredSize.Width > 50, "The styled text was not measured.");
                MarkPhase("Write readiness report");
                WriteReport(report, new { Result = "PASS", Language = language, LocalizedControls = true, Font = font, TextWidth = probe.DesiredSize.Width, HostsAreIsolated = true, AccessAndBindings = true, AccessDependentAnimations = accessDependentAnimations, OutOfOrderUnload = outOfOrderUnload, TemplatesAndToolkit = true, ShellTemplates = true, ContentTemplates = true, FrameNavigation = true, NavigationDisposalDuringTransition = true, NativeAccent = nativeAccent });
#else
                MarkPhase("Verify authentication");
                Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "CoreFixture", "fixture"), token)).Succeeded, "Core authentication failed.");
#if SMOKE_SQLITE
                MarkPhase("Flush SQLite audit");
                auth.SignOut();
                await _lifecycle.GetRequiredService<IDfuiSqliteStore>().FlushAsync(token);
                MarkPhase("Read SQLite audit");
                var events = await _lifecycle.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync(cancellationToken: token);
                Require(events.Any(entry => entry.Action == "SignOut" && entry.Detail == (chinese ? "会话已退出" : "Session signed out")),
                    "SQLite did not localize the audit detail.");
#endif
                Require(Resources.MergedDictionaries.All(dictionary => dictionary.Source?.AbsoluteUri.Contains("WinUI.DFUI.Controls") != true),
                    "The core-only app loaded industrial resources.");
                Require(!File.Exists(Path.Combine(AppContext.BaseDirectory, "WinUI.DFUI.Controls.dll")), "Controls shipped with Core.");
                var native = new Button { Content = "Native WinUI only" };
                content.Children.Add(native);
                MarkPhase("Write readiness report");
                WriteReport(report, new { Result = "PASS", Language = language, NativeWinUi = true, JsonPreferences = onDisk, LocalizedSqlite = hasSqlite, FrameNavigation = true, NavigationDisposalDuringTransition = true, NativeAccent = nativeAccent });
#endif
                status.Text = "DFUI PACKAGE SMOKE PASSED";
            }
            catch (Exception error)
            {
                WriteReport(report, new { Result = "FAIL", Error = error.ToString() });
                status.Text = "DFUI PACKAGE SMOKE FAILED";
            }
        });
    }

    private async Task VerifyNavigation(Panel root)
    {
        var factory = _lifecycle.GetRequiredService<IDfuiNavigationServiceFactory>();
        var pages = _lifecycle.GetRequiredService<IDfuiPageFactory>();
        var log = _lifecycle.GetRequiredService<NavigationProbeLog>();
        var frame = new Frame();
        var secondFrame = new Frame();
        root.Children.Add(frame);
        root.Children.Add(secondFrame);
        using var navigation = factory.Create(frame);
        using var other = factory.Create(secondFrame);
        Require(ReferenceEquals(navigation, factory.Create(frame)), "A Frame received two navigation services.");

        var list = pages.CreatePage<NavigationProbePage>();
        Require(list.DataContext is NavigationProbeViewModel, "The typed page factory did not bind its ViewModel.");
        Require(await Task.Run(() => navigation.NavigateAsync("List", "initial")), "Worker-thread navigation failed.");
        Require(ReferenceEquals(list, navigation.CurrentView) && !frame.CanGoBack, "The first route did not display its DI page.");
        list.Input.Text = "retained";
        Require(await navigation.NavigateAsync("Detail", "record-7", new(SelectionKey: "List")), "Detail navigation failed.");
        var detail = navigation.CurrentView as NavigationProbeDetailPage;
        Require(detail?.DataContext is NavigationProbeDetailViewModel model && Equals(model.Parameter, "record-7") &&
            detail.RequestedTheme == ElementTheme.Dark && list.RequestedTheme == ElementTheme.Default &&
            navigation.Current?.SelectionKey == "List" && frame.BackStackDepth == 1,
            "The detail route did not preserve its explicit theme, parameter, selection key and native history.");
        Require(await other.NavigateAsync("Detail", "record-8"), "Independent Frame could not navigate.");
        Require(other.CurrentView is NavigationProbeDetailPage independent && !ReferenceEquals(independent, detail) &&
            independent.DataContext is NavigationProbeDetailViewModel otherModel && Equals(otherModel.Parameter, "record-8") &&
            secondFrame.BackStackDepth == 0 && frame.BackStackDepth == 1,
            "Transient views, view models or history leaked between Frames.");
        Require(navigation.GoBack() && navigation.Current is { Mode: NavigationMode.Back, Parameter: "initial" } &&
            ReferenceEquals(navigation.CurrentView, list) && list.Input.Text == "retained",
            "Frame back navigation did not restore the original view and state.");
        Require(log.Events.Take(6).SequenceEqual(new[] { "activate:initial", "enter:initial", "leave:initial",
            "deactivate:initial", "activate:initial", "enter:initial" }),
            "The view and ViewModel did not receive ordered navigation callbacks.");

        try
        {
            await navigation.NavigateAsync("Unknown");
            throw new InvalidOperationException("An unknown route succeeded.");
        }
        catch (KeyNotFoundException)
        {
            Require(ReferenceEquals(navigation.CurrentView, list), "Route lookup failure changed the active page.");
        }

        frame.Navigating += CancelNavigation;
        try
        {
            Require(!await navigation.NavigateAsync("Detail", "canceled") && ReferenceEquals(navigation.CurrentView, list),
                "A canceled Frame transition changed the active route.");
        }
        finally { frame.Navigating -= CancelNavigation; }

        for (int index = 0; index < 35; index++)
            Require(await navigation.NavigateAsync("Detail", index), "A valid detail route could not be opened.");
        Require(frame.BackStackDepth == 32, "Navigation history exceeded its entry limit.");
        Require(await navigation.NavigateAsync("List", options: new(ResetHistory: true)) && !frame.CanGoBack,
            "Top-level navigation did not reset the Frame history.");
        navigation.Dispose();
        Require(log.Events.LastOrDefault() == "deactivate:", "Disposing navigation did not deactivate its active ViewModel.");
        Require(await other.NavigateAsync("Detail", "record-9") && secondFrame.BackStackDepth == 1,
            "The second Frame did not build its own history.");
        secondFrame.Navigating += CancelNavigation;
        try
        {
            Require(!await other.NavigateAsync("Detail", "cancel before close"), "A canceled route reported success on the second Frame.");
        }
        finally { secondFrame.Navigating -= CancelNavigation; }
        other.Dispose();
        Require(!other.CanGoBack && other.CurrentView is null, "Disposing after cancellation retained the active view.");
        root.Children.Remove(frame);
        root.Children.Remove(secondFrame);
    }

    private static void CancelNavigation(object sender, NavigatingCancelEventArgs args) => args.Cancel = true;

    private async Task VerifyNavigationDisposal(Panel root)
    {
        var factory = _lifecycle.GetRequiredService<IDfuiNavigationServiceFactory>();
        var log = _lifecycle.GetRequiredService<NavigationProbeLog>();
        foreach (bool goBack in new[] { false, true })
        {
            var frame = new Frame();
            root.Children.Add(frame);
            using var navigation = factory.Create(frame);
            try
            {
                Require(await navigation.NavigateAsync("List", "first"), "Could not start the navigation disposal fixture.");
                if (goBack)
                    Require(await navigation.NavigateAsync("List", "second"), "Could not set up the back stack.");

                string leaving = goBack ? "second" : "first";
                string entering = goBack ? "first" : "second";
                log.Events.Clear();
                log.Leaving = context =>
                {
                    if (Equals(context.Parameter, leaving))
                    {
                        log.Events.Add("dispose");
                        navigation.Dispose();
                    }
                };
                navigation.Navigated += (_, context) => log.Events.Add($"navigated:{context.Parameter}");

                bool committed = goBack ? navigation.GoBack() : await navigation.NavigateAsync("List", "second");
                string[] expected =
                [
                    $"leave:{leaving}", "dispose", $"deactivate:{leaving}", $"activate:{entering}",
                    $"enter:{entering}", $"navigated:{entering}", $"leave:{entering}", $"deactivate:{entering}"
                ];
                Require(log.Events.SequenceEqual(expected),
                    $"Disposal during {(goBack ? "back" : "forward")} navigation left an unbalanced lifecycle: {string.Join(", ", log.Events)}.");
                Require(committed && navigation.Current is null && navigation.CurrentView is null && !navigation.CanGoBack,
                    "Disposing after a committed transition did not clear its navigation state.");
                Require(frame.Content is DfuiFramePage { Content: null },
                    "Disposing after a committed transition did not detach the view from its Frame page.");
            }
            finally
            {
                log.Leaving = null;
                root.Children.Remove(frame);
            }
        }
    }

    private async Task<string[]> VerifyNativeAccent(StackPanel root, Window window, CancellationToken token)
    {
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        var originalMode = theme.CurrentMode;
        var originalAccent = theme.AccentColor;
        var panel = new StackPanel { Width = 220, HorizontalAlignment = HorizontalAlignment.Left, Spacing = 8 };
        var toggle = new ToggleSwitch { IsOn = true, OnContent = "On", OffContent = "Off" };
        var check = new CheckBox { IsChecked = true, Content = "Selected" };
        var progress = new ProgressBar { Value = 65 };
        var slider = new Slider { Value = 62 };
        var combo = new ComboBox { MinWidth = 160 };
        combo.Items.Add("First");
        combo.Items.Add("Second");
        combo.SelectedIndex = 0;
        foreach (var control in new Control[] { toggle, check, progress, slider, combo })
            panel.Children.Add(control);
        string[] shadeKeys = ["SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2",
            "SystemAccentColorLight3", "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3"];
        var swatches = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var key in shadeKeys)
        {
            swatches.Children.Add((Rectangle)XamlReader.Load($$"""
                <Rectangle xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Width="16" Height="16">
                    <Rectangle.Fill><SolidColorBrush Color="{ThemeResource {{key}}}" /></Rectangle.Fill>
                </Rectangle>
                """));
        }
        panel.Children.Add(swatches);
        root.Children.Add(panel);
        var report = new List<string>();

        try
        {
            bool rejected = await Task.Run(() =>
            {
                try { theme.SetAccentColor(DfuiAccentPresets.SafetyOrange); return false; }
                catch (InvalidOperationException) { }
                try { theme.SetTheme(DfuiThemeMode.Dark); return false; }
                catch (InvalidOperationException) { return true; }
            }, token);
            Require(rejected && theme.CurrentMode == originalMode && theme.AccentColor == originalAccent,
                "The attached theme service accepted a thread-unsafe mutation.");

            await WaitForCondition(() => slider.IsLoaded && combo.IsLoaded, token);
            foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
            {
                theme.SetTheme(mode);
                theme.SetAccentColor(DfuiAccentPresets.SafetyOrange);
                var warm = await ReadControls();
                var warmShades = ReadShades();
                theme.SetAccentColor(DfuiAccentPresets.ProtocolCyan);
                var cool = await ReadControls();
                var coolShades = ReadShades();
                string samples = $"{mode}: {string.Join(", ", warm.Zip(cool).Select(pair => $"{pair.First}→{pair.Second}"))}";
                Require(warm.Zip(cool).All(pair => pair.First.R > pair.First.B && pair.Second.B > pair.Second.R),
                    "Native control fills did not change from orange to cyan. " + samples);
                report.Add(samples);
                Require(warmShades[0] == DfuiAccentPresets.SafetyOrange && coolShades[0] == DfuiAccentPresets.ProtocolCyan
                    && warmShades.Distinct().Count() == 7 && coolShades.Distinct().Count() == 7
                    && warmShades.Zip(coolShades).All(pair => pair.First.R > pair.First.B && pair.Second.B > pair.Second.R),
                    $"Application shade resources did not update for {mode}: {string.Join(", ", warmShades)} → {string.Join(", ", coolShades)}");
            }

            var caption = Color.FromArgb(255, 95, 111, 124);
            root.Resources["DfuiCaptionForeground"] = new SolidColorBrush(caption);
            theme.SetTheme(DfuiThemeMode.Dark);
            Require(window.AppWindow.TitleBar.ButtonForegroundColor == caption, "Caption did not take its window resource override.");
            root.Resources.Remove("DfuiCaptionForeground");
            var explicitCaption = Color.FromArgb(255, 69, 91, 35);
            panel.Resources["DfuiCaptionForeground"] = new SolidColorBrush(explicitCaption);
            theme.AttachWindow(window, panel);
            try
            {
                theme.SetTheme(DfuiThemeMode.Light);
                Require(panel.RequestedTheme == ElementTheme.Light && root.RequestedTheme == ElementTheme.Dark
                    && window.AppWindow.TitleBar.ButtonForegroundColor == explicitCaption,
                    "Theme or caption updates went to Window.Content instead of the attached root.");
            }
            finally { theme.AttachWindow(window, root); }
        }
        finally
        {
            combo.IsDropDownOpen = false;
            root.Children.Remove(panel);
            theme.SetTheme(originalMode);
            theme.SetAccentColor(originalAccent);
        }

        return report.ToArray();

        Color[] ReadShades() => swatches.Children.Cast<Rectangle>().Zip(shadeKeys,
            (swatch, key) => BrushColor(swatch.Fill, key)).ToArray();

        async Task<Color[]> ReadControls()
        {
            await Task.Delay(100, token);
            Color[] colors =
            [
                BrushColor(Part<Rectangle>(toggle, "SwitchKnobBounds")?.Fill, "ToggleSwitch"),
                BrushColor(Part<Rectangle>(check, "NormalRectangle")?.Fill, "CheckBox"),
                BrushColor(Part<Rectangle>(progress, "DeterminateProgressBarIndicator")?.Fill, "ProgressBar"),
                BrushColor(Part<Rectangle>(slider, "HorizontalDecreaseRect")?.Fill, "Slider")
            ];
            combo.IsDropDownOpen = true;
            try
            {
                await WaitForCondition(() => combo.ContainerFromIndex(0) is ComboBoxItem item
                    && Part<Rectangle>(item, "Pill") is { ActualHeight: > 0 }, token);
                var selected = (ComboBoxItem)combo.ContainerFromIndex(0);
                return [.. colors, BrushColor(Part<Rectangle>(selected, "Pill")?.Fill, "ComboBox selected item")];
            }
            catch (InvalidOperationException error)
            {
                var selected = combo.ContainerFromIndex(0);
                var parts = selected is null ? "" : string.Join(", ", Descendants(selected).OfType<FrameworkElement>()
                    .Select(part => $"{part.GetType().Name}/{part.Name}/{part.ActualHeight}"));
                throw new InvalidOperationException($"ComboBox open {combo.IsDropDownOpen}, index {combo.SelectedIndex}, controls {string.Join(", ", colors)}, parts {parts}.", error);
            }
            finally { combo.IsDropDownOpen = false; }
        }
    }

    private static T? Part<T>(DependencyObject element, string name) where T : FrameworkElement =>
        Descendants(element).OfType<T>().FirstOrDefault(part => part.Name == name);

    private static Color BrushColor(Brush? brush, string control) =>
        brush is SolidColorBrush solid ? solid.Color : throw new InvalidOperationException($"No fill was resolved for {control}.");

#if SMOKE_CONTROLS
    private static async Task VerifyShellTemplates(Panel root, CancellationToken token)
    {
        var brandSource = new ContentControl { Content = new TextBlock { Text = "Original brand" } };
        var widthSource = new Slider { Minimum = 48, Maximum = 200, Value = 72 };
        var rail = new IndustrialNavigationRail
        {
            Width = 325,
            Height = 170,
            ExpandedWidth = 205,
            MainContent = new TextBlock { Text = "Workspace" }
        };
        rail.SetBinding(IndustrialNavigationRail.BrandProperty, new Binding
        {
            Source = brandSource, Path = new PropertyPath(nameof(ContentControl.Content))
        });
        rail.SetBinding(IndustrialNavigationRail.CompactWidthProperty, new Binding
        {
            Source = widthSource, Path = new PropertyPath(nameof(Slider.Value))
        });
        var menu = new IndustrialNavigationRailItem { Content = "Overview", RouteKey = "Overview", Glyph = "\uE80F" };
        rail.MenuItems.Add(menu);
        rail.FooterItems.Add(new Button { Content = "Help" });
        rail.SelectedItem = menu;
        root.Children.Add(rail);
        await WaitForCondition(() => Part<FrameworkElement>(rail, "PART_Pane") is { Width: 72 }, token,
            () => "The default rail did not apply its bound compact width.");
        Require(Descendants(rail).Any(child => ReferenceEquals(child, brandSource.Content)),
            "The rail template did not display its bound brand.");
        await WaitForCondition(() => Part<FontIcon>(menu, "GlyphIconElement") is { Visibility: Visibility.Visible }, token,
            () => "The default rail item did not display its configured font glyph.");
        menu.IconData = new RectangleGeometry { Rect = new Rect(0, 0, 24, 24) };
        await WaitForCondition(() => Part<Microsoft.UI.Xaml.Shapes.Path>(menu, "GeometryIconElement") is { Visibility: Visibility.Visible, Data: RectangleGeometry }
            && Part<FontIcon>(menu, "GlyphIconElement") is { Visibility: Visibility.Collapsed }, token,
            () => "Setting vector geometry did not replace the glyph.");
        menu.IconData = null;
        await WaitForCondition(() => Part<FontIcon>(menu, "GlyphIconElement") is { Visibility: Visibility.Visible }
            && Part<Microsoft.UI.Xaml.Shapes.Path>(menu, "GeometryIconElement") is { Visibility: Visibility.Collapsed }, token,
            () => "Clearing vector geometry did not restore the glyph.");
        var replacementBrand = new TextBlock { Text = "Bound brand" };
        brandSource.Content = replacementBrand;
        widthSource.Value = 81;
        await WaitForCondition(() => Part<FrameworkElement>(rail, "PART_Pane") is { Width: 81 }
            && Descendants(rail).Any(child => ReferenceEquals(child, replacementBrand)), token,
            () => "The realized rail did not update its bound width or content.");

        var resizableBrand = new Border { Height = 28 };
        brandSource.Content = resizableBrand;
        await WaitForCondition(() => Part<ItemsControl>(rail, "PART_MenuList") is { ActualHeight: > 0 }
            && resizableBrand.ActualHeight >= 28, token,
            () => "The rail did not measure a replacement brand.");
        double menuTopBefore = Part<ItemsControl>(rail, "PART_MenuList")!
            .TransformToVisual(rail).TransformPoint(new Point()).Y;
        resizableBrand.Height = 58;
        await WaitForCondition(() => Part<ItemsControl>(rail, "PART_MenuList") is { } list
            && list.TransformToVisual(rail).TransformPoint(new Point()).Y >= menuTopBefore + 29, token,
            () => "Changing the brand height did not move the menu without overlap.");

        // The demo reserves 40 DIP horizontally; its SVG height follows the source aspect ratio.
        // Swapping a wide logo for a tall one must remeasure the Auto brand row.
        var svgIcon = new Image { MaxWidth = 40, MaxHeight = 40, Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
        var svgBrand = new Grid { Width = 40 };
        svgBrand.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        svgBrand.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        svgBrand.Children.Add(svgIcon);
        var mark = new TextBlock { Text = "DFUI", HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetRow(mark, 1);
        svgBrand.Children.Add(mark);
        brandSource.Content = svgBrand;
        svgIcon.Source = await TestSvgAsync(160, 32);
        await WaitForCondition(() => svgIcon.ActualWidth is > 30 and <= 40
            && svgIcon.ActualHeight is > 0 and < 12, token,
            () => $"The wide SVG did not fit its brand slot: {svgIcon.ActualWidth}x{svgIcon.ActualHeight}.");
        double wideMenuTop = Part<ItemsControl>(rail, "PART_MenuList")!
            .TransformToVisual(rail).TransformPoint(new Point()).Y;
        svgIcon.Source = await TestSvgAsync(32, 160);
        await WaitForCondition(() => svgIcon.ActualWidth is > 0 and < 12
            && svgIcon.ActualHeight is > 30 and <= 40
            && Part<ItemsControl>(rail, "PART_MenuList") is { } list
            && list.TransformToVisual(rail).TransformPoint(new Point()).Y >= wideMenuTop + 20, token,
            () => $"The tall SVG did not resize the brand row: {svgIcon.ActualWidth}x{svgIcon.ActualHeight}.");

        rail.SetPinned(true);
        Require(rail.IsExpanded && Part<FrameworkElement>(rail, "PART_Pane") is { Width: 205 },
            "The rail default template did not expand when pinned.");
        rail.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:controls="using:WinUI.DFUI.Controls" TargetType="controls:IndustrialNavigationRail">
                <ContentPresenter x:Name="CustomRailWorkspace" Content="{TemplateBinding MainContent}" />
            </ControlTemplate>
            """);
        rail.ApplyTemplate();
        await WaitForCondition(() => ReferenceEquals(Part<ContentPresenter>(rail, "CustomRailWorkspace")?.Content, rail.MainContent), token,
            () => "A package consumer could not replace the rail template.");
        Require(rail.IsPinned && rail.SelectedItem == menu && rail.MenuItems.Count == 1 && rail.FooterItems.Count == 1,
            "Replacing the rail template changed navigation or pin state.");
        rail.ClearValue(Control.TemplateProperty);
        rail.ApplyTemplate();
        await WaitForCondition(() => Part<FrameworkElement>(rail, "PART_Pane") is { Width: 205 }, token,
            () => "Returning to the default rail template lost its pinned width.");
        rail.SetPinned(false);
        Require(Part<FrameworkElement>(rail, "PART_Pane") is { Width: 81 },
            "The reloaded default rail lost its compact width binding.");
        root.Children.Remove(rail);

        var overlay = new StartupOverlay { Width = 480, Height = 260 };
        var headingSource = new TextBlock { Text = "Bound startup heading" };
        overlay.SetBinding(StartupOverlay.HeadingProperty, new Binding
        {
            Source = headingSource, Path = new PropertyPath(nameof(TextBlock.Text))
        });
        overlay.Begin("First phase");
        overlay.ShowError("Fixture error before template");
        int retryCount = 0;
        overlay.RetryRequested += (_, _) => retryCount++;
        root.Children.Add(overlay);
        await WaitForCondition(() => Part<Button>(overlay, "PART_RetryButton") is { Visibility: Visibility.Visible }, token,
            () => "Startup did not restore its retryable state when the template first loaded.");
        Require(Part<TextBlock>(overlay, "PART_FailureLabel")?.Text == "Fixture error before template"
            && Descendants(overlay).OfType<TextBlock>().Any(text => text.Text == headingSource.Text),
            "Startup did not template-bind the failure or heading.");
        var retry = Part<Button>(overlay, "PART_RetryButton")!;
        var retryPeer = FrameworkElementAutomationPeer.CreatePeerForElement(retry);
        ((Microsoft.UI.Xaml.Automation.Provider.IInvokeProvider)retryPeer.GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => retryCount == 1, token, () => "The startup retry button did not invoke RetryRequested.");

        overlay.Begin("Reading data");
        overlay.Report(0.6, "Loading data");
        var progressLabel = Part<TextBlock>(overlay, "PART_ProgressLabel");
        var progressMarker = Part<FrameworkElement>(overlay, "PART_ProgressMarker");
        Require(progressLabel?.Inlines.OfType<Microsoft.UI.Xaml.Documents.Run>().First().Text == "60"
            && AutomationProperties.GetName(progressLabel) == "60%"
            && overlay.Progress == 0.6 && Part<Rectangle>(overlay, "PART_ProgressFill") is not null
            && progressMarker is not null
            && Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(progressMarker).Properties
                .TryGetVector3("Translation", out _) == Microsoft.UI.Composition.CompositionGetValueStatus.Succeeded,
            "The startup readout or Composition template parts did not reflect the report.");
        overlay.Report(0.4, "Late report");
        Require(overlay.Progress == 0.6 && overlay.Status == "Late report",
            "An out-of-order report moved the logical progress backwards.");
        overlay.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:controls="using:WinUI.DFUI.Controls" TargetType="controls:StartupOverlay">
                <Grid>
                    <Rectangle x:Name="LegacyFill">
                        <Rectangle.RenderTransform><ScaleTransform x:Name="PART_ProgressScale" /></Rectangle.RenderTransform>
                    </Rectangle>
                    <TextBlock x:Name="CustomStartupStatus" Text="{TemplateBinding Status}" />
                </Grid>
            </ControlTemplate>
            """);
        overlay.ApplyTemplate();
        await WaitForCondition(() => Part<TextBlock>(overlay, "CustomStartupStatus")?.Text == "Late report", token,
            () => "A package consumer could not replace the startup template or bind its status.");
        var legacyScale = Part<Rectangle>(overlay, "LegacyFill")?.RenderTransform as ScaleTransform;
        Require(Math.Abs(overlay.Progress - 0.6) < 0.001 && legacyScale is { ScaleY: >= 0.599 and <= 0.601 },
            $"The replacement template has progress {overlay.Progress} and legacy scale {legacyScale?.ScaleY}.");
        await overlay.RevealAsync(token);
        Require(overlay.Visibility == Visibility.Collapsed && overlay.Progress == 1,
            "An overlay without animation parts could not finish startup.");

        overlay.Begin("Replaying startup");
        overlay.ClearValue(Control.TemplateProperty);
        overlay.ApplyTemplate();
        await WaitForCondition(() => Part<TextBlock>(overlay, "PART_StageLabel")?.Text == "Replaying startup", token,
            () => "Returning to the default startup template lost the current status.");
        var superseded = overlay.RevealAsync(token);
        overlay.Begin("New startup run");
        await superseded;
        Require(overlay.Visibility == Visibility.Visible && overlay.Progress == 0 && overlay.Status == "New startup run",
            "A stale sweep collapsed or changed the newer startup run.");
        root.Children.Remove(overlay);
    }

    private static async Task<SvgImageSource> TestSvgAsync(int width, int height)
    {
        using var stream = new InMemoryRandomAccessStream();
        using var writer = new DataWriter(stream);
        string svg = $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\"><rect width=\"{width}\" height=\"{height}\" fill=\"#222222\"/></svg>";
        writer.WriteBytes(System.Text.Encoding.UTF8.GetBytes(svg));
        await writer.StoreAsync();
        stream.Seek(0);
        var source = new SvgImageSource();
        Require(await source.SetSourceAsync(stream) == SvgImageSourceLoadStatus.Success,
            $"Could not load {width}x{height} SVG fixture.");
        return source;
    }

    private static async Task VerifyContentTemplates(Panel root, IDfuiAuthService auth, string resultsDirectory, CancellationToken token)
    {
        string coverPath = Path.Combine(resultsDirectory, "test-cover.png");
        await File.WriteAllBytesAsync(coverPath, Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAAFklEQVR4nGNUKJ7BwMDAxMDAwMDAAAANtgEvNdZHcQAAAABJRU5ErkJggg=="), token);
        var rows = new System.Collections.ObjectModel.ObservableCollection<FeatureItem>
        {
            new("N-01", "First feature", "First metadata", "First summary", new Uri(coverPath)),
            new("N-02", "Second feature", "Second metadata", "Second summary")
        };
        var carousel = new FeatureCarousel { ItemsSource = rows, Width = 680 };
        root.Children.Add(carousel);
        await WaitForCondition(() => Part<ItemsRepeater>(carousel, "SegmentTrack")?.TryGetElement(0) is Grid { Width: 34 },
            token, () => "The carousel did not realize its first selected segment.");
        await WaitForCondition(() => Part<Image>(carousel, "PART_Cover")?.Source
            is Microsoft.UI.Xaml.Media.Imaging.BitmapImage { PixelWidth: 2 }
            && Part<FrameworkElement>(carousel, "Fallback") is { Visibility: Visibility.Collapsed }, token,
            () => "A decoded cover still shows its placeholder.");
        carousel.Width = 520;
        await WaitForCondition(() => Part<Grid>(carousel, "PART_MediaStage") is { } stage
            && stage.ColumnDefinitions[1].ActualWidth < 0.1 && stage.ActualHeight is >= 220 and <= 520
            && Part<FrameworkElement>(carousel, "AccentRibbon") is { Visibility: Visibility.Collapsed }
            && Part<Image>(carousel, "PART_Cover")?.ActualWidth > 0, token,
            () => "The narrow carousel did not hide its ribbon while retaining visible, bounded artwork.");
        carousel.Width = 680;
        await WaitForCondition(() => Part<Grid>(carousel, "PART_MediaStage") is { } stage
            && stage.ColumnDefinitions[1].ActualWidth >= 47
            && Part<FrameworkElement>(carousel, "AccentRibbon") is { Visibility: Visibility.Visible }, token,
            () => "The wide carousel did not restore its ribbon after a narrow layout.");
        var firstSegment = carousel.Segments[0];
        var secondSegment = carousel.Segments[1];
        var repeater = Part<ItemsRepeater>(carousel, "SegmentTrack")!;
        var firstVisual = repeater.TryGetElement(0);
        Invoke(Part<Button>(carousel, "PART_NextButton")!);
        await WaitForCondition(() => carousel.ActiveItem?.Id == "N-02" && repeater.TryGetElement(1) is Grid { Width: 34 },
            token, () => "The next button did not update the realized indicator.");
        Require(Part<FrameworkElement>(carousel, "Fallback") is { Visibility: Visibility.Visible },
            "The carousel did not show a placeholder for an item without a cover.");
        Require(ReferenceEquals(firstVisual, repeater.TryGetElement(0)) &&
            ReferenceEquals(firstSegment, carousel.Segments[0]) && ReferenceEquals(secondSegment, carousel.Segments[1]),
            "Changing the selection recreated a carousel segment.");
        rows.Move(1, 0);
        Require(carousel.ActiveItem?.Id == "N-02" && carousel.PositionText == "1 / 2",
            "Reordering the collection moved selection to a different announcement.");

        carousel.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:controls="using:WinUI.DFUI.Controls" TargetType="controls:FeatureCarousel">
                <TextBlock x:Name="CustomFeatureTitle" Text="{TemplateBinding DisplayTitle}" />
            </ControlTemplate>
            """);
        carousel.ApplyTemplate();
        await WaitForCondition(() => Part<TextBlock>(carousel, "CustomFeatureTitle")?.Text == "Second feature", token);
        carousel.ClearValue(Control.TemplateProperty);
        carousel.ApplyTemplate();
        await WaitForCondition(() => Part<Button>(carousel, "PART_DetailsButton") is { IsEnabled: true }, token);
        FeatureItem? invoked = null;
        carousel.ItemInvoked += (_, item) => invoked = item;
        Invoke(Part<Button>(carousel, "PART_DetailsButton")!);
        await WaitForCondition(() => invoked?.Id == "N-02", token);
        rows.Clear();
        Require(carousel.ActiveItem is null && carousel.Segments.Count == 0 &&
            Part<Button>(carousel, "PART_DetailsButton") is { IsEnabled: false }, "The empty carousel retained an actionable item.");
        root.Children.Remove(carousel);

        var login = new IndustrialLoginView { Width = 720, Height = 520 };
        login.BindAuthService(auth);
        login.PrepareForSignIn("Fixture lock notice");
        const string acceptedFixtureCode = "fixture";
        login.FillCredentials("FixtureUser", acceptedFixtureCode, DfuiLoginKind.VerificationCode);
        string? requestedFor = null;
        login.VerificationCodeRequested += (_, account) => requestedFor = account;
        root.Children.Add(login);
        await WaitForCondition(() => Part<TextBox>(login, "PART_CodeAccountBox")?.Text == "FixtureUser"
            && Part<Button>(login, "PART_SendCodeButton") is { IsEnabled: true }, token);
        Require(login.LoginMode == DfuiLoginKind.VerificationCode &&
            Part<TextBlock>(login, "LockBannerText")?.Text == "Fixture lock notice",
            "The first login template lost state established before application.");
        var oldInput = Part<TextBox>(login, "PART_VerifyCodeBox")!;
        Invoke(Part<Button>(login, "PART_SendCodeButton")!);
        await WaitForCondition(() => requestedFor == "FixtureUser" && login.VerificationSecondsRemaining > 0, token);
        var countdown = login.VerificationSecondsRemaining;
        login.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:controls="using:WinUI.DFUI.Controls" TargetType="controls:IndustrialLoginView">
                <StackPanel>
                    <TextBlock x:Name="CustomCodeRequestText" Text="{TemplateBinding CodeRequestText}" />
                    <TextBox x:Name="PART_CodeAccountBox" />
                    <TextBox x:Name="PART_VerifyCodeBox" />
                    <CheckBox x:Name="PART_AgreementCheck" />
                    <Button x:Name="PART_SubmitButton" Content="Submit" />
                </StackPanel>
            </ControlTemplate>
            """);
        login.ApplyTemplate();
        await WaitForCondition(() => Part<TextBox>(login, "PART_VerifyCodeBox")?.Text == acceptedFixtureCode, token,
            () => "Retemplating login did not restore the active verification input.");
        Require(oldInput.Text.Length == 0 && login.LoginMode == DfuiLoginKind.VerificationCode &&
            Part<CheckBox>(login, "PART_AgreementCheck")?.IsChecked == true,
            "Retemplating login changed the active mode or left a code in the retired input.");
        await WaitForCondition(() => login.VerificationSecondsRemaining < countdown &&
            Part<TextBlock>(login, "CustomCodeRequestText")?.Text == login.CodeRequestText, token,
            () => "The verification cooldown did not continue in the new login template.");
        DfuiUserSession? session = null;
        login.Authenticated += (_, value) => session = value;
        Invoke(Part<Button>(login, "PART_SubmitButton")!);
        await WaitForCondition(() => session?.Account == "FixtureUser", token,
            () => $"The known fixture verification credentials did not authenticate: {login.ErrorMessage}");
        Require(Part<TextBox>(login, "PART_VerifyCodeBox")?.Text == "",
            "The successful login retained its verification code.");
        login.ClearValue(Control.TemplateProperty);
        login.ApplyTemplate();
        await WaitForCondition(() => Part<Button>(login, "PART_QrModeToggle") is not null, token);
        Invoke(Part<Button>(login, "PART_QrModeToggle")!);
        await WaitForCondition(() => login.LoginMode == DfuiLoginKind.QrScan, token);
        Invoke(Part<Button>(login, "PART_QrModeToggle")!);
        await WaitForCondition(() => login.LoginMode == DfuiLoginKind.VerificationCode, token);
        root.Children.Remove(login);
    }

    private static void Invoke(Button button)
    {
        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(button);
        ((Microsoft.UI.Xaml.Automation.Provider.IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();
    }

    // [AI-Note] Viewbox 只改变绘制尺寸。用登录控件坐标核对图标间距、实际缩放和标题右边界。
    // [AI-Note] Viewbox scales the rendered text. Check its gap, scale and right edge in sign-in control coordinates.
    private static async Task VerifyLoginHeading(IndustrialLoginView login, CancellationToken token)
    {
        var original = login.BrandTitle;
        var width = login.Width;
        var brand = Part<Grid>(login, "DefaultBrand")!;
        var icon = Part<Border>(login, "DefaultBrandIcon")!;
        var title = Part<TextBlock>(login, "BrandTitleText")!;
        const string generated = "Template_workbench_communication";
        Rect Bounds(FrameworkElement element) =>
            element.TransformToVisual(login).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

        (double Width, string Title, bool Trimmed)[] cases =
        [
            (1184, generated, false), (438, generated, false), (352, "装配线设备运行监控工作台", false),
            (320, new string('W', 96), true), (650, new string('测', 64), true), (width, original, false)
        ];
        foreach (var item in cases)
        {
            login.Width = item.Width;
            login.BrandTitle = item.Title;
            await WaitForCondition(() =>
            {
                login.UpdateLayout();
                return Math.Abs(login.ActualWidth - item.Width) <= 1 && title.Text == item.Title &&
                    title.ActualWidth > 0 && title.ActualHeight > 0 && title.IsTextTrimmed == item.Trimmed &&
                    AutomationProperties.GetName(title) == item.Title && ToolTipService.GetToolTip(title) as string == item.Title;
            }, token, () => $"Sign-in title, truncation or accessible name is incorrect at {item.Width} DIP.");
            var region = Bounds(brand);
            var logo = Bounds(icon);
            var line = Bounds(title);
            double scale = line.Width / title.ActualWidth;
            // 表单中心列最大宽度为 468 DIP。为非整数缩放保留一像素舍入误差。
            // The card is at most 468 DIP wide. Allow one unit of rounding at fractional scale.
            Require(Math.Abs(logo.Width - 52) <= 1 && Math.Abs(logo.Height - 52) <= 1 &&
                region.Width <= 468 + 1 && logo.Left >= region.Left - 1 && line.Left >= logo.Right + 15 &&
                line.Right <= Math.Min(region.Right, login.ActualWidth) + 1 &&
                title.TextWrapping == TextWrapping.NoWrap && title.MaxLines == 1 &&
                scale is > 0 and <= 1.001 && Math.Abs(scale - line.Height / title.ActualHeight) < 0.01,
                $"Sign-in title exceeds the available space or changed aspect ratio at {item.Width} DIP.");
            if (item.Title == generated && item.Width == 438)
                Require(scale < 1, "The generated workbench title did not shrink in a narrow window.");
            if (item.Title == original)
                Require(scale >= 0.999, "The localized default sign-in title changed size.");
        }

        // 自定义品牌由调用方排列。移除后应恢复原有标题。
        // Custom branding owns its layout. Removing it must restore the original heading.
        var custom = new TextBlock { Text = "Custom mark" };
        login.BrandContent = custom;
        await WaitForCondition(() => custom.IsLoaded && brand.Visibility == Visibility.Collapsed, token);
        login.BrandContent = null;
        await WaitForCondition(() => brand.Visibility == Visibility.Visible && title.Text == original, token);
    }

    private static async Task VerifyLocalization(Panel root, bool chinese, CancellationToken token)
    {
        var overlay = new StartupOverlay { Width = 600, Height = 230, Slogan = "Contoso workbench" };
        root.Children.Add(overlay);
        overlay.ShowError("Fixture", retryable: true);
        await WaitForCondition(() => Part<Button>(overlay, "PART_RetryButton")?.Content as string == (chinese ? "重试" : "Retry"), token,
            () => "The startup retry x:Uid was not localized.");
        Require(overlay.Status == (chinese ? "加载已中断" : "Startup interrupted")
            && AutomationProperties.GetName(overlay) == (chinese ? "启动进度" : "Startup progress")
            && Descendants(overlay).OfType<TextBlock>().Any(part => part.Text == overlay.Slogan),
            "Startup code messages or app-supplied branding were not displayed.");
        root.Children.Remove(overlay);

        var carousel = new FeatureCarousel { Width = 640 };
        root.Children.Add(carousel);
        await WaitForCondition(() => Part<Button>(carousel, "PART_NextButton") is not null, token);
        Require(carousel.DisplayTitle == (chinese ? "暂无精选公告" : "No featured notices")
            && AutomationProperties.GetName(Part<Button>(carousel, "PART_NextButton")!) == (chinese ? "下一条" : "Next notice")
            && Part<Button>(carousel, "PART_DetailsButton")?.Content as string == (chinese ? "查看详情" : "View details"),
            "Carousel text or an attached automation property was not localized.");
        root.Children.Remove(carousel);

        var login = new IndustrialLoginView { Width = 650, Height = 540, SupportText = "Contoso support" };
        root.Children.Add(login);
        string signIn = chinese ? "登录" : "Sign in";
        await WaitForCondition(() => Part<Button>(login, "PART_SubmitButton")?.Content as string == signIn, token,
            () => "The sign-in button did not display the localized default.");
        await VerifyLoginHeading(login, token);
        var qr = Part<Button>(login, "PART_QrModeToggle")!;
        // [AI-Note] 切换登录方式后，按钮提示和读屏名称应指向下一步操作。
        // After a mode change, both the tooltip and accessible name describe the next action.
        string scan = chinese ? "切换到扫码登录" : "Switch to scan sign-in";
        string account = chinese ? "返回账号登录" : "Return to account sign-in";
        bool IsAction(string text) => AutomationProperties.GetName(qr) == text
            && ToolTipService.GetToolTip(qr) as string == text;
        Require(login.LoginMode == DfuiLoginKind.Password && IsAction(scan),
            "The password form did not announce the scan action.");
        Invoke(qr);
        await WaitForCondition(() => login.LoginMode == DfuiLoginKind.QrScan && IsAction(account), token,
            () => "The scan form did not announce the return to account sign-in.");
        Invoke(qr);
        await WaitForCondition(() => login.LoginMode == DfuiLoginKind.Password && IsAction(scan), token,
            () => "Returning to the password form did not restore the scan action.");
        Require(Part<TextBox>(login, "PART_AccountBox")?.PlaceholderText == (chinese ? "请输入工号 / 账号" : "Employee ID or username"),
            "The employee ID placeholder did not resolve.");
        Require(Part<TextBlock>(login, "SupportLabel")?.Text == login.SupportText,
            "The custom support label was overwritten.");
        var submit = Part<Button>(login, "PART_SubmitButton")!;
        Invoke(submit);
        await WaitForCondition(() => login.ErrorMessage == (chinese ? "请先勾选同意工业终端操作规程与设备安全联锁协议。" : "Please accept the terms before signing in."), token);
        login.AgreementText = "I accept the Contoso site agreement";
        login.AgreementRequiredMessage = "The site agreement is required.";
        var agreement = Part<CheckBox>(login, "PART_AgreementCheck")!;
        await WaitForCondition(() => AutomationProperties.GetName(agreement) == login.AgreementText
            && Part<TextBlock>(login, "AgreementLabel")?.Text == login.AgreementText, token);
        Invoke(submit);
        await WaitForCondition(() => login.ErrorMessage == login.AgreementRequiredMessage, token);
        login.SetMode(DfuiLoginKind.VerificationCode);
        Require(submit.Content as string == (chinese ? "验证并登录" : "Verify and sign in")
            && login.CodeRequestText == (chinese ? "获取验证码" : "Get code"), "Verification mode captions were not localized.");
        login.FillCredentials("Fixture", "", DfuiLoginKind.VerificationCode);
        Invoke(Part<Button>(login, "PART_SendCodeButton")!);
        await WaitForCondition(() => login.VerificationSecondsRemaining > 0, token);
        Require(login.CodeRequestText.StartsWith(chinese ? "" : "Retry in ")
            && login.CodeRequestText.EndsWith(chinese ? " 秒后重试" : "s"), "The localized countdown was not formatted.");
        await login.SubmitScanAsync("Fixture", "BADGE");
        Require(login.ErrorMessage == (chinese ? "登录服务尚未配置。" : "Sign-in is not configured."),
            "The scan error did not use the Core catalog.");
        root.Children.Remove(login);
    }

    private static async Task VerifyControlTemplates(Panel root, ResourceDictionary industrial, IDfuiThemeService theme, CancellationToken token)
    {
        var boundValue = new Slider { Value = 12 };
        var metric = new IndustrialMetricCard { ShowAccent = true, Status = IndustrialStatus.Ready, ValueAutomationId = "SmokeMetric" };
        metric.SetBinding(IndustrialMetricCard.ValueProperty, new Binding { Source = boundValue, Path = new PropertyPath("Value") });
        var badge = new IndustrialStatusBadge { Label = "Ready", Status = IndustrialStatus.Ready, Height = 84 };
        var settings = new SettingsCard
        {
            Style = (Style)industrial["DfSettingsCardStyle"],
            Header = "Toolkit settings",
            IsClickEnabled = true,
            HeaderIcon = new SymbolIcon(Symbol.Setting)
        };
        var action = new Button { Content = "Section action" };
        var heading = new IndustrialSectionHeader { Title = "Fixture", Actions = action };
        foreach (var control in new Control[] { metric, badge, heading, settings })
            root.Children.Add(control);

        await WaitForCondition(() => metric.IsLoaded && badge.IsLoaded && action.IsLoaded && settings.IsLoaded, token);
        var valueText = Descendants(metric).OfType<TextBlock>().Single(text => AutomationProperties.GetAutomationId(text) == "SmokeMetric");
        Require(valueText.Text == "12", "The KPI value did not reach the default template.");
        boundValue.Value = 15;
        await WaitForCondition(() => valueText.Text == "15", token);

        var stripe = Descendants(metric).OfType<Rectangle>().Single();
        var dot = Descendants(badge).OfType<Rectangle>().Single();
        var label = Part<TextBlock>(badge, "StatusText") ?? throw new InvalidOperationException("Missing badge label.");
        // [AI-Note] 测量最终布局，不依赖模板的容器类型。保留一个 DIP 的像素取整余量。
        // [AI-Note] Measure the rendered controls independently of the panel type. Allow one DIP for rounding.
        await WaitForCondition(() => badge.ActualHeight >= 83 && dot.ActualHeight > 0 && label.ActualHeight > 0
            && Math.Abs(dot.TransformToVisual(badge).TransformPoint(new Point(0, dot.ActualHeight / 2)).Y
                - badge.ActualHeight / 2) <= 1
            && Math.Abs(label.TransformToVisual(badge).TransformPoint(new Point(0, label.ActualHeight / 2)).Y
                - badge.ActualHeight / 2) <= 1, token, () => "The status indicator and label must share the badge center.");
        RequireColor(stripe, "DfReady");
        RequireColor(dot, "DfReady");
        metric.Status = IndustrialStatus.Attention;
        badge.Status = IndustrialStatus.Fault;
        theme.SetTheme(DfuiThemeMode.Dark);
        await WaitForCondition(() => metric.ActualTheme == ElementTheme.Dark && badge.ActualTheme == ElementTheme.Dark, token);
        for (var attempt = 0; attempt < 30 && !HasColor(dot, "DfFault"); attempt++)
            await Task.Delay(35, token);
        RequireColor(stripe, "DfAccent");
        RequireColor(dot, "DfFault");
        theme.SetAccentColor(DfuiAccentPresets.ProtocolCyan);
        RequireColor(stripe, "DfAccent");

        var peer = FrameworkElementAutomationPeer.CreatePeerForElement(settings);
        Require(settings.IsTabStop && peer.GetPattern(PatternInterface.Invoke) is not null &&
                peer.GetAutomationControlType() == AutomationControlType.Button && peer.GetName() == "Toolkit settings",
            "The clickable Toolkit card did not expose keyboard navigation or an accessible Invoke button.");

        // [AI-Note] 使用包内默认模板实测。只读 TextWrapping 无法判断上层是否给了无限宽度。
        // [AI-Note] Measure the packaged template. TextWrapping alone cannot detect an unconstrained parent.
        heading.Width = 390;
        heading.TitleAutomationId = "SmokeNarrowHeading";
        heading.Title = "Device communication simulation";
        await WaitForCondition(() => Descendants(heading).OfType<TextBlock>().Any(text =>
            AutomationProperties.GetAutomationId(text) == heading.TitleAutomationId &&
            text.Text == heading.Title && text.ActualHeight > text.FontSize * 2 &&
            text.ActualWidth + action.ActualWidth <= heading.ActualWidth && action.ActualWidth > 0), token);

        heading.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:controls="using:WinUI.DFUI.Controls" TargetType="controls:IndustrialSectionHeader">
                <TextBlock Text="{TemplateBinding Title}" />
            </ControlTemplate>
            """);
        heading.Title = "Custom template";
        await WaitForCondition(() => Descendants(heading).OfType<TextBlock>().Any(text => text.Text == heading.Title), token);
        Require(!Descendants(heading).Contains(action), "The replacement template did not replace the default visual tree.");
        theme.SetTheme(DfuiThemeMode.Light);
        theme.SetAccentColor(DfuiAccentPresets.SignalYellow);
    }

    private static void RequireColor(Rectangle shape, string key)
    {
        var current = (shape.Fill as SolidColorBrush)?.Color;
        var expected = (DfuiThemeResources.GetBrush(shape, key) as SolidColorBrush)?.Color;
        Require(current is not null && current == expected,
            $"The control used {current} instead of {key} ({expected}) in {shape.ActualTheme}.");
    }

    private static bool HasColor(Rectangle shape, string key) =>
        shape.Fill is SolidColorBrush fill &&
        DfuiThemeResources.GetBrush(shape, key) is SolidColorBrush expected && fill.Color == expected.Color;

    private async Task<bool> VerifyAccess(Panel root, IDfuiAuthService auth, CancellationToken token)
    {
        var business = new ToggleSwitch { Opacity = 0.72, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        var action = new Button { Content = "Calibrate" };
        int loads = 0;
        int unloads = 0;
        bool outOfOrderUnload = false;
        action.Loaded += (_, _) => loads++;
        action.Unloaded += (_, _) =>
        {
            if (action.IsLoaded && loads > unloads + 1)
                outOfOrderUnload = true;
            unloads++;
        };
        action.SetBinding(Control.IsEnabledProperty, FromBusiness(nameof(ToggleSwitch.IsOn)));
        action.SetBinding(UIElement.IsHitTestVisibleProperty, FromBusiness(nameof(UIElement.IsHitTestVisible)));
        action.SetBinding(UIElement.OpacityProperty, FromBusiness(nameof(UIElement.Opacity)));
        Access.SetRequiredRole(action, DfuiRole.Engineer);
        Access.SetRequiredPermission(action, "Recipe.Edit");
        var secret = new Border { Child = new TextBlock { Text = "Recipe" } };
        secret.SetBinding(UIElement.VisibilityProperty, FromBusiness(nameof(UIElement.Visibility)));
        Access.SetRequiredPermission(secret, "Recipe.Edit");
        Access.SetUnauthorizedMode(secret, DfuiUnauthorizedMode.Collapse);
        root.Children.Add(action);
        root.Children.Add(secret);

        var secondRoot = new StackPanel();
        var second = new Button { Content = "Acknowledge" };
        Access.SetRequiredPermission(second, "Alarm.Ack");
        secondRoot.Children.Add(second);
        await using var other = CreateHost("Second");
        var otherWindow = new Window { Title = "DFUI Isolated Host", Content = secondRoot };
        other.LaunchWindow(otherWindow);
        await WaitForLoaded(action, second, token);

        business.IsOn = true;
        business.IsHitTestVisible = true;
        business.Visibility = Visibility.Visible;
        await WaitForCondition(() => !action.IsEnabled && !action.IsHitTestVisible && !second.IsEnabled
            && secret.Visibility == Visibility.Collapsed && !Access.GetIsAuthorized(action), token,
            () => $"Signed out. Action enabled {action.IsEnabled}, hit test {action.IsHitTestVisible}, "
                + $"second enabled {second.IsEnabled}, secret {secret.Visibility}, authorized {Access.GetIsAuthorized(action)}.");
        business.IsOn = false;
        business.IsHitTestVisible = false;
        business.Visibility = Visibility.Collapsed;

        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "First", "fixture"), token)).Succeeded, "First sign-in failed.");
        Require(Access.GetIsAuthorized(action) && !action.IsEnabled && !action.IsHitTestVisible
            && secret.Visibility == Visibility.Collapsed && !second.IsEnabled, "Authorization overrode an application binding or escaped its host.");
        business.IsOn = true;
        business.IsHitTestVisible = true;
        business.Visibility = Visibility.Visible;
        await WaitForCondition(() => action.IsEnabled && action.IsHitTestVisible && secret.Visibility == Visibility.Visible, token);

        var otherAuth = other.GetRequiredService<IDfuiAuthService>();
        Require((await otherAuth.SignInAsync(new(DfuiLoginKind.Password, "Second", "fixture"), token)).Succeeded, "Second sign-in failed.");
        var otherAuthorization = other.GetRequiredService<IDfuiAuthorizationService>();
        Require(!otherAuthorization.IsAuthorized(requiredPermission: "Recipe.Edit"), "Role grants escaped their host.");
        await WaitForCondition(() => second.IsEnabled, token);

        auth.Lock();
        Require(!Access.GetIsAuthorized(action), "Lock did not revoke the permission.");
        await WaitForCondition(() => !action.IsEnabled && !action.IsHitTestVisible && secret.Visibility == Visibility.Collapsed, token);
        Require(second.IsEnabled && Math.Abs(action.Opacity - 0.72) < 0.001,
            "Locking one host changed another host or overwrote the application appearance.");
        business.IsOn = false;
        business.IsOn = true;
        await Task.Delay(50, token);
        Require(!action.IsEnabled, "A binding update re-enabled the action while locked.");
        business.IsOn = false;
        business.IsHitTestVisible = false;
        business.Visibility = Visibility.Collapsed;
        business.Opacity = 0.38;
        Require((await auth.SignInAsync(new(DfuiLoginKind.Password, "First", "fixture"), token)).Succeeded, "First unlock failed.");
        Require(Access.GetIsAuthorized(action) && !action.IsEnabled && !action.IsHitTestVisible
            && secret.Visibility == Visibility.Collapsed && Math.Abs(action.Opacity - 0.38) < 0.001,
            "Unlock ignored a business value changed while locked.");
        business.IsOn = true;
        await WaitForCondition(() => action.IsEnabled, token);

        root.Children.Remove(action);
        await WaitForCondition(() => !action.IsLoaded, token);
        secondRoot.Children.Add(action);
        await WaitForCondition(() => action.IsLoaded && !action.IsEnabled && !Access.GetIsAuthorized(action), token,
            () => $"Moved control. Loaded {action.IsLoaded}, enabled {action.IsEnabled}, authorized {Access.GetIsAuthorized(action)}, "
                + $"new XAML root {Equals(action.XamlRoot, second.XamlRoot)}, parent {Equals(VisualTreeHelper.GetParent(action), secondRoot)}, "
                + $"Loaded and Unloaded events {loads}/{unloads}.");
        Access.SetRequiredPermission(action, "Alarm.Ack");
        await WaitForCondition(() => action.IsEnabled && Access.GetIsAuthorized(action), token);
        otherAuth.SignOut();
        await WaitForCondition(() => !action.IsEnabled && !second.IsEnabled, token);
        secondRoot.Children.Remove(action);
        await WaitForCondition(() => !action.IsLoaded, token);
        Access.SetRequiredPermission(action, "Recipe.Edit");
        root.Children.Add(action);
        await WaitForCondition(() => action.IsLoaded && action.IsEnabled && Access.GetIsAuthorized(action), token);
        Require(!action.IsHitTestVisible && Math.Abs(action.Opacity - 0.38) < 0.001,
            "Moving the control back did not restore its original business bindings.");
        await other.CloseAsync();
        root.Children.Remove(action);
        root.Children.Remove(secret);
        await VerifyDynamicAccess(root, auth, token);
        return outOfOrderUnload;

        Binding FromBusiness(string path) => new() { Source = business, Path = new PropertyPath(path) };
    }

    private static Task WaitForLoaded(FrameworkElement first, FrameworkElement second, CancellationToken token) =>
        WaitForCondition(() => first.IsLoaded && second.IsLoaded, token);

#endif

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }

    private static async Task WaitForCondition(Func<bool> condition, CancellationToken token, Func<string>? diagnostic = null)
    {
        for (int attempt = 0; attempt < 60 && !condition(); attempt++)
            await Task.Delay(50, token);
        Require(condition(), diagnostic?.Invoke() ?? "The UI did not reach the expected state.");
    }
    private static void WriteReport(string path, object result)
    {
#if SMOKE_CONTROLS
        if(SystemAcceptance && JsonSerializer.SerializeToNode(result) is System.Text.Json.Nodes.JsonObject value
            && value["Result"]?.GetValue<string>()=="PASS"
            && ((App)Current)._lifecycle.WindowManager.PrimaryWindow?.Content is FrameworkElement root)
        {
            value["SystemObservation"]=JsonSerializer.SerializeToNode(new{HighContrast=new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast,
                Scheme=new Windows.UI.ViewManagement.AccessibilitySettings().HighContrastScheme,Scale=root.XamlRoot.RasterizationScale,
                ActualTheme=root.ActualTheme.ToString(),ProcessId=Environment.ProcessId});
            result=value;
        }
#endif
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(result));
        File.Move(temporary, path, overwrite: true);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
