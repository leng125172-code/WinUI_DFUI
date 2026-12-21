// ============================================================================
// 文件名称 / File Name   : DfuiTrendStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Trends
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 TrendStore 中的时间序列与趋势曲线。
//                          Handles time series and trend plots in TrendStore.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Trends 内协调调用方和 TrendStore 的数据边界。
//                          Coordinates data exchanged with TrendStore in Trends.
// 关键约束 / Constraints : 区分缺失样本和零值，保留采样顺序。
//                          Preserve sample order and distinguish missing readings from zero.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Trends;

internal sealed class DfuiTrendStore : IDfuiTrendStore
{
    private sealed class Series(DfuiTrendDefinition definition)
    {
    /// <summary>
    /// 供 Series 处理时间序列与趋势曲线时使用的 Definition，按 DfuiTrendDefinition 契约传递。
    /// <para>Carries definition as DfuiTrendDefinition for time series and trend plots in Series.</para>
    /// </summary>
    public DfuiTrendDefinition Definition {get;}=definition;
    /// <summary>
    /// 按点位标识匹配读写请求的配置集合。
    /// <para>Configured points used to match read and write requests.</para>
    /// </summary>
    public Queue<DfuiTrendPoint> Points {get;}=new();
    /// <summary>
    /// 供 Series 处理时间序列与趋势曲线时使用的 Latest，按 DateTimeOffset? 契约传递。
    /// <para>Carries latest as DateTimeOffset? for time series and trend plots in Series.</para>
    /// </summary>
    public DateTimeOffset? Latest;
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision,Sequence,Evicted;}
    private readonly object _gate=new();private readonly Dictionary<string,Series> _series=new(StringComparer.Ordinal);private readonly int _capacity;private readonly TimeSpan _retention;private readonly TimeProvider _clock;
    /// <summary>
    /// 为 DfuiTrendStore 绑定本次使用的依赖与初始条件（options, clock）。
    /// <para>Initializes DfuiTrendStore with the supplied options, clock context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="clock">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <exception cref="ArgumentOutOfRangeException">DfuiTrendStore 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiTrendStore.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>old.Definition.Title!=definition.Title||old.Definition.Unit!=definition.Unit</c>。 / Rejected when a guard holds, including <c>old.Definition.Title!=definition.Title||old.Definition.Unit!=definition.Unit</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiTrendStore(IOptions<DfuiTrendOptions> options,TimeProvider clock)
    {
        var value=options.Value;if(value.CapacityPerSeries is <1 or >10000||value.Retention<=TimeSpan.Zero||value.Retention>TimeSpan.FromDays(7)||value.Definitions.Count>32)throw new ArgumentOutOfRangeException(nameof(options));
        _capacity=value.CapacityPerSeries;_retention=value.Retention;_clock=clock;
        foreach(var definition in value.Definitions){ArgumentNullException.ThrowIfNull(definition);if(_series.TryGetValue(definition.Key,out var old)){if(old.Definition.Title!=definition.Title||old.Definition.Unit!=definition.Unit)throw new InvalidOperationException("Conflicting trend definition: "+definition.Key);}else _series.Add(definition.Key,new(definition));}
    }
    /// <summary>
    /// DfuiTrendStore 处理 Write 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiTrendStore path for write.</para>
    /// </summary>
    /// <param name="key">传给 TryGetValue 的 string 输入。不可为空。 / string input to TryGetValue. Required.</param>
    /// <param name="timestamp">用于初始化 Latest 的 DateTimeOffset 值。 / DateTimeOffset value used to initialize Latest.</param>
    /// <param name="value">传给 Write 的 double? 输入。 / double? input to Write.</param>
    /// <returns>供调用方继续处理的 DfuiTrendWriteStatus 结果。 / DfuiTrendWriteStatus result for the caller of write.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value is {} number&amp;&amp;!double.IsFinite(number)</c>。 / Rejected when a guard holds, including <c>value is {} number&amp;&amp;!double.IsFinite(number)</c>.</exception>
    public DfuiTrendWriteStatus Write(string key,DateTimeOffset timestamp,double? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);if(value is {} number&&!double.IsFinite(number))throw new ArgumentOutOfRangeException(nameof(value));timestamp=timestamp.ToUniversalTime();
        lock(_gate)
        {
            if(!_series.TryGetValue(key,out var series))return DfuiTrendWriteStatus.UnknownSeries;
            if(series.Latest is {} latest&&timestamp<=latest)return DfuiTrendWriteStatus.Stale;
            var from=Subtract(timestamp,_retention);
            while(series.Points.TryPeek(out var first)&&(first.Timestamp<from||series.Points.Count>=_capacity)){series.Points.Dequeue();series.Evicted++;}
            series.Points.Enqueue(new(++series.Sequence,timestamp,value));series.Latest=timestamp;series.Revision++;return DfuiTrendWriteStatus.Accepted;
        }
    }
    /// <summary>
    /// DfuiTrendStore 处理 Read 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiTrendStore path for read.</para>
    /// </summary>
    /// <param name="key">传给 Find 的 string 输入。不可为空。 / string input to Find. Required.</param>
    /// <param name="from">传给 Read 的 DateTimeOffset 输入。 / DateTimeOffset input to Read.</param>
    /// <param name="to">传给 Read 的 DateTimeOffset 输入。 / DateTimeOffset input to Read.</param>
    /// <returns>供调用方继续处理的 DfuiTrendSnapshot 结果。 / DfuiTrendSnapshot result for the caller of read.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>to&lt;=from</c>。 / Rejected when a guard holds, including <c>to&lt;=from</c>.</exception>
    public DfuiTrendSnapshot Read(string key,DateTimeOffset from,DateTimeOffset to)
    {ArgumentException.ThrowIfNullOrWhiteSpace(key);if(to<=from)throw new ArgumentOutOfRangeException(nameof(to));lock(_gate)return Snapshot(Find(key),from.ToUniversalTime(),to.ToUniversalTime());}
    /// <summary>
    /// DfuiTrendStore 处理 Read Recent 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiTrendStore path for read recent.</para>
    /// </summary>
    /// <param name="key">传给 Find 的 string 输入。不可为空。 / string input to Find. Required.</param>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <returns>供调用方继续处理的 DfuiTrendSnapshot 结果。 / DfuiTrendSnapshot result for the caller of read recent.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>window&lt;=TimeSpan.Zero||window&gt;TimeSpan.FromDays(7)</c>。 / Rejected when a guard holds, including <c>window&lt;=TimeSpan.Zero||window&gt;TimeSpan.FromDays(7)</c>.</exception>
    public DfuiTrendSnapshot ReadRecent(string key,TimeSpan window)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);if(window<=TimeSpan.Zero||window>TimeSpan.FromDays(7))throw new ArgumentOutOfRangeException(nameof(window));
        var now=_clock.GetUtcNow();lock(_gate){var series=Find(key);var to=series.Latest??now;var from=Subtract(to,window);if(from==to){to=to.AddTicks(1);}return Snapshot(series,from,to);}
    }
    private Series Find(string key)=>_series.TryGetValue(key,out var value)?value:throw new KeyNotFoundException("Unknown trend series: "+key);
    private static DateTimeOffset Subtract(DateTimeOffset value,TimeSpan duration)=>value.UtcTicks<duration.Ticks?DateTimeOffset.MinValue:value.Subtract(duration);
    private static DfuiTrendSnapshot Snapshot(Series series,DateTimeOffset from,DateTimeOffset to)=>new(series.Definition,series.Revision,series.Evicted,series.Points.Count,from,to,Array.AsReadOnly(series.Points.Where(point=>point.Timestamp>=from&&point.Timestamp<=to).ToArray()));
}
