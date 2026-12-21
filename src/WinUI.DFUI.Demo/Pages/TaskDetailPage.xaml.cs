// ============================================================================
// 文件名称 / File Name   : TaskDetailPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 TaskDetailPage 的后台任务与进度。
//                          Coordinates background tasks and progress for TaskDetailPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TaskDetailPage。
//                          Map view data and interaction results to TaskDetailPage.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 TaskDetailPage 的后台任务与进度。
/// <para>Coordinates background tasks and progress for TaskDetailPage in Pages.</para>
/// </summary>
public sealed partial class TaskDetailPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    /// <summary>
    /// 载入 TaskDetailPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for TaskDetailPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    public TaskDetailPage(IDfuiTaskService tasks)
    {
        InitializeComponent();
        TaskCard.TaskService = tasks;
    }
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => DetailWrap.Padding = IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        BackButton.IsEnabled = context.Navigation.CanGoBack;
        WorkbenchFocus.Restore(this, BackButton);
    }
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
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
