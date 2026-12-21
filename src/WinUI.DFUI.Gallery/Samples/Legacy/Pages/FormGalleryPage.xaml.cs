// ============================================================================
// 文件名称 / File Name   : FormGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 FormGalleryPage 的表单输入与校验。
//                          Coordinates form input and validation for FormGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 FormGalleryPage。
//                          Map view data and interaction results to FormGalleryPage.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Forms;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 FormGalleryPage 的表单输入与校验。
/// <para>Coordinates form input and validation for FormGalleryPage in Pages.</para>
/// </summary>
public sealed partial class FormGalleryPage : Page, IWorkbenchPage, IDfuiNavigationAware
{
    private IDfuiNavigationService? _navigation;
    private long _focusGeneration;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public DeviceFormViewModel ViewModel { get; }
    /// <summary>
    /// 载入 FormGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for FormGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 DeviceFormViewModel 值。 / DeviceFormViewModel value used to initialize ViewModel.</param>
    public FormGalleryPage(DeviceFormViewModel model) { ViewModel = model; InitializeComponent(); }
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
    public void OnNavigatedFrom(DfuiNavigationContext context) { _navigation = null; ++_focusGeneration; }
    /// <summary>
    /// 为 FormGalleryPage 约定 Visible 的调用边界，依据表单输入与校验的当前状态处理。
    /// <para>Defines the visible operation for form input and validation within FormGalleryPage.</para>
    /// </summary>
    /// <param name="value">传给 Visible 的 bool 输入。 / bool input to Visible.</param>
    /// <returns>供调用方继续处理的 Visibility 结果。 / Visibility result for the caller of visible.</returns>
    public Visibility Visible(bool value) => value ? Visibility.Visible : Visibility.Collapsed;
    private void OnOpenTable(object sender, RoutedEventArgs args) => _ = _navigation?.NavigateAsync(WorkbenchRoutes.Table);
    private void OnBack(object sender, RoutedEventArgs args) => _navigation?.GoBack();
    private async void OnSave(object sender, RoutedEventArgs args)
    {
        long generation = ++_focusGeneration;
        await ViewModel.SaveAsync();
        if (generation == _focusGeneration && IsLoaded && ViewModel.Errors.FirstOrDefault() is { } error) FocusField(error.FieldKey);
    }
    private void OnErrorInvoked(object sender, object error) { if (error is FormValidationIssue issue) FocusField(issue.FieldKey); }
    private void FocusField(string key)
    { _ = key switch { nameof(DeviceFormViewModel.Name) => NameField.FocusEditor(), nameof(DeviceFormViewModel.Code) => CodeField.FocusEditor(), nameof(DeviceFormViewModel.IntervalText) => IntervalField.FocusEditor(), _ => false }; }
}
