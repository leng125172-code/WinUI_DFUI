// ============================================================================
// 文件名称 / File Name   : TrendGalleryViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Trends 中组织 TrendGalleryViewModel 的时间序列与趋势曲线。
//                          Coordinates time series and trend plots for TrendGalleryViewModel in Trends.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 TrendGalleryViewModel。
//                          Map view data and interaction results to TrendGalleryViewModel.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Trends;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Trends;
/// <summary>
/// 在 Trends 中组织 TrendGalleryViewModel 的时间序列与趋势曲线。
/// <para>Coordinates time series and trend plots for TrendGalleryViewModel in Trends.</para>
/// </summary>
public sealed class TrendGalleryViewModel : ObservableObject,IDfuiViewModel
{
    private readonly IDfuiTrendStore _store;private DfuiTrendSnapshot? _snapshot;private DfuiTrendPoint? _selected;private int _series,_window=1,_plot=1;private bool _paused,_active=true,_applying,_pendingSelection;
    /// <summary>
    /// 为 TrendGalleryViewModel 绑定本次使用的依赖与初始条件（store）。
    /// <para>Initializes TrendGalleryViewModel with the supplied store context.</para>
    /// </summary>
    /// <param name="store">传给 TrendGalleryViewModel 的 IDfuiTrendStore 输入。 / IDfuiTrendStore input to TrendGalleryViewModel.</param>
    public TrendGalleryViewModel(IDfuiTrendStore store){_store=store;ClearSelectionCommand=new RelayCommand(()=>{_selected=null;OnPropertyChanged(nameof(Selected));});Refresh();}
    /// <summary>
    /// 将 TrendGalleryViewModel 的 Clear Selection 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear Selection through the command bound to TrendGalleryViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearSelectionCommand {get;}
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTrendSnapshot? Snapshot=>_snapshot;
    /// <summary>
    /// 供 TrendGalleryViewModel 处理时间序列与趋势曲线时使用的 Selected，按 DfuiTrendPoint? 契约传递。
    /// <para>Carries selected as DfuiTrendPoint? for time series and trend plots in TrendGalleryViewModel.</para>
    /// </summary>
    public DfuiTrendPoint? Selected
    {
        get=>_selected;
        set{if(_applying)return;if(value is null&&_selected is not null&&(_snapshot?.Points.Contains(_selected)??false)){OnPropertyChanged();return;}if(value is not null&&!(_snapshot?.Points.Contains(value)??false))return;SetProperty(ref _selected,value);}
    }
    /// <summary>
    /// 供 TrendGalleryViewModel 处理时间序列与趋势曲线时使用的 SeriesSelection，按 int 契约传递。
    /// <para>Carries series selection as int for time series and trend plots in TrendGalleryViewModel.</para>
    /// </summary>
    public int SeriesSelection{get=>_series;set{if(value is >=0 and <=2&&SetProperty(ref _series,value)){_selected=null;OnPropertyChanged(nameof(Selected));Refresh(true);}}}
    /// <summary>
    /// 由当前实例的 <c>_window;set{if(value is &gt;=0 and &lt;=2&amp;&amp;SetProperty(ref _window,value))Refresh(true);}}</c> 计算，读取时以 TrendGalleryViewModel 的状态为准。
    /// <para>Derived from <c>_window;set{if(value is &gt;=0 and &lt;=2&amp;&amp;SetProperty(ref _window,value))Refresh(true);}}</c> in the current TrendGalleryViewModel context.</para>
    /// </summary>
    public int WindowSelection{get=>_window;set{if(value is >=0 and <=2&&SetProperty(ref _window,value))Refresh(true);}}
    /// <summary>
    /// 供 TrendGalleryViewModel 处理时间序列与趋势曲线时使用的 PlotSelection，按 int 契约传递。
    /// <para>Carries plot selection as int for time series and trend plots in TrendGalleryViewModel.</para>
    /// </summary>
    public int PlotSelection{get=>_plot;set{if(value is >=0 and <=2&&SetProperty(ref _plot,value))OnPropertyChanged(nameof(MaximumPlotPoints));}}
    /// <summary>
    /// 用于 TrendGalleryViewModel 的 Maximum Plot Points 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum plot points in TrendGalleryViewModel. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumPlotPoints=>_plot switch{0=>64,2=>1024,_=>256};
    /// <summary>
    /// 供 TrendGalleryViewModel 在处理 Is Paused 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is paused in TrendGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsPaused{get=>_paused;set{if(SetProperty(ref _paused,value)){if(!value)Refresh();OnPropertyChanged(nameof(Status));}}}
    /// <summary>
    /// 供 TrendGalleryViewModel 在处理 Has Samples 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has samples in TrendGalleryViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasSamples=>_snapshot?.Points.Count>0;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status=>$"通道 {_snapshot?.Definition.Title}；窗口 {(_window==0?60:_window==1?300:900)} 秒；保留 {_snapshot?.RetainedCount??0} 点；窗口内 {_snapshot?.Points.Count??0} 点；淘汰 {_snapshot?.EvictedCount??0} 点"+(IsPaused?"；显示已暂停。":"；实时刷新。");
    /// <summary>
    /// 为 TrendGalleryViewModel 约定 Refresh 的调用边界，依据时间序列与趋势曲线的当前状态处理。
    /// <para>Defines the refresh operation for time series and trend plots within TrendGalleryViewModel.</para>
    /// </summary>
    public void Refresh()=>Refresh(false);
    private void Refresh(bool force)
    {
        if(!_active){_pendingSelection|=force;return;}
        if(IsPaused&&!force)return;
        _pendingSelection=false;
        string key=_series switch{1=>"cycle",2=>"pressure",_=>"wave"};var span=TimeSpan.FromSeconds(_window==0?60:_window==1?300:900);var snapshot=_store.ReadRecent(key,span);
        if(!force&&_snapshot is {} old&&old.Definition.Key==key&&old.Revision==snapshot.Revision&&(snapshot.Revision==0||old.From==snapshot.From&&old.To==snapshot.To))return;
        var selected=_selected;_snapshot=snapshot;_applying=true;
        try{OnPropertyChanged(nameof(Snapshot));_selected=selected is not null?snapshot.Points.FirstOrDefault(p=>ReferenceEquals(p,selected)):null;OnPropertyChanged(nameof(Selected));}
        finally{_applying=false;}
        OnPropertyChanged(nameof(HasSamples));OnPropertyChanged(nameof(Status));
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context){_active=true;Refresh(_pendingSelection);}
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)=>_active=false;
}
