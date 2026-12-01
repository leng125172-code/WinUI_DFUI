using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using Windows.Graphics;

namespace WinUI.DFUI.Demo;

public sealed partial class MainWindow : Window
{
    private readonly IDfuiStartupRunner _startupRunner;
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiAuthService _authService;
    private readonly IDfuiConfigStore _configStore;
    private readonly LineTelemetryService _telemetry;
    private readonly ILogger<MainWindow> _logger;
    private SettingsPage? _settingsPage;
    private bool _loading;

    public MainWindow(
        IDfuiStartupRunner startupRunner,
        IDfuiNavigationServiceFactory navigation,
        IDfuiAuthService authService,
        IDfuiConfigStore configStore,
        LineTelemetryService telemetry,
        ILogger<MainWindow> logger)
    {
        _startupRunner = startupRunner;
        _authService = authService;
        _configStore = configStore;
        _telemetry = telemetry;
        _logger = logger;
        InitializeComponent();
        _navigation = navigation.Create(WorkspaceFrame);
        _navigation.Navigated += OnNavigationCompleted;
        NavRail.BindNavigation(_navigation);

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(WorkbenchTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

        LoginGate.DemoVerificationCodeHint = "演示动态验证码：202688";
        LoginGate.DemoScanRequest = new(DfuiLoginKind.QrScan, "SCAN-TERMINAL", "OK");
        LoginGate.BindAuthService(_authService);
        LoginGate.HeroImageSource = new Uri("ms-appx:///Assets/login-hero.png");
        NavRail.SetPinned(_configStore.Snapshot.IsNavigationRailPinned);
        UpdateRailPinLabel(NavRail.IsPinned);
        UpdateRailToolTips(NavRail.IsExpanded);
        NavRail.PinnedChanged += OnRailPinnedChanged;

        Startup.RetryRequested += OnRetryStartup;
        _authService.SessionChanged += OnSessionChanged;
        _authService.LockStateChanged += OnLockStateChanged;
        Closed += (_, _) =>
        {
            _authService.SessionChanged -= OnSessionChanged;
            _authService.LockStateChanged -= OnLockStateChanged;
            NavRail.PinnedChanged -= OnRailPinnedChanged;
            _navigation.Navigated -= OnNavigationCompleted;
            NavRail.BindNavigation(null);
            _navigation.Dispose();
        };
        Root.ActualThemeChanged += (_, _) => UpdateTitleBarIconColor();
        UpdateTitleBarIconColor();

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

    public event Func<Task>? StartupRequested;

    public async Task LoadAsync(CancellationToken token)
    {
        if (_loading)
            return;

        _loading = true;
        try
        {
            Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = false;
            Startup.Begin("正在启动");
            await _startupRunner.RunAsync(Startup.Report, token);
            if (!await _navigation.NavigateAsync(WorkbenchRoutes.Overview, options: WorkbenchRoutes.TopLevel))
                throw new InvalidOperationException("无法打开生产总览。");
            if (!_authService.IsAuthenticated || _authService.IsLocked)
            {
                LoginGate.PrepareForSignIn();
                LoginGate.Visibility = Visibility.Visible;
            }
            await Startup.RevealAsync(token);

            if (_authService.IsAuthenticated && !_authService.IsLocked)
            {
                Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = true;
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
            Startup.ShowError("工作区数据未能加载。请重试。");
        }
        finally
        {
            _loading = false;
        }
    }

    public void ReportHostFailure() => Startup.ShowError("应用初始化失败。关闭窗口后重新启动。", retryable: false);

    private void OnQuickFillAccount(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string account })
            LoginGate.FillCredentials(account, "123456", DfuiLoginKind.Password, acceptAgreement: true);
    }

    private void OnUserAuthenticated(object? sender, DfuiUserSession session)
    {
        if (_authService.IsLocked)
            return;
        LoginGate.Visibility = Visibility.Collapsed;
        Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = true;
        UpdateOperatorBadge(session);
        OverviewNav.Focus(FocusState.Programmatic);
    }

    private void OnLockWorkbench(object sender, RoutedEventArgs args) => _authService.Lock();

    private void OnLockStateChanged(object? sender, bool locked)
    {
        if (locked && LoginGate.Visibility != Visibility.Visible)
            ShowLockedWorkspace();
    }

    private void ShowLockedWorkspace()
    {
        string notice = _authService.CurrentSession is { } s
            ? $"工作台已锁定（原登录：{s.DisplayName} · {DemoAuthenticator.RoleLabel(s.Role)}）· 请重新验证身份"
            : "工作台已锁定 · 请重新登录";
        Workspace.IsEnabled = ReplayButton.IsEnabled = RailReplayButton.IsEnabled = false;
        LoginGate.PrepareForSignIn(notice);
        LoginGate.Visibility = Visibility.Visible;
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session)
    {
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
            page.SetViewportWidth(Root.ActualWidth);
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

    private void UpdateTitleBarIconColor()
    {
        if (DfuiThemeResources.GetBrush(Root, "DfInk") is Microsoft.UI.Xaml.Media.SolidColorBrush ink)
            WorkbenchIconBrush.Color = ink.Color;
    }

    private void OnTitleBarPaneToggle(TitleBar sender, object args)
        => ToggleNavigationRail();

    private void OnRailPinClick(object sender, RoutedEventArgs args)
        => ToggleNavigationRail();

    private void ToggleNavigationRail()
    {
        if (!Workspace.IsEnabled)
            return;
        NavRail.TogglePinned();
    }

    private void UpdateRailPinLabel(bool pinned)
    {
        var label = pinned ? "取消固定侧栏" : "固定侧栏";
        RailPinLabel.Text = label;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(RailPinButton, label);
        UpdateRailToolTip(RailPinButton, NavRail.IsExpanded);
    }

    private async void OnRailPinnedChanged(object? sender, bool pinned)
    {
        UpdateRailPinLabel(pinned);
        _settingsPage?.SyncPinState(pinned);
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
        var visibility = VisibilityOf(expanded);
        RailBrandText.Visibility = visibility;
        RailReplayLabel.Visibility = RailLockLabel.Visibility = RailAboutLabel.Visibility = visibility;
        RailPinLabel.Visibility = visibility;
        RailPinContent.ColumnSpacing = expanded ? 19 : 0;
        RailPinIconColumn.Width = expanded ? new GridLength(20) : new GridLength(1, GridUnitType.Star);
        RailPinLabelColumn.Width = expanded ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        RailPinButton.Padding = expanded ? new Thickness(12, 0, 8, 0) : new Thickness(0);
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
        UpdateRailToolTip(RailPinButton, expanded);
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

    private void UpdateRailDensity(bool expanded, double height)
    {
        bool shortRail = height is > 0 and < 610;
        foreach (var item in NavRail.MenuItems)
            item.Height = shortRail ? 44 : 52;
        RailBrand.Height = shortRail ? 62 : 108;
        RailBrand.Margin = new Thickness(15, shortRail ? 16 : 22, 10, 0);
        RailReplayButton.Height = RailLockButton.Height = RailAboutButton.Height = shortRail ? 32 : 38;
        var inset = expanded ? 18 : 16;
        RailActions.Margin = new Thickness(inset, 0, inset, shortRail ? 12 : 22);
        RailActionTile.Height = expanded ? 44 : shortRail ? 76 : 96;
    }

    private async void OnAbout(object sender, RoutedEventArgs args)
    {
        var version = typeof(IndustrialNavigationRail).Assembly.GetName().Version?.ToString(3);
        var user = _authService.CurrentSession is { } s ? $"{s.DisplayName} ({s.Account} · {DemoAuthenticator.RoleLabel(s.Role)})" : "未登录";
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot,
            RequestedTheme = Root.ActualTheme,
            Title = "关于工序台",
            Content = $"WinUI.DFUI {version} (IHost 托管架构)\n当前操作员：{user}\n后台遥测心跳：#{_telemetry.HeartbeatCount}\n设备状态与公告取自本地模拟数据。",
            CloseButtonText = "关闭"
        };
        await dialog.ShowAsync();
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs args)
    {
        WorkbenchTitleBar.Subtitle = args.NewSize.Width < 500 ? "" : "装配线 A";
        if (_navigation?.CurrentView is IWorkbenchPage page)
            page.SetViewportWidth(args.NewSize.Width);
    }

    private static Visibility VisibilityOf(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}

public sealed record StationDisplay(string Code, string Heading, string Detail, IndustrialStatus Status, string Label)
{
    public static StationDisplay From(Station station)
    {
        var (status, label) = station.State switch
        {
            StationState.Running => (IndustrialStatus.Ready, "运行中"),
            StationState.Attention => (IndustrialStatus.Attention, "待关注"),
            StationState.Fault => (IndustrialStatus.Fault, "故障"),
            StationState.Idle => (IndustrialStatus.Neutral, "空闲"),
            _ => (IndustrialStatus.Neutral, "离线")
        };
        return new(station.Code, $"{station.Code}  {station.Name}", station.Detail, status, label);
    }
}
