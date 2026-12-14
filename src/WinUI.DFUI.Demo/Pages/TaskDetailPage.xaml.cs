using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class TaskDetailPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    public TaskDetailPage(IDfuiTaskService tasks)
    {
        InitializeComponent();
        TaskCard.TaskService = tasks;
    }
    public void SetViewportWidth(double width) => DetailWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        BackButton.IsEnabled = context.Navigation.CanGoBack;
        WorkbenchFocus.Restore(this, BackButton);
    }
    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;
    private void OnBack(object sender, RoutedEventArgs args) => _route?.Navigation.GoBack();
    private async void OnExecutionRetried(object? sender, DfuiTaskHandle execution)
    {
        if (_route is not { } route) return;
        if (!await route.Navigation.NavigateAsync(WorkbenchRoutes.TaskDetail, execution.ExecutionId, new(SelectionKey: WorkbenchRoutes.Tasks)))
        {
            NavigationMessage.Text = DemoText.Get("TaskDetailRetryNavigationFailed");
            NavigationMessage.Visibility = Visibility.Visible;
        }
    }
}
