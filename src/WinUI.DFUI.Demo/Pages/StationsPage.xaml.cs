using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class StationsPage : Page, IWorkbenchPage
{
    public StationsPage(IDfuiTaskService tasks, IDfuiMessageBus messages)
    {
        InitializeComponent();
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    public void SetViewportWidth(double width) => StationWrap.Padding = IWorkbenchPage.PaddingFor(width);
}
