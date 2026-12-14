using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class StationsPage : Page, IWorkbenchPage
{
    public StationsPage(IDfuiTaskService tasks, IDfuiMessageBus messages)
    {
        InitializeComponent();
        StationsHeader.Title = DemoText.Get("StationsTitle");
        StationsHeader.Subtitle = DemoText.Get("StationsSubtitle");
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    public void SetViewportWidth(double width) => StationWrap.Padding = IWorkbenchPage.PaddingFor(width);
}
