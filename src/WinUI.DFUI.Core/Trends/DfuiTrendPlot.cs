// ============================================================================
// 文件名称 / File Name   : DfuiTrendPlot.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 TrendPlot 中的时间序列与趋势曲线。
//                          Handles time series and trend plots in TrendPlot.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Trends 内协调调用方和 TrendPlot 的数据边界。
//                          Coordinates data exchanged with TrendPlot in Trends.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Trends;

/// <summary>
/// 处理 TrendPlot 中的时间序列与趋势曲线。
/// <para>Normalized geometry. Buckets retain first/min/max/last samples; omitted gaps always break connections.</para>
/// </summary>
public sealed class DfuiTrendPlot
{
    private DfuiTrendPlot(IReadOnlyList<DfuiTrendVertex> vertices,double? minimum,double? maximum,int gaps,int valid)
    {Vertices=vertices;Minimum=minimum;Maximum=maximum;GapCount=gaps;ValidPointCount=valid;}
    /// <summary>
    /// 供 DfuiTrendPlot 处理时间序列与趋势曲线时使用的 Vertices，按 IReadOnlyList&lt;DfuiTrendVertex&gt; 契约传递。
    /// <para>Carries vertices as IReadOnlyList&lt;DfuiTrendVertex&gt; for time series and trend plots in DfuiTrendPlot.</para>
    /// </summary>
    public IReadOnlyList<DfuiTrendVertex> Vertices {get;}
    /// <summary>
    /// 允许区间的下界，需与上界一起核对。
    /// <para>Lower limit to evaluate alongside the maximum.</para>
    /// </summary>
    public double? Minimum {get;}
    /// <summary>
    /// 允许区间的上界，需与下界一起核对。
    /// <para>Upper limit to evaluate alongside the minimum.</para>
    /// </summary>
    public double? Maximum {get;}
    /// <summary>
    /// 供 DfuiTrendPlot 核对 Gap Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed gap count in DfuiTrendPlot. Read again after concurrent updates.</para>
    /// </summary>
    public int GapCount {get;}
    /// <summary>
    /// 供 DfuiTrendPlot 核对 Valid Point Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed valid point count in DfuiTrendPlot. Read again after concurrent updates.</para>
    /// </summary>
    public int ValidPointCount {get;}
    /// <summary>
    /// 供 DfuiTrendPlot 核对 Omitted Value Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed omitted value count in DfuiTrendPlot. Read again after concurrent updates.</para>
    /// </summary>
    public int OmittedValueCount=>ValidPointCount-Vertices.Count;
    /// <summary>
    /// DfuiTrendPlot 处理 Build 时使用 Range，结果受本次调用上下文约束。
    /// <para>Uses Range in the DfuiTrendPlot path for build.</para>
    /// </summary>
    /// <param name="snapshot">本次调用的 snapshot 输入，按 DfuiTrendSnapshot 约定处理。不可为空。 / DfuiTrendSnapshot input for snapshot in this operation. Required.</param>
    /// <param name="maximumPoints">传给 Build 的 int 输入。省略时为 <c>1024</c>。 / int input to Build. Defaults to <c>1024</c>.</param>
    /// <returns>供调用方继续处理的 DfuiTrendPlot 结果。 / DfuiTrendPlot result for the caller of build.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumPoints is &lt;4 or &gt;10000</c>。 / Rejected when a guard holds, including <c>maximumPoints is &lt;4 or &gt;10000</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
