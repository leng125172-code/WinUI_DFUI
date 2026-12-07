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

public sealed partial class HomePage : Page
{
    private readonly IDfuiNotificationService _notifications;
    private readonly IDfuiTaskService _tasks;
    private readonly ILogger<HomePage> _logger;
    private CancellationTokenSource? _viewLifetime;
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
