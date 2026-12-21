// ============================================================================
// 文件名称 / File Name   : DataListGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 DataListGalleryPage 的列表数据与选择。
//                          Coordinates list data and selection for DataListGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DataListGalleryPage。
//                          Map view data and interaction results to DataListGalleryPage.
// 关键约束 / Constraints : 刷新集合后重新核对选中项，避免沿用失效下标。
//                          Recheck selection after collection changes instead of reusing stale indices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 DataListGalleryPage 的列表数据与选择。
/// <para>Coordinates list data and selection for DataListGalleryPage in Pages.</para>
/// </summary>
public sealed partial class DataListGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public DeviceListViewModel ViewModel { get; }
    /// <summary>
    /// 载入 DataListGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for DataListGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 DeviceListViewModel 值。 / DeviceListViewModel value used to initialize ViewModel.</param>
    public DataListGalleryPage(DeviceListViewModel model) { ViewModel = model; InitializeComponent(); }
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
    /// 为 DataListGalleryPage 约定 To View State 的调用边界，依据列表数据与选择的当前状态处理。
    /// <para>Defines the to view state operation for list data and selection within DataListGalleryPage.</para>
    /// </summary>
    /// <param name="state">传给 ToViewState 的 DevicePageState 输入。 / DevicePageState input to ToViewState.</param>
    /// <returns>供调用方继续处理的 IndustrialViewState 结果。 / IndustrialViewState result for the caller of to view state.</returns>
    public IndustrialViewState ToViewState(DevicePageState state) => state switch
    { DevicePageState.Content => IndustrialViewState.Content, DevicePageState.Busy => IndustrialViewState.Busy, DevicePageState.Error => IndustrialViewState.Error, _ => IndustrialViewState.Empty };
    private async void OnTree(object sender, RoutedEventArgs args)
    { if (_navigation is not null) await _navigation.NavigateAsync(WorkbenchRoutes.Tree, options: new(SelectionKey: WorkbenchRoutes.Feedback)); }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnFailure(object sender, RoutedEventArgs args) => await ViewModel.LoadAsync(ViewModel.PageIndex, fail: true);
}
