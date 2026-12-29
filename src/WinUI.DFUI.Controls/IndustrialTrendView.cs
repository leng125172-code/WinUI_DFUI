// ============================================================================
// 文件名称 / File Name   : IndustrialTrendView.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 按当前界面语言显示采样点数、缺口和极值 / Localize sample counts, gaps and extrema
//                          2026-12-30 Codex 限制密集折线在峰谷处的描边外扩 / Bound the stroke at sharp peaks in dense series
// 功能说明 / Description : 在 Controls 中组织 TrendView 的时间序列与趋势曲线。
//                          Coordinates time series and trend plots for TrendView in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TrendView。
//                          Map view data and interaction results to TrendView.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using WinUI.DFUI.Trends;
using Windows.Foundation;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 TrendView 的时间序列与趋势曲线。
/// <para>Bounded native vector trend geometry with a native virtualizing sample list. Applications own capture, queries and pause.</para>
/// </summary>
public class IndustrialTrendView : Control
{
    /// <summary>
    /// Snapshot 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSnapshotChanged。
    /// <para>Snapshot defaults to <c>null</c> in metadata. Effective changes invoke OnSnapshotChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SnapshotProperty=DependencyProperty.Register(nameof(Snapshot),typeof(DfuiTrendSnapshot),typeof(IndustrialTrendView),new PropertyMetadata(null,OnSnapshotChanged));
    /// <summary>
    /// SelectedPoint 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSelectedChanged。
    /// <para>SelectedPoint defaults to <c>null</c> in metadata. Effective changes invoke OnSelectedChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedPointProperty=DependencyProperty.Register(nameof(SelectedPoint),typeof(DfuiTrendPoint),typeof(IndustrialTrendView),new PropertyMetadata(null,OnSelectedChanged));
    /// <summary>
    /// MaximumPlotPoints 的元数据默认值为 <c>1024</c>，有效值变化时调用 OnSnapshotChanged。
    /// <para>MaximumPlotPoints defaults to <c>1024</c> in metadata. Effective changes invoke OnSnapshotChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MaximumPlotPointsProperty=DependencyProperty.Register(nameof(MaximumPlotPoints),typeof(int),typeof(IndustrialTrendView),new PropertyMetadata(1024,OnSnapshotChanged));
    /// <summary>
    /// PlotBrush 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>PlotBrush uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty PlotBrushProperty=DependencyProperty.Register(nameof(PlotBrush),typeof(Brush),typeof(IndustrialTrendView),new PropertyMetadata(null));
    /// <summary>
    /// Header 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Header uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty=DependencyProperty.Register(nameof(Header),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    /// <summary>
    /// Footer 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Footer uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty=DependencyProperty.Register(nameof(Footer),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Empty</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Empty</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty=DependencyProperty.Register(nameof(State),typeof(IndustrialViewState),typeof(IndustrialTrendView),new PropertyMetadata(IndustrialViewState.Empty));
    /// <summary>
    /// 供 IndustrialTrendView 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTrendView.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty=DependencyProperty.Register(nameof(Description),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    /// <summary>
    /// RetryCommand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RetryCommand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandProperty=DependencyProperty.Register(nameof(RetryCommand),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    /// <summary>
    /// DataPoints 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>DataPoints uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DataPointsProperty=DependencyProperty.Register(nameof(DataPoints),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    /// <summary>
    /// 供 IndustrialTrendView 的绑定和样式定位 SummaryText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTrendView.SummaryText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SummaryTextProperty=DependencyProperty.Register(nameof(SummaryText),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialTrendView 的绑定和样式定位 SelectionText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTrendView.SelectionText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SelectionTextProperty=DependencyProperty.Register(nameof(SelectionText),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    private readonly List<Shape> _shapes=[];private Canvas? _plot;private ListView? _samples;private IndustrialStateView? _state;private DfuiTrendPlot? _geometry;private bool _attached;
    /// <summary>
    /// 建立 IndustrialTrendView 的初始状态，供时间序列与趋势曲线使用。
    /// <para>Prepares the initial IndustrialTrendView state for time series and trend plots.</para>
    /// </summary>
    public IndustrialTrendView(){DefaultStyleKey=typeof(IndustrialTrendView);Loaded+=(_,_)=>{_attached=true;Attach();Refresh();};Unloaded+=(_,_)=>{_attached=false;Detach();ClearShapes();};ActualThemeChanged+=(_,_)=>Render();}
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiTrendSnapshot? Snapshot {get=>(DfuiTrendSnapshot?)GetValue(SnapshotProperty);set=>SetValue(SnapshotProperty,value);}
    /// <summary>
    /// 由 IndustrialTrendView 的绑定或样式提供 SelectedPoint，本地赋值时注意依赖属性优先级。
    /// <para>Controls selected point on IndustrialTrendView. Local values take precedence over styles.</para>
    /// </summary>
    public DfuiTrendPoint? SelectedPoint {get=>(DfuiTrendPoint?)GetValue(SelectedPointProperty);set=>SetValue(SelectedPointProperty,value);}
    /// <summary>
    /// 由 IndustrialTrendView 的绑定或样式提供 MaximumPlotPoints，本地赋值时注意依赖属性优先级。
    /// <para>Controls maximum plot points on IndustrialTrendView. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value is &lt;4 or &gt;10000</c>。 / Rejected when a guard holds, including <c>value is &lt;4 or &gt;10000</c>.</exception>
    public int MaximumPlotPoints {get=>(int)GetValue(MaximumPlotPointsProperty);set{if(value is <4 or >10000)throw new ArgumentOutOfRangeException(nameof(value));SetValue(MaximumPlotPointsProperty,value);}}
    /// <summary>
    /// 由 IndustrialTrendView 的绑定或样式提供 PlotBrush，本地赋值时注意依赖属性优先级。
    /// <para>Controls plot brush on IndustrialTrendView. Local values take precedence over styles.</para>
    /// </summary>
    public Brush? PlotBrush {get=>(Brush?)GetValue(PlotBrushProperty);set=>SetValue(PlotBrushProperty,value);}
    /// <summary>
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header {get=>GetValue(HeaderProperty);set=>SetValue(HeaderProperty,value);}
    /// <summary>
    /// 允许页面通过 Footer 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom footer content for the control template.</para>
    /// </summary>
    public object? Footer {get=>GetValue(FooterProperty);set=>SetValue(FooterProperty,value);}
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State {get=>(IndustrialViewState)GetValue(StateProperty);set=>SetValue(StateProperty,value);}
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description {get=>(string)GetValue(DescriptionProperty);set=>SetValue(DescriptionProperty,value);}
    /// <summary>
    /// 将 Retry 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates retry to a bound command subject to execution availability.</para>
    /// </summary>
    public System.Windows.Input.ICommand? RetryCommand {get=>(System.Windows.Input.ICommand?)GetValue(RetryCommandProperty);set=>SetValue(RetryCommandProperty,value);}
    /// <summary>
    /// 由 IndustrialTrendView 的绑定或样式提供 DataPoints，本地赋值时注意依赖属性优先级。
    /// <para>Controls data points on IndustrialTrendView. Local values take precedence over styles.</para>
    /// </summary>
    public IReadOnlyList<DfuiTrendPoint> DataPoints=>(IReadOnlyList<DfuiTrendPoint>?)GetValue(DataPointsProperty)??Array.Empty<DfuiTrendPoint>();
    /// <summary>
    /// 呈现 IndustrialTrendView 的 Summary Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialTrendView summary text.</para>
    /// </summary>
    public string SummaryText=>(string)GetValue(SummaryTextProperty);
    /// <summary>
    /// 呈现 IndustrialTrendView 的 Selection Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialTrendView selection text.</para>
    /// </summary>
    public string SelectionText=>(string)GetValue(SelectionTextProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var oldSamples=_samples;var oldState=_state;Detach();ClearShapes();base.OnApplyTemplate();
        _plot=GetTemplateChild("PART_Plot") as Canvas;_samples=GetTemplateChild("PART_Samples") as ListView;_state=GetTemplateChild("PART_State") as IndustrialStateView;
        if(oldSamples is not null&&!ReferenceEquals(oldSamples,_samples)){oldSamples.ClearValue(ListView.SelectedItemProperty);oldSamples.ClearValue(ListView.ItemsSourceProperty);oldSamples.IsEnabled=false;}
        if(oldState is not null&&!ReferenceEquals(oldState,_state))oldState.ClearValue(IndustrialStateView.RetryCommandProperty);
        Attach();Refresh();
    }
    private void Attach(){Detach();if(_attached&&_plot is not null){_plot.SizeChanged+=OnSize;_plot.PointerPressed+=OnPointer;}}
    private void Detach(){if(_plot is not null){_plot.SizeChanged-=OnSize;_plot.PointerPressed-=OnPointer;}}
    private void OnSize(object sender,SizeChangedEventArgs args)=>Render();
    private void OnPointer(object sender,PointerRoutedEventArgs args)
    {
        if(!_attached||!IsLoaded||!IsEnabled||State!=IndustrialViewState.Content||_plot is null||_samples is null||Snapshot is null)return;
        var point=args.GetCurrentPoint(_plot);if(!point.Properties.IsLeftButtonPressed||_plot.ActualWidth<=8)return;
        double x=Math.Clamp((point.Position.X-4)/(_plot.ActualWidth-8),0,1);
        var selected=DataPoints.Where(p=>p.Value.HasValue).MinBy(p=>Math.Abs((double)(p.Timestamp-Snapshot.From).Ticks/(Snapshot.To-Snapshot.From).Ticks-x));
        if(selected is not null){_samples.SelectedItem=selected;_samples.ScrollIntoView(selected);_samples.Focus(FocusState.Programmatic);args.Handled=true;}
    }
    private static void OnSnapshotChanged(DependencyObject owner,DependencyPropertyChangedEventArgs args)=>((IndustrialTrendView)owner).Refresh();
    private static void OnSelectedChanged(DependencyObject owner,DependencyPropertyChangedEventArgs args)=>((IndustrialTrendView)owner).RefreshSelection();
    private void Refresh()
    {
        _geometry=Snapshot is {} snapshot?DfuiTrendPlot.Build(snapshot,Math.Clamp(MaximumPlotPoints,4,10000)):null;
        SetValue(DataPointsProperty,Snapshot?.Points??Array.Empty<DfuiTrendPoint>());
        string Number(double? value)=>value?.ToString("G6",CultureInfo.CurrentCulture)??"—";
        SetValue(SummaryTextProperty, _geometry is { } plot
            ? string.Format(CultureInfo.CurrentCulture, ControlsText.Get("TrendSummaryFormat"),
                Snapshot!.Definition.Title, Snapshot.Definition.Unit, DataPoints.Count, plot.GapCount,
                Number(plot.Minimum), Number(plot.Maximum), plot.Vertices.Count, plot.ValidPointCount)
            : ControlsText.Get("TrendEmpty"));
        RefreshSelection();
    }
    private void RefreshSelection(){SetValue(SelectionTextProperty,SelectedPoint is {} selected&&DataPoints.Any(p=>ReferenceEquals(p,selected))?selected.ToString()+" "+Snapshot?.Definition.Unit:"");Render();}
    private void ClearShapes(){if(_plot is not null)foreach(var shape in _shapes){shape.ClearValue(Shape.StrokeProperty);shape.ClearValue(Shape.FillProperty);_plot.Children.Remove(shape);}_shapes.Clear();}
    private void Brush(Shape shape,DependencyProperty property)=>shape.SetBinding(property,new Binding{Source=this,Path=new(nameof(PlotBrush))});
    private void Render()
    {
        ClearShapes();if(!_attached||_plot is null||_geometry is null||_plot.ActualWidth<=8||_plot.ActualHeight<=8)return;
        double width=_plot.ActualWidth-8,height=_plot.ActualHeight-8;Polyline? line=null;
        foreach(var vertex in _geometry.Vertices)
        {
            if (line is null || vertex.BreakBefore)
            {
                // [AI-Note] 锐角斜接会越过顶点留白，圆角描边只向外延伸半个线宽。
                // [AI-Note] A miter can cross the vertex margin. A round join extends by half the stroke width.
                line = new Polyline
                {
                    Points = new PointCollection(),
                    StrokeThickness = 2,
                    StrokeLineJoin = PenLineJoin.Round,
                    IsHitTestVisible = false
                };
                Brush(line, Shape.StrokeProperty);
                _shapes.Add(line);
                _plot.Children.Add(line);
            }
            line.Points.Add(new Point(4+vertex.X*width,4+(1-vertex.Y)*height));
        }
        foreach(var single in _shapes.OfType<Polyline>().Where(p=>p.Points.Count==1).ToArray()){var dot=new Ellipse{Width=4,Height=4,IsHitTestVisible=false};Brush(dot,Shape.FillProperty);Canvas.SetLeft(dot,single.Points[0].X-2);Canvas.SetTop(dot,single.Points[0].Y-2);_shapes.Add(dot);_plot.Children.Add(dot);}
        if(SelectedPoint is {Value:{} value} selected&&Snapshot is {} snapshot&&DataPoints.Any(p=>ReferenceEquals(p,selected))&&_geometry.Minimum is {} min&&_geometry.Maximum is {} max)
        {
            double scale=Math.Max(Math.Abs(min),Math.Abs(max)),span=scale==0?0:max/scale-min/scale;
            double x=(double)(selected.Timestamp-snapshot.From).Ticks/(snapshot.To-snapshot.From).Ticks,y=span==0?.5:(value/scale-min/scale)/span;
            var marker=new Ellipse{Width=8,Height=8,StrokeThickness=1,IsHitTestVisible=false};Brush(marker,Shape.FillProperty);Canvas.SetLeft(marker,Math.Clamp(x,0,1)*width);Canvas.SetTop(marker,(1-Math.Clamp(y,0,1))*height);_shapes.Add(marker);_plot.Children.Add(marker);
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer()=>new TrendPeer(this);
    private sealed class TrendPeer(IndustrialTrendView owner):FrameworkElementAutomationPeer(owner)
    {
    /// <inheritdoc />
    /// <remarks>
    /// 提供供自动化客户端识别控件类型的稳定名称。
    /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
    /// </remarks>
    protected override string GetClassNameCore()=>nameof(IndustrialTrendView);
    /// <inheritdoc />
    /// <remarks>
    /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
    /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
    /// </remarks>
    protected override AutomationControlType GetAutomationControlTypeCore()=>AutomationControlType.Group;
    /// <inheritdoc />
    /// <remarks>
    /// 提供屏幕阅读器用于区分当前控件的名称。
    /// <para>Supplies the name used by screen readers to distinguish this control.</para>
    /// </remarks>
    protected override string GetNameCore()=>string.IsNullOrEmpty(AutomationProperties.GetName(owner))?ControlsText.Get("TrendName"):base.GetNameCore();}
}
