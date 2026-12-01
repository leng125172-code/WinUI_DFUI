namespace WinUI.DFUI.Trends;
public sealed class DfuiTrendVertex
{
    internal DfuiTrendVertex(DfuiTrendPoint point,double x,double y,bool breakBefore){Point=point;X=x;Y=y;BreakBefore=breakBefore;}
    public DfuiTrendPoint Point {get;}
    public double X {get;}
    public double Y {get;}
    public bool BreakBefore {get;}
}
/// <summary>Normalized geometry. Buckets retain first/min/max/last samples; omitted gaps always break connections.</summary>
public sealed class DfuiTrendPlot
{
    private DfuiTrendPlot(IReadOnlyList<DfuiTrendVertex> vertices,double? minimum,double? maximum,int gaps,int valid)
    {Vertices=vertices;Minimum=minimum;Maximum=maximum;GapCount=gaps;ValidPointCount=valid;}
    public IReadOnlyList<DfuiTrendVertex> Vertices {get;}
    public double? Minimum {get;}
    public double? Maximum {get;}
    public int GapCount {get;}
    public int ValidPointCount {get;}
    public int OmittedValueCount=>ValidPointCount-Vertices.Count;
    public static DfuiTrendPlot Build(DfuiTrendSnapshot snapshot,int maximumPoints=1024)
    {
        ArgumentNullException.ThrowIfNull(snapshot);if(maximumPoints is <4 or >10000)throw new ArgumentOutOfRangeException(nameof(maximumPoints));
        var points=snapshot.Points;var valid=Enumerable.Range(0,points.Count).Where(i=>points[i].Value.HasValue).ToArray();
        int gaps=points.Count-valid.Length;if(valid.Length==0)return new(Array.Empty<DfuiTrendVertex>(),null,null,gaps,0);
        double minimum=valid.Min(i=>points[i].Value!.Value),maximum=valid.Max(i=>points[i].Value!.Value);
        var chosen=new SortedSet<int>();
        if(valid.Length<=maximumPoints){foreach(var index in valid)chosen.Add(index);}
        else
        {
            int buckets=maximumPoints/4;int size=(int)Math.Ceiling((double)points.Count/buckets);
            for(int start=0;start<points.Count;start+=size)
            {
                int first=-1,last=-1,low=-1,high=-1;
                for(int i=start;i<Math.Min(start+size,points.Count);i++)if(points[i].Value is {} value){if(first<0){first=low=high=i;}last=i;if(value<points[low].Value)low=i;if(value>points[high].Value)high=i;}
                if(first>=0){chosen.Add(first);chosen.Add(low);chosen.Add(high);chosen.Add(last);}
            }
        }
        var vertices=new List<DfuiTrendVertex>();int previous=-1;double scale=Math.Max(Math.Abs(minimum),Math.Abs(maximum));double lowScaled=scale==0?0:minimum/scale,span=scale==0?0:maximum/scale-lowScaled;
        foreach(int index in chosen)
        {
            bool broken=previous<0;for(int i=previous+1;i<index;i++)if(!points[i].Value.HasValue){broken=true;break;}
            double x=(double)(points[index].Timestamp-snapshot.From).Ticks/(snapshot.To-snapshot.From).Ticks;
            double y=span==0?.5:(points[index].Value!.Value/scale-lowScaled)/span;
            vertices.Add(new(points[index],Math.Clamp(x,0,1),Math.Clamp(y,0,1),broken));previous=index;
        }
        return new(Array.AsReadOnly(vertices.ToArray()),minimum,maximum,gaps,valid.Length);
    }
}
