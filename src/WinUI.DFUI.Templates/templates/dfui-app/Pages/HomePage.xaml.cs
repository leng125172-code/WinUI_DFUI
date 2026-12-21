// ============================================================================
// 文件名称 / File Name   : HomePage.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 HomePage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for HomePage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 HomePage。
//                          Map view data and interaction results to HomePage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE.Pages;

/// <summary>
/// 在 Pages 中组织 HomePage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for HomePage in Pages.</para>
/// </summary>
public sealed partial class HomePage : Page
{
    private readonly IDfuiNotificationService _notifications;
    private readonly IDfuiTaskService _tasks;
    private readonly IDfuiThemeService _theme;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<HomePage> _logger;
    private CancellationTokenSource? _viewLifetime;
    /// <summary>
    /// 载入 HomePage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for HomePage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="notifications">传给 HomePage 的 IDfuiNotificationService 输入。 / IDfuiNotificationService input to HomePage.</param>
    /// <param name="tasks">传给 HomePage 的 IDfuiTaskService 输入。 / IDfuiTaskService input to HomePage.</param>
    /// <param name="theme">按当前主题刷新界面资源，跟随系统时需响应系统变化。 / Resolves UI resources and tracks system changes in automatic mode.</param>
    /// <param name="auth">读取当前登录会话并执行身份校验，权限判定以最新会话为准。 / Resolves and authenticates the current session. Recheck permissions when the session changes.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public HomePage(IDfuiNotificationService notifications, IDfuiTaskService tasks, IDfuiThemeService theme, IDfuiAuthService auth, ILogger<HomePage> logger)
    {
        _notifications = notifications; _tasks = tasks; _theme = theme; _auth = auth; _logger = logger;
        InitializeComponent();
        Heading.Text = AppText.Get("Home");
        Notify.Content = AppText.Get("Notify");
        TaskButton.Content = AppText.Get("StartTask");
        DialogButton.Content = AppText.Get("OpenDialog");
        ThemeButton.Content = AppText.Get("ToggleTheme");
        SignOutButton.Content = AppText.Get("SignOut");
        Loaded += (_, _) => { _viewLifetime = new(); TaskButton.IsEnabled = true; };
        Unloaded += (_, _) => { _viewLifetime?.Cancel(); _viewLifetime?.Dispose(); _viewLifetime = null; };
    }

    private void OnNotify(object sender, RoutedEventArgs args)
    {
        var result = _notifications.Show(new() { Title = AppText.Get("NotificationTitle"), Message = AppText.Get("NotificationMessage") });
        _logger.LogInformation("Notification request: {Status}", result.Status);
    }
    private async void OnStartTask(object sender, RoutedEventArgs args)
    {
        var lifetime = _viewLifetime;
        if (lifetime is null) return;
        var token = lifetime.Token;
        TaskButton.IsEnabled = false;
        try
        {
            var result = await _tasks.Enqueue("sample.task").Completion.WaitAsync(token);
            if (!IsLoaded || !ReferenceEquals(_viewLifetime, lifetime) || token.IsCancellationRequested) return;
            Outcome.Title = AppText.Get(result.State == DfuiTaskState.Succeeded ? "TaskCompleted" : "TaskStopped");
            Outcome.IsOpen = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { _logger.LogError(error, "Task request failed"); if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) ShowFailure(); }
        finally { if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) TaskButton.IsEnabled = true; }
    }
    private async void OnDialog(object sender, RoutedEventArgs args)
    {
        var lifetime = _viewLifetime;
        if (lifetime is null) return;
        var token = lifetime.Token;
        var context = DfuiDialogs.FindWindowContext(this);
        if (context is null) { ShowFailure(); return; }
        try
        {
            var result = await context.ShowAsync(new() { Title = AppText.Get("DialogTitle"), Message = AppText.Get("DialogMessage") },
                token);
            if (!IsLoaded || !ReferenceEquals(_viewLifetime, lifetime) || token.IsCancellationRequested) return;
            Outcome.Title = AppText.Get(result.Status == DfuiDialogStatus.Accepted ? "Accepted" : "Canceled");
            Outcome.IsOpen = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { _logger.LogError(error, "Dialog request failed"); if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) ShowFailure(); }
    }
    private void OnTheme(object sender, RoutedEventArgs args) =>
        _theme.SetTheme(_theme.ActualTheme == ElementTheme.Dark ? DfuiThemeMode.Light : DfuiThemeMode.Dark);
    private void OnSignOut(object sender, RoutedEventArgs args) => _auth.SignOut();
    private void ShowFailure() { Outcome.Title = AppText.Get("OperationFailed"); Outcome.Severity = InfoBarSeverity.Error; Outcome.IsOpen = true; }
}
