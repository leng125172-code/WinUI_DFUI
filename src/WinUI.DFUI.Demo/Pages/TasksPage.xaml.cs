// ============================================================================
// 文件名称 / File Name   : TasksPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 TasksPage 的后台任务与进度。
//                          Coordinates background tasks and progress for TasksPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TasksPage。
//                          Map view data and interaction results to TasksPage.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Pages 中组织 TasksPage 的后台任务与进度。
/// <para>Coordinates background tasks and progress for TasksPage in Pages.</para>
/// </summary>
public sealed partial class TasksPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private readonly IDfuiTaskService _tasks;
    private DfuiNavigationContext? _route;
    private Guid? _returnExecution;

    /// <summary>
    /// 载入 TasksPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for TasksPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    /// <param name="messages">用于初始化 MessageBus 的 IDfuiMessageBus 值。 / IDfuiMessageBus value used to initialize MessageBus.</param>
    public TasksPage(IDfuiTaskService tasks, IDfuiMessageBus messages)
    {
        _tasks = tasks;
        InitializeComponent();
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => TasksWrap.Padding = IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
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
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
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
