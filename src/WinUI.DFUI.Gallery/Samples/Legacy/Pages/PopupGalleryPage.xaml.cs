// ============================================================================
// 文件名称 / File Name   : PopupGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 PopupGalleryPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for PopupGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PopupGalleryPage。
//                          Map view data and interaction results to PopupGalleryPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 Pages 中组织 PopupGalleryPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for PopupGalleryPage in Pages.</para>
/// </summary>
public sealed partial class PopupGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private ContentDialog? _dialog;
    private PopupGalleryViewModel Model => (PopupGalleryViewModel)DataContext;
    /// <summary>
    /// 载入 PopupGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for PopupGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    public PopupGalleryPage() => InitializeComponent();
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
    public void OnNavigatedFrom(DfuiNavigationContext context)
    {
        _navigation = null;
        EditorFlyout.Hide(); ActionMenu.Hide(); ContextMenu.Hide(); Hint.IsOpen = false; _dialog?.Hide();
    }
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnDialog(object sender, RoutedEventArgs args)
    {
        if (_dialog is not null) return;
        var editor = new TextBox { Header = "工位编号", Style = (Style)Application.Current.Resources["DfTextBox"] };
        AutomationProperties.SetAutomationId(editor, "PopupDialogEditor");
        var dialog = new ContentDialog { XamlRoot = XamlRoot, RequestedTheme = ActualTheme,
            Style = (Style)Application.Current.Resources["DfContentDialog"], Title = "保存工位记录",
            TitleTemplate = (DataTemplate)Application.Current.Resources["DfContentDialogTitleTemplate"], Content = editor,
            PrimaryButtonText = "保存", CloseButtonText = "取消", DefaultButton = ContentDialogButton.Primary, IsPrimaryButtonEnabled = false };
        AutomationProperties.SetAutomationId(dialog, "PopupDialog");
        editor.TextChanged += (_, _) => dialog.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(editor.Text);
        _dialog = dialog;
        try
        {
            var result = await dialog.ShowAsync();
            Model.Outcome = result == ContentDialogResult.Primary ? "对话框：已保存 " + editor.Text : "对话框：已取消";
        }
        finally { if (ReferenceEquals(_dialog, dialog)) _dialog = null; }
    }
    private void OnFlyoutOpening(object sender, object args) => FlyoutContent.DataContext = DataContext;
    private void OnApplyNote(object sender, RoutedEventArgs args) { Model.Outcome = "浮层：" + Model.Note; EditorFlyout.Hide(); }
    private void OnMenuOpening(object sender, object args)
    {
        foreach (var item in ((MenuFlyout)sender).Items) BindMenu(item);
    }
    private void BindMenu(MenuFlyoutItemBase item)
    {
        item.DataContext = DataContext;
        if (item is MenuFlyoutSubItem sub) foreach (var child in sub.Items) BindMenu(child);
    }
    private void OnTooltip(object sender, RoutedEventArgs args)
    { Hint.PlacementTarget = TooltipButton; Hint.RequestedTheme = ActualTheme; Hint.IsOpen = !Hint.IsOpen; }
}
