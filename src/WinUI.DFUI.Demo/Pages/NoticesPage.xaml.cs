// ============================================================================
// 文件名称 / File Name   : NoticesPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 NoticesPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for NoticesPage in Pages.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NoticesPage。
//                          Map view data and interaction results to NoticesPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using Microsoft.UI.Xaml.Automation;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 NoticesPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for NoticesPage in Pages.</para>
/// </summary>
public sealed partial class NoticesPage : Page, IDfuiNavigationAware, IWorkbenchPage
{
    private DfuiNavigationContext? _route;
    private Control? _returnFocus;
    private double _returnOffset;

    /// <summary>
    /// 载入 NoticesPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for NoticesPage. Access named elements only after initialization.</para>
    /// </summary>
    public NoticesPage()
    {
        InitializeComponent();
        NoticesHeader.Title = DemoText.Get("NoticesTitle");
        CategoryFilter.Header = DemoText.Get("NoticesCategoryHeader");
        CategoryFilter.Items.Add(DemoText.Get("NoticesAllCategory"));
        CategoryFilter.Items.Add(DemoText.Get("NoticesMaintenanceCategory"));
        CategoryFilter.Items.Add(DemoText.Get("NoticesQualityCategory"));
        CategoryFilter.Items.Add(DemoText.Get("NoticesProductionCategory"));
        AutomationProperties.SetName(NoticeList, DemoText.Get("NoticesListName"));
    }

    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => NoticesWrap.Padding = IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// NoticesPage 处理 Focus Category 时使用 Restore，结果受本次调用上下文约束。
    /// <para>Uses Restore in the NoticesPage path for focus category.</para>
    /// </summary>
    public void FocusCategory() => WorkbenchFocus.Restore(this, CategoryFilter);

    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context)
    {
        _route = context;
        if (context.Mode == NavigationMode.Back)
        {
            var focus = _returnFocus ?? CategoryFilter;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!ReferenceEquals(_route, context) || !IsLoaded)
                    return;
                NoticesScroll.UpdateLayout();
                NoticesScroll.ChangeView(null, _returnOffset, null, disableAnimation: true);
                focus.Focus(FocusState.Programmatic);
            });
        }
        _returnFocus = null;
    }

    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context) => _route = null;

    private void OnCategoryChanged(object sender, SelectionChangedEventArgs args) =>
        NoticesScroll?.ChangeView(null, 0, null, disableAnimation: true);

    private async void OnNoticeClicked(object sender, ItemClickEventArgs args)
    {
        if (_route is not { } route || args.ClickedItem is not Notice notice)
            return;
        _returnFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
        _returnOffset = NoticesScroll.VerticalOffset;
        await route.Navigation.NavigateAsync(WorkbenchRoutes.Detail, notice.Id, new(SelectionKey: route.SelectionKey));
    }
}
