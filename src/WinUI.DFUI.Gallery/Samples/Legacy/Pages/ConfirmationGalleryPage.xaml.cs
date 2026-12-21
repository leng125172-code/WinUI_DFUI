// ============================================================================
// 文件名称 / File Name   : ConfirmationGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 ConfirmationGalleryPage 的操作确认。
//                          Coordinates operator confirmation for ConfirmationGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ConfirmationGalleryPage。
//                          Map view data and interaction results to ConfirmationGalleryPage.
// 关键约束 / Constraints : 取消或中断不得视作确认成功。
//                          Cancellation or interruption cannot count as confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 ConfirmationGalleryPage 的操作确认。
/// <para>Coordinates operator confirmation for ConfirmationGalleryPage in Pages.</para>
/// </summary>
public sealed partial class ConfirmationGalleryPage : Page, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private int _holds, _slides;
    /// <summary>
    /// 将 ConfirmationGalleryPage 的 Hold 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Hold through the command bound to ConfirmationGalleryPage. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand HoldCommand { get; }
    /// <summary>
    /// 将 ConfirmationGalleryPage 的 Slide 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Slide through the command bound to ConfirmationGalleryPage. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand SlideCommand { get; }
    /// <summary>
    /// 载入 ConfirmationGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for ConfirmationGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    public ConfirmationGalleryPage()
    {
        HoldCommand = new RelayCommand(() => { _holds++; ShowCounts(); });
        SlideCommand = new RelayCommand(() => { _slides++; ShowCounts(); });
        InitializeComponent(); ShowCounts();
    }
    private void ShowCounts() => SampleStatus.Text = string.Format(CultureInfo.CurrentCulture, LegacyText.Get("ConfirmationDemoCounts"), _holds, _slides);
    private void OnDisable(object sender, RoutedEventArgs args) => HoldAction.IsEnabled = SlideAction.IsEnabled = ((CheckBox)sender).IsChecked != true;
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
    public void OnNavigatedFrom(DfuiNavigationContext context) { HoldAction.Cancel(); SlideAction.Cancel(); _navigation = null; }
}
