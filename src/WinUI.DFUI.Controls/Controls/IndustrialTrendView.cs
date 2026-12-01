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

/// <summary>Bounded native vector trend geometry with a native virtualizing sample list. Applications own capture, queries and pause.</summary>
public class IndustrialTrendView : Control
{
    public static readonly DependencyProperty SnapshotProperty=DependencyProperty.Register(nameof(Snapshot),typeof(DfuiTrendSnapshot),typeof(IndustrialTrendView),new PropertyMetadata(null,OnSnapshotChanged));
    public static readonly DependencyProperty SelectedPointProperty=DependencyProperty.Register(nameof(SelectedPoint),typeof(DfuiTrendPoint),typeof(IndustrialTrendView),new PropertyMetadata(null,OnSelectedChanged));
    public static readonly DependencyProperty MaximumPlotPointsProperty=DependencyProperty.Register(nameof(MaximumPlotPoints),typeof(int),typeof(IndustrialTrendView),new PropertyMetadata(1024,OnSnapshotChanged));
    public static readonly DependencyProperty PlotBrushProperty=DependencyProperty.Register(nameof(PlotBrush),typeof(Brush),typeof(IndustrialTrendView),new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderProperty=DependencyProperty.Register(nameof(Header),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    public static readonly DependencyProperty FooterProperty=DependencyProperty.Register(nameof(Footer),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    public static readonly DependencyProperty StateProperty=DependencyProperty.Register(nameof(State),typeof(IndustrialViewState),typeof(IndustrialTrendView),new PropertyMetadata(IndustrialViewState.Empty));
    public static readonly DependencyProperty DescriptionProperty=DependencyProperty.Register(nameof(Description),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    public static readonly DependencyProperty RetryCommandProperty=DependencyProperty.Register(nameof(RetryCommand),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    public static readonly DependencyProperty DataPointsProperty=DependencyProperty.Register(nameof(DataPoints),typeof(object),typeof(IndustrialTrendView),new PropertyMetadata(null));
    public static readonly DependencyProperty SummaryTextProperty=DependencyProperty.Register(nameof(SummaryText),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    public static readonly DependencyProperty SelectionTextProperty=DependencyProperty.Register(nameof(SelectionText),typeof(string),typeof(IndustrialTrendView),new PropertyMetadata(""));
    private readonly List<Shape> _shapes=[];private Canvas? _plot;private ListView? _samples;private IndustrialStateView? _state;private DfuiTrendPlot? _geometry;private bool _attached;
    public IndustrialTrendView(){DefaultStyleKey=typeof(IndustrialTrendView);Loaded+=(_,_)=>{_attached=true;Attach();Refresh();};Unloaded+=(_,_)=>{_attached=false;Detach();ClearShapes();};ActualThemeChanged+=(_,_)=>Render();}
    public DfuiTrendSnapshot? Snapshot {get=>(DfuiTrendSnapshot?)GetValue(SnapshotProperty);set=>SetValue(SnapshotProperty,value);}
    public DfuiTrendPoint? SelectedPoint {get=>(DfuiTrendPoint?)GetValue(SelectedPointProperty);set=>SetValue(SelectedPointProperty,value);}
    public int MaximumPlotPoints {get=>(int)GetValue(MaximumPlotPointsProperty);set{if(value is <4 or >10000)throw new ArgumentOutOfRangeException(nameof(value));SetValue(MaximumPlotPointsProperty,value);}}
    public Brush? PlotBrush {get=>(Brush?)GetValue(PlotBrushProperty);set=>SetValue(PlotBrushProperty,value);}
    public object? Header {get=>GetValue(HeaderProperty);set=>SetValue(HeaderProperty,value);}
    public object? Footer {get=>GetValue(FooterProperty);set=>SetValue(FooterProperty,value);}
    public IndustrialViewState State {get=>(IndustrialViewState)GetValue(StateProperty);set=>SetValue(StateProperty,value);}
    public string Description {get=>(string)GetValue(DescriptionProperty);set=>SetValue(DescriptionProperty,value);}
    public System.Windows.Input.ICommand? RetryCommand {get=>(System.Windows.Input.ICommand?)GetValue(RetryCommandProperty);set=>SetValue(RetryCommandProperty,value);}
    public IReadOnlyList<DfuiTrendPoint> DataPoints=>(IReadOnlyList<DfuiTrendPoint>?)GetValue(DataPointsProperty)??Array.Empty<DfuiTrendPoint>();
    public string SummaryText=>(string)GetValue(SummaryTextProperty);
    public string SelectionText=>(string)GetValue(SelectionTextProperty);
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
        SetValue(SummaryTextProperty,_geometry is {} plot?$"{Snapshot!.Definition.Title} [{Snapshot.Definition.Unit}] · {DataPoints.Count} samples · {plot.GapCount} gaps · min {Number(plot.Minimum)} / max {Number(plot.Maximum)} · plotted {plot.Vertices.Count} / {plot.ValidPointCount}":ControlsText.Get("TrendEmpty"));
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
            if(line is null||vertex.BreakBefore){line=new Polyline{Points=new PointCollection(),StrokeThickness=2,IsHitTestVisible=false};Brush(line,Shape.StrokeProperty);_shapes.Add(line);_plot.Children.Add(line);}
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
    protected override AutomationPeer OnCreateAutomationPeer()=>new TrendPeer(this);
    private sealed class TrendPeer(IndustrialTrendView owner):FrameworkElementAutomationPeer(owner)
    {protected override string GetClassNameCore()=>nameof(IndustrialTrendView);protected override AutomationControlType GetAutomationControlTypeCore()=>AutomationControlType.Group;protected override string GetNameCore()=>string.IsNullOrEmpty(AutomationProperties.GetName(owner))?ControlsText.Get("TrendName"):base.GetNameCore();}
}
