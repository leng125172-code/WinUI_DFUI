// ============================================================================
// 文件名称 / File Name   : OverviewPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 OverviewPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for OverviewPage in Pages.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 OverviewPage。
//                          Map view data and interaction results to OverviewPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 OverviewPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for OverviewPage in Pages.</para>
/// </summary>
public sealed partial class OverviewPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    private Control? _returnFocus;
    private readonly IDfuiWindowManager _windows;

    /// <summary>
    /// 载入 OverviewPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for OverviewPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    /// <param name="messages">用于初始化 MessageBus 的 IDfuiMessageBus 值。 / IDfuiMessageBus value used to initialize MessageBus.</param>
    /// <param name="windows">传给 OverviewPage 的 IDfuiWindowManager 输入。 / IDfuiWindowManager input to OverviewPage.</param>
    public OverviewPage(IDfuiTaskService tasks, IDfuiMessageBus messages, IDfuiWindowManager windows)
    {
        _windows = windows;
        InitializeComponent();
        OverviewHeader.Title = DemoText.Get("OverviewTitle");
        OverviewHeader.Subtitle = DemoText.Get("OverviewSubtitle");
        OpenTelemetryButton.Content = DemoText.Get("OverviewOpenTelemetry");
        TotalMetric.Title = DemoText.Get("OverviewTotal");
        MetricTwo.Title = DemoText.Get("OverviewActive");
        MetricThree.Title = DemoText.Get("OverviewAlerts");
        FeaturedNoticesLabel.Text = DemoText.Get("OverviewFeaturedNotices");
        AllNoticesButton.Content = DemoText.Get("OverviewAllNotices");
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    private void OnOpenTelemetry(object sender, RoutedEventArgs args) => _windows.OpenSecondary<TelemetryWindow>("telemetry");

    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width)
    {
        OverviewWrap.Padding = IWorkbenchPage.PaddingFor(width);
        bool stack = width < 560;
        MetricCol2.Width = MetricCol3.Width = stack ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        Grid.SetColumn(MetricTwo, stack ? 0 : 1);
        Grid.SetColumn(MetricThree, stack ? 0 : 2);
        Grid.SetRow(MetricTwo, stack ? 1 : 0);
        Grid.SetRow(MetricThree, stack ? 2 : 0);
    }

    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        if (context.Mode == NavigationMode.Back)
            WorkbenchFocus.Restore(this, _returnFocus);
        _returnFocus = null;
    }

    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;

    private async void OnAllNotices(object sender, RoutedEventArgs args)
    {
        if (_route?.Navigation is { } navigation &&
            await navigation.NavigateAsync(WorkbenchRoutes.Notices, options: WorkbenchRoutes.TopLevel) &&
            navigation.CurrentView is NoticesPage notices)
        {
            notices.FocusCategory();
        }
    }

    private async void OnFeatureInvoked(object? sender, FeatureItem feature)
    {
        if (_route is not { } route)
            return;
        _returnFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
        await route.Navigation.NavigateAsync(WorkbenchRoutes.Detail, feature.Id, new(SelectionKey: route.SelectionKey));
    }
}
