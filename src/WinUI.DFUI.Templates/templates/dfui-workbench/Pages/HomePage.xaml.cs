// ============================================================================
// 文件名称 / File Name   : HomePage.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 HomePage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for HomePage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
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
    private readonly ILogger<HomePage> _logger;
    private CancellationTokenSource? _viewLifetime;
    /// <summary>
    /// 载入 HomePage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for HomePage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="notifications">传给 HomePage 的 IDfuiNotificationService 输入。 / IDfuiNotificationService input to HomePage.</param>
    /// <param name="tasks">传给 HomePage 的 IDfuiTaskService 输入。 / IDfuiTaskService input to HomePage.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public HomePage(IDfuiNotificationService notifications, IDfuiTaskService tasks, ILogger<HomePage> logger)
    {
        _notifications = notifications; _tasks = tasks; _logger = logger;
        InitializeComponent();
        Localize();
        Loaded += (_, _) => { _viewLifetime = new(); TaskButton.IsEnabled = true; WorkbenchText.Changed += Localize; Localize(); };
        Unloaded += (_, _) => { _viewLifetime?.Cancel(); _viewLifetime?.Dispose(); _viewLifetime = null; WorkbenchText.Changed -= Localize; };
    }

    private void OnNotify(object sender, RoutedEventArgs args)
    {
        var result = _notifications.Show(new() { Title = WorkbenchText.Get("NotificationTitle"), Message = WorkbenchText.Get("NotificationMessage") });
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
            Outcome.Title = WorkbenchText.Get(result.State == DfuiTaskState.Succeeded ? "TaskCompleted" : "TaskStopped");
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
            var result = await context.ShowAsync(new() { Title = WorkbenchText.Get("DialogTitle"), Message = WorkbenchText.Get("DialogMessage") },
                token);
            if (!IsLoaded || !ReferenceEquals(_viewLifetime, lifetime) || token.IsCancellationRequested) return;
            Outcome.Title = WorkbenchText.Get(result.Status == DfuiDialogStatus.Accepted ? "Accepted" : "Canceled");
            Outcome.IsOpen = true;
        }
        catch (OperationCanceledException) { }
        catch (Exception error) { _logger.LogError(error, "Dialog request failed"); if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) ShowFailure(); }
    }
    private void Localize()
    {
        Heading.Text = WorkbenchText.Get("Home");
        IntroText.Text = WorkbenchText.Get("WorkbenchIntro");
        Notify.Content = WorkbenchText.Get("Notify");
        TaskButton.Content = WorkbenchText.Get("StartTask");
        DialogButton.Content = WorkbenchText.Get("OpenDialog");
    }
    private void ShowFailure() { Outcome.Title = WorkbenchText.Get("OperationFailed"); Outcome.Severity = InfoBarSeverity.Error; Outcome.IsOpen = true; }
}
