// ============================================================================
// 文件名称 / File Name   : MainWindow.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按登录选项生成参数说明 / Match parameter docs to the authentication option
//                          2026-12-30 Codex 会话切换时同步标题与工作区 / Sync title and workspace with the session
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 dfui-workbench MainWindow 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for dfui-workbench MainWindow in DFUI_APP_NAMESPACE.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 dfui-workbench MainWindow。
//                          Map view data and interaction results to dfui-workbench MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
// #if (with-auth)
using WinUI.DFUI.Security;
// #endif

namespace DFUI_APP_NAMESPACE;

/// <summary>
/// 在 DFUI_APP_NAMESPACE 中组织 dfui-workbench MainWindow 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for dfui-workbench MainWindow in DFUI_APP_NAMESPACE.</para>
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiStartupRunner _startup;
    private bool _ready;
    private bool _closed;
    // #if (with-auth)
    private readonly IDfuiAuthService _auth;
    // #endif

    /// <summary>
    /// 载入 MainWindow 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for MainWindow. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="navigation">为当前窗口的页面框架创建导航服务。 / Creates navigation for this window’s page frame.</param>
    /// <param name="startup">按启动任务依赖关系安排执行的服务。 / Service sequencing startup tasks according to dependencies.</param>
    /// <param name="config">提供界面语言与侧栏固定状态。 / Supplies the display language and pinned navigation state.</param>
    // #if (with-auth)
    /// <param name="auth">工作台登录和锁屏使用的身份验证服务。 / Authentication service for workbench sign-in and locking.</param>
    // #endif
    public MainWindow(IDfuiNavigationServiceFactory navigation,
        IDfuiStartupRunner startup, IDfuiConfigStore config
        // #if (with-auth)
        , IDfuiAuthService auth
        // #endif
        )
    {
        _startup = startup;
        var language = config.GetSection("workbench.language", WorkbenchText.Language);
        if (language is "zh-CN" or "en-US") WorkbenchText.SetLanguage(language);
        InitializeComponent();
        Title = "DfuiWorkbench";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = Microsoft.UI.Windowing.TitleBarHeightOption.Tall;
        var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (display is not null)
        {
            var area = display.WorkArea;
            int width = Math.Min(1200, area.Width), height = Math.Min(800, area.Height);
            AppWindow.MoveAndResize(new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height));
        }
        _navigation = navigation.Create(PageFrame);
        Rail.BindNavigation(_navigation);
        Rail.SetPinned(config.Snapshot.IsNavigationRailPinned);
        RailBrand.Visibility = Rail.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
        // #if (with-auth)
        _auth = auth;
        Login.BrandTitle = "DfuiWorkbench";
        Login.BindAuthService(auth);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        // #endif
        WorkbenchText.Changed += Localize;
        Closed += OnClosed;
        Localize();
    }

    /// <summary>
    /// 执行启动任务并打开首页。就绪后按当前会话决定是否显示工作区。
    /// <para>Run startup tasks and open the home page. Once ready, show the workspace only if the session permits it.</para>
    /// </summary>
    /// <param name="token">取消本次启动。 / Requests cancellation of startup.</param>
    /// <returns>启动和首页导航任务。 / Startup and home navigation task.</returns>
    /// <exception cref="InvalidOperationException">无法打开首页。 / The home route could not be opened.</exception>
    public async Task StartAsync(CancellationToken token)
    {
        Startup.Begin(WorkbenchText.Get("Starting"));
        await _startup.RunAsync(Startup.Report, token);
        if (!await _navigation.NavigateAsync("home")) throw new InvalidOperationException("Home route unavailable.");
        token.ThrowIfCancellationRequested();
        await Startup.RevealAsync(token);
        if (_closed) return;
        _ready = true;
        // #if (with-auth)
        Login.IsEnabled = true;
        // #endif
        UpdateSession();
    }

    /// <summary>
    /// 在启动层显示失败提示，当前窗口不提供重试。
    /// <para>Show the startup error without a retry action in this window.</para>
    /// </summary>
    public void ShowStartupFailure() => Startup.ShowError(WorkbenchText.Get("StartupFailure"), retryable: false);
    private void OnToggleRail(TitleBar sender, object args) { if (Rail.IsEnabled) Rail.TogglePinned(); }
    private void OnRailExpansion(object? sender, bool expanded) => RailBrand.Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
    // #if (with-auth)
    private void OnLock(object sender, RoutedEventArgs args) => _auth.Lock();
    private void OnSessionChanged(object? sender, DfuiUserSession? session) => UpdateSession();
    private void OnLockChanged(object? sender, bool locked) => UpdateSession();
    // #endif
    private void UpdateSession()
    {
        bool signedIn = _ready;
        // #if (with-auth)
        signedIn = signedIn && _auth.IsAuthenticated && !_auth.IsLocked;
        Login.Visibility = signedIn ? Visibility.Collapsed : Visibility.Visible;
        if (!signedIn) Login.PrepareForSignIn();
        // #endif
        // [AI-Note] 登录和锁屏时只保留拖动区与系统按钮，页面和会话信息一起隐藏。
        // [AI-Note] Keep window dragging and caption buttons while hiding pages and session details on lock.
        Rail.IsEnabled = signedIn;
        Rail.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        AppTitleBar.Title = signedIn ? Title : string.Empty;
        AppTitleBar.IsPaneToggleButtonVisible = signedIn;
        SessionLabel.Visibility = Rail.Visibility;
        Localize();
    }
    private void Localize()
    {
        HomeItem.Content = WorkbenchText.Get("Home");
        MonitorItem.Content = WorkbenchText.Get("Monitor");
        SettingsItem.Content = WorkbenchText.Get("Settings");
        string session = WorkbenchText.Get("Simulation");
        // #if (with-auth)
        LockItem.Content = WorkbenchText.Get("Lock");
        session = _auth.CurrentSession?.DisplayName ?? WorkbenchText.Get("SignInRequired");
        // #endif
        SessionLabel.Text = Rail.IsEnabled ? session : string.Empty;
    }
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _closed = true;
        WorkbenchText.Changed -= Localize;
        // #if (with-auth)
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
        // #endif
        Rail.BindNavigation(null);
        _navigation.Dispose();
        Closed -= OnClosed;
    }
}
