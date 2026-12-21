// ============================================================================
// 文件名称 / File Name   : TrendGalleryPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 TrendGalleryPage 的时间序列与趋势曲线。
//                          Coordinates time series and trend plots for TrendGalleryPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TrendGalleryPage。
//                          Map view data and interaction results to TrendGalleryPage.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Trends;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;
/// <summary>
/// 在 Pages 中组织 TrendGalleryPage 的时间序列与趋势曲线。
/// <para>Coordinates time series and trend plots for TrendGalleryPage in Pages.</para>
/// </summary>
public sealed partial class TrendGalleryPage:Page,IDfuiNavigationAware
{
    private readonly IDfuiTrendStore _store;private readonly DispatcherQueueTimer _timer;private IDfuiNavigationService? _navigation;private DateTimeOffset? _next;private int _batch;
    /// <summary>
    /// 绑定当前视图的状态和操作，不能跨页面实例共享短期交互状态。
    /// <para>Supplies state and actions for this view without sharing transient interaction across page instances.</para>
    /// </summary>
    public TrendGalleryViewModel ViewModel{get;}
    /// <summary>
    /// 载入 TrendGalleryPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for TrendGalleryPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="model">用于初始化 ViewModel 的 TrendGalleryViewModel 值。 / TrendGalleryViewModel value used to initialize ViewModel.</param>
    /// <param name="store">传给 TrendGalleryPage 的 IDfuiTrendStore 输入。 / IDfuiTrendStore input to TrendGalleryPage.</param>
    /// <param name="theme">传给 TrendGalleryPage 的 IDfuiThemeService 输入。 / IDfuiThemeService input to TrendGalleryPage.</param>
    public TrendGalleryPage(TrendGalleryViewModel model,IDfuiTrendStore store,IDfuiThemeService theme)
    {
        ViewModel=model;_store=store;InitializeComponent();theme.RegisterElement(this);_timer=DispatcherQueue.CreateTimer();_timer.Interval=TimeSpan.FromMilliseconds(250);_timer.Tick+=(_,_)=>ViewModel.Refresh();Loaded+=(_,_)=>{ViewModel.Refresh();_timer.Start();};Unloaded+=(_,_)=>_timer.Stop();
    }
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
    /// <summary>
    /// 为 TrendGalleryPage 约定 To State 的调用边界，依据时间序列与趋势曲线的当前状态处理。
    /// <para>Defines the to state operation for time series and trend plots within TrendGalleryPage.</para>
    /// </summary>
    /// <param name="hasSamples">传给 ToState 的 bool 输入。 / bool input to ToState.</param>
    /// <returns>供调用方继续处理的 IndustrialViewState 结果。 / IndustrialViewState result for the caller of to state.</returns>
    public IndustrialViewState ToState(bool hasSamples)=>hasSamples?IndustrialViewState.Content:IndustrialViewState.Empty;
    private async void OnParameters(object sender,RoutedEventArgs args){if(_navigation is {} navigation)await navigation.NavigateAsync(WorkbenchRoutes.Parameters);}
    private void OnBack(object sender,RoutedEventArgs args)=>_navigation?.GoBack();
    private async void OnSeed(object sender,RoutedEventArgs args)
    {
        int batch=++_batch;SeedButton.IsEnabled=GapButton.IsEnabled=SampleButton.IsEnabled=false;ViewModel.SeriesSelection=0;Operation.Text="后台注入中…";
        try{var start=_next??DateTimeOffset.UtcNow.AddMinutes(-4);await Task.Run(()=>{for(int i=0;i<10000;i++)_store.Write("wave",start.AddMilliseconds(i*20),i%997==0?null:i==4999?-1000:i==5000?1000:50+20*Math.Sin(i*.02));});_next=start.AddMilliseconds(200000);ViewModel.Refresh();Operation.Text=$"注入完成：10000 点；批次 {batch}。";}
        catch(Exception error){Operation.Text="注入失败："+error.Message;}
        finally{SeedButton.IsEnabled=GapButton.IsEnabled=SampleButton.IsEnabled=true;}
    }
    private void Append(double? value){var now=_next??DateTimeOffset.UtcNow;var result=_store.Write("wave",now,value);_next=now.AddMilliseconds(20);ViewModel.Refresh();Operation.Text=(value.HasValue?"追加采样：":"写入缺口：")+result;}
    private void OnGap(object sender,RoutedEventArgs args)=>Append(null);
    private void OnSample(object sender,RoutedEventArgs args)=>Append(42);
}
