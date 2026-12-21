// ============================================================================
// 文件名称 / File Name   : ParameterGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 ParameterGalleryPage 的参数编辑、校验与提交。
//                          Coordinates parameter editing, validation and submission for ParameterGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ParameterGalleryPage。
//                          Map view data and interaction results to ParameterGalleryPage.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Parameters;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 ParameterGalleryPage 的参数编辑、校验与提交。
/// <para>Coordinates parameter editing, validation and submission for ParameterGalleryPage in Pages.</para>
/// </summary>
public sealed partial class ParameterGalleryPage:Page,IWorkbenchPage,IDfuiNavigationAware
{
    private readonly DispatcherQueueTimer _timer;
    private IDfuiNavigationService? _navigation;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public ParameterGalleryViewModel ViewModel{get;}
    /// <summary>
    /// 载入 ParameterGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for ParameterGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 ParameterGalleryViewModel 值。 / ParameterGalleryViewModel value used to initialize ViewModel.</param>
    /// <param name="theme">传给 ParameterGalleryPage 的 IDfuiThemeService 输入。 / IDfuiThemeService input to ParameterGalleryPage.</param>
    public ParameterGalleryPage(ParameterGalleryViewModel model,IDfuiThemeService theme)
    {
        ViewModel=model;InitializeComponent();theme.RegisterElement(this);_timer=DispatcherQueue.CreateTimer();_timer.Interval=TimeSpan.FromMilliseconds(300);_timer.Tick+=(_,_)=>ViewModel.Session.RefreshAccess();
        Loaded+=(_,_)=>_timer.Start();Unloaded+=(_,_)=>_timer.Stop();
    }
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width)=>GalleryWrap.Padding=IWorkbenchPage.PaddingFor(width);
    /// <summary>
    /// 按本次导航上下文准备页面，缓存页面重新进入时也会触发。
    /// <para>Prepares the page for this navigation, including re-entry into a cached page.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedTo(DfuiNavigationContext context){_navigation=context.Navigation;BackButton.IsEnabled=_navigation.CanGoBack;}
    /// <summary>
    /// 在离开页面时结束本次导航作用域，不能假定页面已被销毁。
    /// <para>Ends the navigation scope on departure without assuming the page was destroyed.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void OnNavigatedFrom(DfuiNavigationContext context){_navigation=null;_timer.Stop();}
    private void OnBack(object sender,RoutedEventArgs args)=>_navigation?.GoBack();
}
