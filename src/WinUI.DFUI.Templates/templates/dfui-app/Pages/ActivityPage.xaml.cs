using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE.Pages;

public sealed partial class ActivityPage : Page
{
    private readonly IDfuiLogBuffer _logs;
    public ActivityPage(IDfuiTaskService tasks, IDfuiMessageBus messages, IDfuiLogBuffer logs)
    {
        _logs = logs;
        InitializeComponent();
        Heading.Text = AppText.Get("Activity");
        RefreshButton.Content = AppText.Get("RefreshLogs");
        Tasks.TaskService = tasks; Tasks.MessageBus = messages;
        Loaded += (_, _) => Refresh();
    }
    private void OnRefresh(object sender, RoutedEventArgs args) => Refresh();
    private void Refresh()
    {
        var entries = _logs.Read().Entries;
        Logs.ItemsSource = entries;
        Logs.State = entries.Count == 0 ? IndustrialViewState.Empty : IndustrialViewState.Content;
    }
}
