// ============================================================================
// 文件名称 / File Name   : LedMatrixGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 LedMatrixGalleryPage 的指示灯与点阵。
//                          Coordinates indicator cells for LedMatrixGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LedMatrixGalleryPage。
//                          Map view data and interaction results to LedMatrixGalleryPage.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 LedMatrixGalleryPage 的指示灯与点阵。
/// <para>Coordinates indicator cells for LedMatrixGalleryPage in Pages.</para>
/// </summary>
public sealed partial class LedMatrixGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private readonly IndustrialIoPoint[] _points;
    /// <summary>
    /// 载入 LedMatrixGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for LedMatrixGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="dispatcher">传给 LedMatrixGalleryPage 的 IDfuiDispatcher 输入。 / IDfuiDispatcher input to LedMatrixGalleryPage.</param>
    public LedMatrixGalleryPage(IDfuiDispatcher dispatcher)
    {
        InitializeComponent();
        _points = Enumerable.Range(0, 512).Select(i => new IndustrialIoPoint($"DI-{i:000}", string.Format(System.Globalization.CultureInfo.CurrentCulture, LegacyText.Get("LedInputName"), i / 8 + 1, i % 8 + 1), (IndustrialIoState)(i % 5), dispatcher)).ToArray();
        Matrix.ItemsSource = _points; Matrix.SelectedItem = _points[0];
    }
    private void OnCycle(object sender, RoutedEventArgs args)
    { if (Matrix.SelectedItem is IndustrialIoPoint point) point.State = (IndustrialIoState)(((int)point.State + 1) % 5); }
    private void OnBatch(object sender, RoutedEventArgs args)
    { foreach (var point in _points) point.State = (IndustrialIoState)(((int)point.State + 1) % 5); }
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
