// ============================================================================
// 文件名称 / File Name   : HmiGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 HmiGalleryPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for HmiGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 HmiGalleryPage。
//                          Map view data and interaction results to HmiGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 HmiGalleryPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for HmiGalleryPage in Pages.</para>
/// </summary>
public sealed partial class HmiGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private readonly HmiGalleryModel _model = new();
    /// <summary>
    /// 载入 HmiGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for HmiGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    public HmiGalleryPage() { InitializeComponent(); DataContext = _model; }
    private void OnGaugeSizeChanged(object sender, SizeChangedEventArgs args)
    {
        bool wide = args.NewSize.Width >= 660;
        SecondGaugeColumn.Width = new(wide ? 1 : 0, GridUnitType.Star);
        Grid.SetColumn(LevelGauge, wide ? 1 : 0); Grid.SetRow(LevelGauge, wide ? 0 : 1);
    }
    private void OnSample(object sender, RoutedEventArgs args)
    {
        if (sender is Button { Tag: string sample }) _model.Value = sample switch { "Normal" => 3.5, "Warning" => 6.5, "Fault" => 9, "Above" => 12, _ => double.NaN };
    }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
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
}
