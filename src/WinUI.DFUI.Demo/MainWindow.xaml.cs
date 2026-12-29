// ============================================================================
// 文件名称 / File Name   : MainWindow.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 统一登录和调整窗口时的标题布局 / Share title layout between sign-in and resizing
// 功能说明 / Description : 在 Demo 中组织 Demo MainWindow 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for Demo MainWindow in Demo.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，窄窗仅保留一份标题 / Keep a single title in narrow windows
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Demo MainWindow。
//                          Map view data and interaction results to Demo MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Tasks;
using Windows.Graphics;
using Windows.Storage.Streams;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 Demo MainWindow 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for Demo MainWindow in Demo.</para>
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly IDfuiStartupRunner _startupRunner;
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiAuthService _authService;
    private readonly IDfuiConfigStore _configStore;
    private readonly ILogger<MainWindow> _logger;
    private readonly IDfuiTaskService _runtimeTasks;
    private readonly DemoBackdropService _backdrop;
    private readonly IDfuiThemeService _themeService;
    private readonly IDfuiLanguageService _languageService;
    private readonly IconSource? _workbenchIconSource;
    private readonly ImageIconSource _brandTitleIcon;
    private readonly string _brandSvgTemplate;
    private int _brandIconVersion;
    private bool _backdropAttached;
    private bool _showWorkbenchTitle;
    private SettingsPage? _settingsPage;
    private bool _loading;
    private bool _languageSelectorReady;

    /// <summary>
    /// 载入 MainWindow 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for MainWindow. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="startupRunner">按启动任务依赖关系安排执行的服务。 / Service sequencing startup tasks according to dependencies.</param>
    /// <param name="navigation">处理页面切换和返回路径的导航入口。 / Navigation entry point managing page changes and history.</param>
    /// <param name="authService">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
    /// <param name="configStore">负责读取与保存用户配置的存储服务。 / Persistence service for loading and saving user settings.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="runtimeTasks">跟踪后台任务的排队、执行与结束状态。 / Tracks queued, running and completed background work.</param>
    /// <param name="backdrop">本次调用的 backdrop 输入，按 DemoBackdropService 约定处理。 / DemoBackdropService input for backdrop in this operation.</param>
    /// <param name="themeService">按当前主题刷新界面资源，跟随系统时需响应系统变化。 / Resolves UI resources and tracks system changes in automatic mode.</param>
    /// <param name="languageService">解析可用界面语言，并保留用户选择供后续启动使用。 / Resolves available UI languages and retains the user choice for startup.</param>
    /// <param name="alarms">传给 InitializeAlarmBanner 的 WinUI.DFUI.Alarms.IDfuiAlarmService 输入。 / WinUI.DFUI.Alarms.IDfuiAlarmService input to InitializeAlarmBanner.</param>
    public MainWindow(
        IDfuiStartupRunner startupRunner,
        IDfuiNavigationServiceFactory navigation,
        IDfuiAuthService authService,
        IDfuiConfigStore configStore,
        ILogger<MainWindow> logger,
        IDfuiTaskService runtimeTasks,
        DemoBackdropService backdrop,
        IDfuiThemeService themeService,
        IDfuiLanguageService languageService,
        WinUI.DFUI.Alarms.IDfuiAlarmService alarms)
    {
        _startupRunner = startupRunner;
        _authService = authService;
        _configStore = configStore;
        _logger = logger;
        _runtimeTasks = runtimeTasks;
        _backdrop = backdrop;
        _themeService = themeService;
        _languageService = languageService;
        InitializeComponent();
        InitializeLoginLanguageSelector();
        _brandTitleIcon = new ImageIconSource();
        WorkbenchTitleBar.IconSource = _brandTitleIcon;
        _workbenchIconSource = _brandTitleIcon;
        _brandSvgTemplate = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.svg"));
        _themeService.ThemeChanged += OnBrandThemeChanged;
        _themeService.AccentColorChanged += OnBrandAccentChanged;
        _ = RefreshBrandIconAsync();
        Root.Loaded += OnBackdropRootLoaded;
        ApplyLocalizedShellText();
#if DFUI_DEMO_COMMUNICATION
        InitializeCommunicationNavigation();
#endif
        InitializeAlarmBanner(alarms);
        _navigation = navigation.Create(WorkspaceFrame);
        _navigation.Navigated += OnNavigationCompleted;
        NavRail.BindNavigation(_navigation);

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(WorkbenchTitleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.ico"));
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

        LoginGate.DemoVerificationCodeHint = DemoText.Get("ShellVerificationHint");
        LoginGate.DemoScanRequest = new(DfuiLoginKind.QrScan, "SCAN-TERMINAL", "OK");
        LoginGate.BindAuthService(_authService);
        LoginGate.HeroImageSource = new Uri("ms-appx:///Assets/login-hero.png");
        NavRail.SetPinned(_configStore.Snapshot.IsNavigationRailPinned);
        UpdateRailToolTips(NavRail.IsExpanded);
        NavRail.PinnedChanged += OnRailPinnedChanged;

        Startup.RetryRequested += OnRetryStartup;
        _authService.SessionChanged += OnSessionChanged;
        _authService.LockStateChanged += OnLockStateChanged;
        Closed += (_, _) =>
        {
            Root.Loaded -= OnBackdropRootLoaded;
            _backdrop.Detach(this);
            _themeService.ThemeChanged -= OnBrandThemeChanged;
            _themeService.AccentColorChanged -= OnBrandAccentChanged;
            ReleaseAlarmBanner();
            _authService.SessionChanged -= OnSessionChanged;
            _authService.LockStateChanged -= OnLockStateChanged;
            NavRail.PinnedChanged -= OnRailPinnedChanged;
            _navigation.Navigated -= OnNavigationCompleted;
            NavRail.BindNavigation(null);
            _navigation.Dispose();
        };
        var display = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Nearest);
        if (display is { } area)
        {
            var work = area.WorkArea;
            double scale = Math.Max(1, GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96d);
            int width = Math.Min(work.Width, (int)Math.Round(1200 * scale));
            int height = Math.Min(work.Height, (int)Math.Round(800 * scale));
            AppWindow.MoveAndResize(new RectInt32(work.X + (work.Width - width) / 2,
                work.Y + (work.Height - height) / 2, width, height));
        }
        else
        {
            AppWindow.Resize(new SizeInt32(1200, 800));
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint window);

    private void OnBrandThemeChanged(object? sender, ElementTheme theme) => _ = RefreshBrandIconAsync();
    private void OnBrandAccentChanged(object? sender, Windows.UI.Color color) => _ = RefreshBrandIconAsync();

    private async Task RefreshBrandIconAsync()
    {
        int version = ++_brandIconVersion;
        var color = _themeService.AccentColor;
        string accent = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        bool dark = _themeService.ActualTheme == ElementTheme.Dark;
        string svg = _brandSvgTemplate.Replace("#FFF044", accent, StringComparison.OrdinalIgnoreCase);
        if (dark)
            svg = svg.Replace("#191919", "#F5F5F5", StringComparison.OrdinalIgnoreCase)
                     .Replace("#FFFFFF", "#191919", StringComparison.OrdinalIgnoreCase);

        try
        {
            using var stream = new InMemoryRandomAccessStream();
            using var writer = new DataWriter(stream);
            writer.WriteBytes(Encoding.UTF8.GetBytes(svg));
            await writer.StoreAsync();
            stream.Seek(0);
            var source = new SvgImageSource();
            var status = await source.SetSourceAsync(stream);
            if (status != SvgImageSourceLoadStatus.Success)
                throw new InvalidOperationException($"Brand SVG could not be loaded: {status}");
            if (version != _brandIconVersion)
                return;
            _brandTitleIcon.ImageSource = source;
            RailBrandIcon.Source = source;
            NarrowBrandIcon.Source = source;
            LoginBrandIcon.Source = source;
            StartupBrandIcon.Source = source;
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not refresh the brand SVG icon.");
        }
    }

    private void OnBackdropRootLoaded(object sender, RoutedEventArgs args)
    {
        if (_backdropAttached) return;
        _backdropAttached = true;
        _backdrop.Attach(this, Root, WorkbenchTitleBar, NavRail, Startup);
        UpdateLoginChrome(LoginGate.Visibility == Visibility.Visible);
    }

    private void UpdateLoginChrome(bool loginVisible)
    {
        bool startupVisible = Startup.Visibility == Visibility.Visible;
        _showWorkbenchTitle = !loginVisible && !startupVisible && WorkbenchLayer.Visibility == Visibility.Visible;
        Workspace.Visibility = loginVisible ? Visibility.Collapsed : Visibility.Visible;
        UpdateTitleLayout(Root.ActualWidth);
    }

    /// <summary>窄窗使用左侧图标和标题，宽窗使用标题栏的标准布局。
    /// <para>Use the left header in narrow windows and the native title layout in wide windows.</para></summary>
    /// <param name="width">根布局的可用宽度，单位为 DIP。 / Available root width in DIPs.</param>
    private void UpdateTitleLayout(double width)
    {
        bool standard = _showWorkbenchTitle && width >= 640;
        // [AI-Note] 窄窗左侧已包含工序台名称。登录和启动期间两处都隐藏。
        // [AI-Note] The narrow header already contains the name. Hide both during sign-in and startup.
        WorkbenchTitleCommands.Visibility = standard ? Visibility.Visible : Visibility.Collapsed;
        NarrowBrand.Visibility = _showWorkbenchTitle && !standard ? Visibility.Visible : Visibility.Collapsed;
        WorkbenchTitleBar.IconSource = standard ? _workbenchIconSource : null;
        WorkbenchTitleBar.Title = standard ? DemoText.Get("ShellTitle") : string.Empty;
        WorkbenchTitleBar.Subtitle = standard && width >= 700 ? DemoText.Get("ShellLine") : string.Empty;
    }

    /// <summary>
    /// 在 MainWindow 的 Startup Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies MainWindow subscribers of Startup Requested. Detach handlers when their owner exits.</para>
    /// </summary>
    public event Func<Task>? StartupRequested;

    private void OnNotificationCenterLoaded(object sender, RoutedEventArgs args) =>
        ((IndustrialNotificationCenter)sender).WindowContext = DfuiNotifications.FindWindowContext(Root);

    private async void OnStartDemoExport(object sender, RoutedEventArgs args)
    {
        var button = (Button)sender;
        button.IsEnabled = false;
        try { await _runtimeTasks.Enqueue("demo.export").Completion; }
        catch (Exception error) { _logger.LogWarning(error, "Could not start the simulated export."); }
        finally { button.IsEnabled = true; }
    }

    /// <summary>
    /// 在 MainWindow 中执行 Load，等待 RunAsync 返回后再继续后续处理。
    /// <para>Coordinates load in MainWindow, awaiting RunAsync before continuing.</para>
    /// </summary>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!await _navigation.NavigateAsync(WorkbenchRoutes.Overview, options: WorkbenchRoutes.TopLevel)</c>。 / Rejected when a guard holds, including <c>!await _navigation.NavigateAsync(WorkbenchRoutes.Overview, options: WorkbenchRoutes.TopLevel)</c>.</exception>
    public async Task LoadAsync(CancellationToken token)
    {
        if (_loading)
            return;

        _loading = true;
        try
        {
            Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = false;
            WorkbenchLayer.Visibility = Visibility.Collapsed;
            WorkbenchTitleCommands.Visibility = Visibility.Collapsed;
            Startup.Begin(DemoText.Get("ShellStarting"));
            UpdateLoginChrome(LoginGate.Visibility == Visibility.Visible);
            await _startupRunner.RunAsync(Startup.Report, token);
            if (!await _navigation.NavigateAsync(WorkbenchRoutes.Overview, options: WorkbenchRoutes.TopLevel))
                throw new InvalidOperationException(DemoText.Get("ShellOverviewUnavailable"));
            if (!_authService.IsAuthenticated || _authService.IsLocked)
            {
                LoginGate.PrepareForSignIn();
                LoginGate.Visibility = Visibility.Visible;
                UpdateLoginChrome(true);
            }
            await Startup.RevealAsync(token);
            WorkbenchLayer.Visibility = Visibility.Visible;
            UpdateLoginChrome(LoginGate.Visibility == Visibility.Visible);

            if (_authService.IsAuthenticated && !_authService.IsLocked)
            {
                bool needsInitialFocus = !Workspace.IsEnabled;
                Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = true;
                if (needsInitialFocus && _navigation.Current?.Key == WorkbenchRoutes.Overview)
                    OverviewNav.Focus(FocusState.Programmatic);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            _logger.LogError(error, "Unable to initialize the workbench catalog");
            Startup.ShowError(DemoText.Get("ShellWorkspaceLoadFailed"));
        }
        finally
        {
            _loading = false;
        }
    }

    /// <summary>
    /// MainWindow 处理 Report Host Failure 时使用 ShowError，结果受本次调用上下文约束。
    /// <para>Uses ShowError in the MainWindow path for report host failure.</para>
    /// </summary>
    public void ReportHostFailure() => Startup.ShowError(DemoText.Get("ShellHostFailed"), retryable: false);

    private void OnQuickFillAccount(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string account })
            LoginGate.FillCredentials(account, "123456", DfuiLoginKind.Password, acceptAgreement: true);
    }

    private void InitializeLoginLanguageSelector()
    {
        LoginLanguageLabel.Text = DemoText.Get("ShellLanguage");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(LoginLanguageSelector, LoginLanguageLabel.Text);
        foreach (var language in _languageService.AvailableLanguages)
        {
            var option = new ComboBoxItem { Content = language.NativeName, Tag = language.Tag };
            LoginLanguageSelector.Items.Add(option);
            if (language.Tag.Equals(_languageService.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
                LoginLanguageSelector.SelectedItem = option;
        }
        _languageSelectorReady = true;
    }

    private void OnLoginLanguageChanged(object sender, SelectionChangedEventArgs args)
    {
        if (!_languageSelectorReady || LoginLanguageSelector.SelectedItem is not ComboBoxItem { Tag: string tag }
            || tag.Equals(_languageService.CurrentLanguage, StringComparison.OrdinalIgnoreCase)) return;
        if (_authService.CurrentSession is not null) return;
        try
        {
            _languageService.SetLanguage(tag);
            // WinUI x:Uid values are loaded with the window. Restart before sign-in
            // so the whole application, including control templates, uses one language.
            var result = Microsoft.Windows.AppLifecycle.AppInstance.Restart("--dfui-language=" + tag);
            LoginLanguageStatus.Text = $"{DemoText.Get("ShellLanguageRestartFailed")} ({result})";
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not switch the workbench language.");
            LoginLanguageStatus.Text = DemoText.Get("ShellLanguageSwitchFailed");
        }
        LoginLanguageStatus.Visibility = Visibility.Visible;
    }

    private void OnUserAuthenticated(object? sender, DfuiUserSession session)
    {
        if (_authService.IsLocked)
            return;
        LoginGate.Visibility = Visibility.Collapsed;
        UpdateLoginChrome(false);
        Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = true;
        UpdateOperatorBadge(session);
        OverviewNav.Focus(FocusState.Programmatic);
    }

    private void OnLockWorkbench(object sender, RoutedEventArgs args) => _authService.Lock();

    private void OnLockStateChanged(object? sender, bool locked)
    {
        RefreshAlarmCommands();
        if (locked && LoginGate.Visibility != Visibility.Visible)
            ShowLockedWorkspace();
    }

    private void ShowLockedWorkspace()
    {
        LoginLanguageSelector.IsEnabled = _authService.CurrentSession is null;
        string notice = _authService.CurrentSession is { } s
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("ShellLockedAccount"),
                s.DisplayName, DemoAuthenticator.RoleLabel(s.Role))
            : DemoText.Get("ShellLocked");
        Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = false;
        LoginGate.PrepareForSignIn(notice);
        LoginGate.Visibility = Visibility.Visible;
        UpdateLoginChrome(true);
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session)
    {
        RefreshAlarmCommands();
        UpdateOperatorBadge(session);
        if (session is null)
            ShowLockedWorkspace();
    }

    private void UpdateOperatorBadge(DfuiUserSession? session)
    {
        if (session is null)
        {
            OperatorBadge.Visibility = Visibility.Collapsed;
            return;
        }

        OperatorBadge.Label = $"{session.DisplayName} · {DemoAuthenticator.RoleLabel(session.Role)}";
        OperatorBadge.Status = session.Role switch
        {
            DfuiRole.Administrator => IndustrialStatus.Attention,
            DfuiRole.Engineer => IndustrialStatus.Ready,
            _ => IndustrialStatus.Neutral
        };
        OperatorBadge.Visibility = Visibility.Visible;
    }

    private async void OnRetryStartup(object? sender, EventArgs args)
    {
        if (StartupRequested is { } start)
            await start();
    }

    private void OnReplayStartup(object sender, RoutedEventArgs args) => OnRetryStartup(sender, EventArgs.Empty);

    private async void OnNavigate(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string key } && _navigation.Current?.Key != key)
            await _navigation.NavigateAsync(key, options: WorkbenchRoutes.TopLevel);
    }

    private void OnNavigationCompleted(object? sender, DfuiNavigationContext context)
    {
        if (_navigation.CurrentView is IWorkbenchPage page)
            page.SetViewportWidth(WorkspaceFrame.ActualWidth);
        if (_navigation.CurrentView is SettingsPage settings)
        {
            if (_settingsPage is null)
            {
                _settingsPage = settings;
                settings.PinRailToggled += (_, pinned) =>
                {
                    if (Workspace.IsEnabled)
                        NavRail.SetPinned(pinned);
                };
                settings.ReplayStartupRequested += (_, _) => OnRetryStartup(this, EventArgs.Empty);
                settings.LockRequested += (_, _) => _authService.Lock();
            }
            settings.SyncPinState(NavRail.IsPinned);
            settings.DispatcherQueue.TryEnqueue(settings.ScrollToTop);
        }
    }

    private void OnTitleBarPaneToggle(TitleBar sender, object args)
    {
        if (Workspace.IsEnabled)
        {
            if (NavRail.IsMinimal)
                NavRail.ToggleMinimalPane();
            else
                NavRail.TogglePinned();
        }
    }

    private async void OnRailPinnedChanged(object? sender, bool pinned)
    {
        _settingsPage?.SyncPinState(pinned);
        _backdrop.RefreshRailChrome();
        try
        {
            await _configStore.UpdateAsync(settings => settings.IsNavigationRailPinned = pinned);
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not save navigation rail pin state.");
        }
    }

    private void OnRailExpansionChanged(object? sender, bool expanded)
    {
        _backdrop.RefreshRailChrome();
        var visibility = VisibilityOf(expanded);
        RailBrandCopy.Opacity = expanded ? 1 : 0;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(RailBrandTitle,
            expanded ? Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Content : Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(RailBrandText,
            expanded ? Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Content : Microsoft.UI.Xaml.Automation.Peers.AccessibilityView.Raw);
        RailBrandMarkLabel.Opacity = expanded ? 0 : 1;
        RailReplayLabel.Visibility = RailLockLabel.Visibility = visibility;
        RailActionExpanded.Visibility = visibility;
        RailActionCompact.Visibility = VisibilityOf(!expanded);
        UpdateRailToolTips(expanded);
        UpdateRailDensity(expanded, NavRail.ActualHeight);
    }

    private void UpdateRailToolTips(bool expanded)
    {
        foreach (var item in NavRail.MenuItems)
            UpdateRailToolTip(item, expanded);
        foreach (var item in NavRail.FooterItems.OfType<Button>())
            UpdateRailToolTip(item, expanded);
        UpdateRailToolTip(RailActionTile, expanded);
    }

    private static void UpdateRailToolTip(Button button, bool expanded)
    {
        if (expanded)
            button.ClearValue(ToolTipService.ToolTipProperty);
        else
            ToolTipService.SetToolTip(button, Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(button));
    }

    private void OnRailSizeChanged(object sender, SizeChangedEventArgs args)
        => UpdateRailDensity(NavRail.IsExpanded, args.NewSize.Height);

    private void OnTitleBarSizeChanged(object sender, SizeChangedEventArgs args)
    {
        if (NavRail is not null)
            UpdateRailDensity(NavRail.IsExpanded, NavRail.ActualHeight);
    }

    private void UpdateRailDensity(bool expanded, double height)
    {
        bool shortRail = height is > 0 and < 610;
        foreach (var item in NavRail.MenuItems)
            item.Height = shortRail ? 44 : 52;
        // Keep both brand presentations in the Auto row so expansion does not
        // move the menu. The SVG dimensions still determine the row height.
        RailBrand.Margin = new Thickness(expanded ? 18 : 20,
            WorkbenchTitleBar.ActualHeight + (shortRail ? 4 : 6), 10, 0);
        RailReplayButton.Height = RailLockButton.Height = shortRail ? 32 : 38;
        var inset = expanded ? 18 : 16;
        RailActionTile.Margin = new Thickness(inset, 0, inset, shortRail ? 12 : 22);
        RailActionTile.Height = expanded ? 44 : shortRail ? 76 : 96;
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs args)
    {
        UpdateTitleLayout(args.NewSize.Width);
        NavRail.SetMinimal(args.NewSize.Width < 640);
    }

    private void OnWorkspaceSizeChanged(object sender, SizeChangedEventArgs args)
    {
        var inset = IWorkbenchPage.PaddingFor(args.NewSize.Width);
        if (AlarmBannerHost is not null) AlarmBannerHost.Margin = new Thickness(inset.Left, 12, inset.Right, 0);
        if (_navigation?.CurrentView is IWorkbenchPage page)
            page.SetViewportWidth(args.NewSize.Width);
    }

    private static Visibility VisibilityOf(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}
