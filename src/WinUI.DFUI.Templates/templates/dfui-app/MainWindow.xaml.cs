// ============================================================================
// 文件名称 / File Name   : MainWindow.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-30 Codex 会话切换时同步标题与工作区 / Sync title and workspace with the session
// 功能说明 / Description : 在 DFUI_APP_NAMESPACE 中组织 dfui-app MainWindow 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for dfui-app MainWindow in DFUI_APP_NAMESPACE.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 dfui-app MainWindow。
//                          Map view data and interaction results to dfui-app MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace DFUI_APP_NAMESPACE;

/// <summary>
/// 在 DFUI_APP_NAMESPACE 中组织 dfui-app MainWindow 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for dfui-app MainWindow in DFUI_APP_NAMESPACE.</para>
/// </summary>
public sealed partial class MainWindow : Window
{
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<MainWindow> _logger;
    private readonly IDfuiStartupRunner _startup;
    private bool _ready;

    /// <summary>
    /// 载入 MainWindow 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for MainWindow. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="navigation">为当前窗口的页面框架创建导航服务。 / Creates navigation for this window’s page frame.</param>
    /// <param name="auth">负责登录、锁定和会话通知的身份服务。 / Handles sign-in, locking and session events.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="startup">按启动任务依赖关系安排执行的服务。 / Service sequencing startup tasks according to dependencies.</param>
    public MainWindow(IDfuiNavigationServiceFactory navigation, IDfuiAuthService auth, ILogger<MainWindow> logger, IDfuiStartupRunner startup)
    {
        _auth = auth;
        _logger = logger;
        _startup = startup;
        InitializeComponent();
        Title = "DfuiStarter";
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        var display = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (display is not null)
        {
            var area = display.WorkArea;
            int width = Math.Min(1100, area.Width), height = Math.Min(760, area.Height);
            AppWindow.MoveAndResize(new(area.X + (area.Width - width) / 2, area.Y + (area.Height - height) / 2, width, height));
        }
        else AppWindow.Resize(new(800, 600));
        HomeItem.Content = AppText.Get("Home");
        ActivityItem.Content = AppText.Get("Activity");
        // #if (with-hmi)
        HmiItem.Content = AppText.Get("Hmi");
        // #endif
        Login.BrandTitle = "DfuiStarter";
        Login.BindAuthService(auth);
        _navigation = navigation.Create(PageFrame);
        _auth.SessionChanged += OnSessionChanged;
        _auth.LockStateChanged += OnLockChanged;
        Closed += OnClosed;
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
        token.ThrowIfCancellationRequested();
        await _startup.RunAsync((_, _) => { }, token);
        if (!await _navigation.NavigateAsync("home")) throw new InvalidOperationException("Home route unavailable.");
        _ready = true;
        StartupProgress.IsActive = false;
        StartupProgress.Visibility = Visibility.Collapsed;
        Login.IsEnabled = true;
        Navigation.SelectedItem = HomeItem;
        UpdateSession();
    }

    /// <summary>
    /// 停止进度环并显示启动失败提示。
    /// <para>Stop the progress ring and show the startup error.</para>
    /// </summary>
    public void ShowStartupFailure()
    {
        StartupFailure.Title = AppText.Get("StartupFailure");
        StartupFailure.IsOpen = true;
        StartupProgress.IsActive = false;
    }

    private async void OnNavigate(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (!_ready || !_auth.IsAuthenticated || _auth.IsLocked || args.InvokedItemContainer is not NavigationViewItem { Tag: string route }) return;
        try { await _navigation.NavigateAsync(route); }
        catch (Exception error) { _logger.LogError(error, "Navigation failed for {Route}", route); ShowStartupFailure(); }
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) => UpdateSession();
    private void OnLockChanged(object? sender, bool locked) => UpdateSession();
    private void UpdateSession()
    {
        bool signedIn = _ready && _auth.IsAuthenticated && !_auth.IsLocked;
        // [AI-Note] 锁定后收起页面树，避免登录页透出内容或焦点回到后台控件。
        // [AI-Note] Hide the page tree on lock to keep its content and focus out of the sign-in view.
        Navigation.IsEnabled = signedIn;
        Navigation.Visibility = signedIn ? Visibility.Visible : Visibility.Collapsed;
        AppTitleBar.Title = signedIn ? Title : string.Empty;
        Login.Visibility = _ready && !signedIn ? Visibility.Visible : Visibility.Collapsed;
        if (_ready && !signedIn) Login.PrepareForSignIn();
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _auth.SessionChanged -= OnSessionChanged;
        _auth.LockStateChanged -= OnLockChanged;
        _navigation.Dispose();
        Closed -= OnClosed;
    }
}
