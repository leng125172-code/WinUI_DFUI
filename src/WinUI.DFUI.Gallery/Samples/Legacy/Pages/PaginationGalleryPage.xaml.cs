// ============================================================================
// 文件名称 / File Name   : PaginationGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 PaginationGalleryPage 的分页与页码边界。
//                          Coordinates pagination and page limits for PaginationGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PaginationGalleryPage。
//                          Map view data and interaction results to PaginationGalleryPage.
// 关键约束 / Constraints : 总数改变时重新校验页码，避免访问空页。
//                          Recheck the page index after a count change.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 PaginationGalleryPage 的分页与页码边界。
/// <para>Coordinates pagination and page limits for PaginationGalleryPage in Pages.</para>
/// </summary>
public sealed partial class PaginationGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public PagedDevicesViewModel ViewModel { get; }
    /// <summary>
    /// 载入 PaginationGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for PaginationGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 PagedDevicesViewModel 值。 / PagedDevicesViewModel value used to initialize ViewModel.</param>
    public PaginationGalleryPage(PagedDevicesViewModel model) { ViewModel = model; InitializeComponent(); }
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
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
    /// <summary>
    /// 为 PaginationGalleryPage 约定 To View State 的调用边界，依据分页与页码边界的当前状态处理。
    /// <para>Defines the to view state operation for pagination and page limits within PaginationGalleryPage.</para>
    /// </summary>
    /// <param name="state">传给 ToViewState 的 DevicePageState 输入。 / DevicePageState input to ToViewState.</param>
    /// <returns>供调用方继续处理的 IndustrialViewState 结果。 / IndustrialViewState result for the caller of to view state.</returns>
    public IndustrialViewState ToViewState(DevicePageState state) => state switch
    { DevicePageState.Content => IndustrialViewState.Content, DevicePageState.Busy => IndustrialViewState.Busy, DevicePageState.Error => IndustrialViewState.Error, _ => IndustrialViewState.Empty };
    private async void OnDataList(object sender, RoutedEventArgs args)
    { if (_navigation is not null) await _navigation.NavigateAsync(WorkbenchRoutes.DataList, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnFailure(object sender, RoutedEventArgs args) => await ViewModel.FailNextAsync();
    private async void OnEmpty(object sender, RoutedEventArgs args) => await ViewModel.SelectDataAsync(true);
    private async void OnRestore(object sender, RoutedEventArgs args) => await ViewModel.SelectDataAsync(false);
    private async void OnRace(object sender, RoutedEventArgs args) => await ViewModel.RaceAsync();
}
