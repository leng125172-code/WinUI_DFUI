// ============================================================================
// 文件名称 / File Name   : FeedbackGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 FeedbackGalleryPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for FeedbackGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 FeedbackGalleryPage。
//                          Map view data and interaction results to FeedbackGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 FeedbackGalleryPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for FeedbackGalleryPage in Pages.</para>
/// </summary>
public sealed partial class FeedbackGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    private async void OnOpenPopups(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Popups, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenNavigation(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Navigation, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenInteractions(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Interactions, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenConfirmation(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Confirmation, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenNumPad(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.NumPad, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenHmi(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Hmi, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenLedMatrix(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.LedMatrix, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenSteps(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Steps, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private async void OnOpenWorkspace(object sender, RoutedEventArgs args)
    { if (_navigation is { } navigation) await navigation.NavigateAsync(WorkbenchRoutes.Workspace, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    /// <summary>
    /// 载入 FeedbackGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for FeedbackGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    public FeedbackGalleryPage() => InitializeComponent();
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => GalleryWrap.Padding = IWorkbenchPage.PaddingFor(width);
    private void OnRestoreNotices(object sender, RoutedEventArgs args)
    { Information.IsOpen = Success.IsOpen = Warning.IsOpen = Error.IsOpen = true; }
    private void OnSelectState(object sender, RoutedEventArgs args)
    {
        if (DataContext is FeedbackGalleryViewModel model && sender is Button { Tag: string text }
            && Enum.TryParse<IndustrialViewState>(text, out var state)) model.Select(state);
    }
}
