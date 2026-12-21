// ============================================================================
// 文件名称 / File Name   : NavigationGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 NavigationGalleryPage 的页面导航与选中状态。
//                          Coordinates page navigation and selection for NavigationGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NavigationGalleryPage。
//                          Map view data and interaction results to NavigationGalleryPage.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 NavigationGalleryPage 的页面导航与选中状态。
/// <para>Coordinates page navigation and selection for NavigationGalleryPage in Pages.</para>
/// </summary>
public sealed partial class NavigationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public NavigationGalleryViewModel ViewModel { get; }
    private bool _observingOverflow;
    /// <summary>
    /// 载入 NavigationGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for NavigationGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 NavigationGalleryViewModel 值。 / NavigationGalleryViewModel value used to initialize ViewModel.</param>
    public NavigationGalleryPage(NavigationGalleryViewModel model)
    {
        ViewModel = model; InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_observingOverflow) return;
        _observingOverflow = true;
        Commands.LayoutUpdated += OnCommandLayoutUpdated;
        OnCommandLayoutUpdated(null, null!);
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        Commands.LayoutUpdated -= OnCommandLayoutUpdated;
        _observingOverflow = false;
    }
    private void OnCommandLayoutUpdated(object? sender, object args)
    {
        // The native overflow getter changes without a dependency-property callback
        // on the pinned SDK. Read the settled layout and change only mismatched styles.
        foreach (var item in Commands.PrimaryCommands)
        {
            if (item is AppBarButton button) UpdateOverflowStyle(button, button.IsInOverflow ? "DfAppBarButtonOverflow" : "DfAppBarButton");
            else if (item is AppBarToggleButton toggle) UpdateOverflowStyle(toggle, toggle.IsInOverflow ? "DfAppBarToggleButtonOverflow" : "DfAppBarToggleButton");
        }
    }
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) { _navigation = context.Navigation; BackButton.IsEnabled = _navigation.CanGoBack; }
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) { Commands.IsOpen = false; _navigation = null; }
    private async void OnPagination(object sender, RoutedEventArgs args)
    { if (_navigation is not null) await _navigation.NavigateAsync(WorkbenchRoutes.Pagination, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private void OnAddTab(TabView sender, object args) => ViewModel.AddDocument();
    private void OnCloseTab(TabView sender, TabViewTabCloseRequestedEventArgs args)
    { if ((args.Item as NavigationDocument ?? args.Tab.DataContext as NavigationDocument) is { } document) ViewModel.CloseDocument(document); }
    private void OnPathClicked(BreadcrumbBar sender, BreadcrumbBarItemClickedEventArgs args) => ViewModel.NavigatePath(args.Index);
    private void OnResetPath(object sender, RoutedEventArgs args) => ViewModel.ResetPath();
    private static void UpdateOverflowStyle(Control control, string key)
    {
        var style = (Style)Application.Current.Resources[key];
        if (!ReferenceEquals(control.Style, style)) control.Style = style;
    }
}
