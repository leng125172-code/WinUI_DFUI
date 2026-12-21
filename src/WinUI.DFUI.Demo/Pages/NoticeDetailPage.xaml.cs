// ============================================================================
// 文件名称 / File Name   : NoticeDetailPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 NoticeDetailPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for NoticeDetailPage in Pages.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NoticeDetailPage。
//                          Map view data and interaction results to NoticeDetailPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 NoticeDetailPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for NoticeDetailPage in Pages.</para>
/// </summary>
public sealed partial class NoticeDetailPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private IDfuiNavigationService? _navigation;

    /// <summary>
    /// 载入 NoticeDetailPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for NoticeDetailPage. Access named elements only after initialization.</para>
    /// </summary>
    public NoticeDetailPage() => InitializeComponent();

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
        _navigation = context.Navigation;
        BackButton.IsEnabled = _navigation.CanGoBack;
        WorkbenchFocus.Restore(this, BackButton);
    }

    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;

    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
}
