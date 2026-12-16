using System.Collections.Generic;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

public sealed partial class TasksPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private readonly IDfuiTaskService _tasks;
    private DfuiNavigationContext? _route;
    private Guid? _returnExecution;

    public TasksPage(IDfuiTaskService tasks, IDfuiMessageBus messages)
    {
        _tasks = tasks;
        InitializeComponent();
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    public void SetViewportWidth(double width) => TasksWrap.Padding = IWorkbenchPage.PaddingFor(width);
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        OperationMessage.Text = "";
        // Children reconcile their rows during Loaded. Restore the native row, not its detached predecessor.
        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if (!ReferenceEquals(_route, context) || !IsLoaded) return;
            var list = Descendants(RuntimeTasks).OfType<ListView>().FirstOrDefault();
            var row = (RuntimeTasks.Items as IEnumerable<IndustrialTaskItem>)?
                .FirstOrDefault(item => item.Snapshot.ExecutionId == _returnExecution);
            if (context.Mode == NavigationMode.Back && row is not null && list is not null)
            {
                list.ScrollIntoView(row);
                list.UpdateLayout();
                if (list.ContainerFromItem(row) is Control container && container.Focus(FocusState.Programmatic)) return;
            }
            StartButton.Focus(FocusState.Programmatic);
        });
    }
    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;
    private async void OnExecutionInvoked(object? sender, DfuiTaskSnapshot snapshot)
    {
        if (_route is not { } route) return;
        _returnExecution = snapshot.ExecutionId;
        await route.Navigation.NavigateAsync(WorkbenchRoutes.TaskDetail, snapshot.ExecutionId, new(SelectionKey: WorkbenchRoutes.Tasks));
    }
    private void OnStart(object sender, RoutedEventArgs args)
    {
        try { _tasks.Enqueue("demo.export"); OperationMessage.Text = DemoText.Get("TasksQueued"); }
        catch (InvalidOperationException) { OperationMessage.Text = DemoText.Get("TasksQueueFailed"); }
    }
    private static IEnumerable<DependencyObject> Descendants(DependencyObject node)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
        {
            var child = VisualTreeHelper.GetChild(node, i);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}
