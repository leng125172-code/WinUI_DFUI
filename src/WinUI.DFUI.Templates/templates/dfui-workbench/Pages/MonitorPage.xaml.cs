using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE.Pages;

public sealed partial class MonitorPage : Page
{
    private readonly IDfuiLogBuffer _logs;
    public MonitorPage(IDfuiTaskService tasks, IDfuiMessageBus messages, IDfuiLogBuffer logs)
    {
        _logs = logs;
        InitializeComponent();
        Localize();
        Tasks.TaskService = tasks; Tasks.MessageBus = messages;
        Loaded += (_, _) => { WorkbenchText.Changed += Localize; Localize(); Refresh(); };
        Unloaded += (_, _) => WorkbenchText.Changed -= Localize;
    }
    private void Localize()
    {
        Heading.Text = WorkbenchText.Get("Monitor");
        RefreshButton.Content = WorkbenchText.Get("RefreshLogs");
        // #if (with-hmi)
        Gauge.Label = WorkbenchText.Get("Pressure");
        // #endif
    }
    private void OnRefresh(object sender, RoutedEventArgs args) => Refresh();
    private void Refresh()
    {
        var entries = _logs.Read().Entries;
        Logs.ItemsSource = entries;
        Logs.State = entries.Count == 0 ? IndustrialViewState.Empty : IndustrialViewState.Content;
    }
}
