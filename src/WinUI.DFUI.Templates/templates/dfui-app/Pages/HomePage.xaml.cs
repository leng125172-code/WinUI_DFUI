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

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class HomeViewModel
{
    public string Intro => AppText.Get("Intro");
}

public sealed partial class HomePage : Page
{
    private readonly IDfuiNotificationService _notifications;
    private readonly IDfuiTaskService _tasks;
    private readonly IDfuiThemeService _theme;
    private readonly IDfuiAuthService _auth;
    private readonly ILogger<HomePage> _logger;
    private CancellationTokenSource? _viewLifetime;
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
