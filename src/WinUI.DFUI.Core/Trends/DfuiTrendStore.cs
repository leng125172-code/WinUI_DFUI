using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Trends;

public enum DfuiTrendWriteStatus { Accepted, Stale, UnknownSeries }
[Bindable]
public sealed class DfuiTrendDefinition
{
    public DfuiTrendDefinition(string key, string title, string unit)
    { Validate(key,128,nameof(key)); Validate(title,256,nameof(title)); ArgumentNullException.ThrowIfNull(unit); if(unit.Length>32)throw new ArgumentOutOfRangeException(nameof(unit)); Key=key;Title=title;Unit=unit; }
    private static void Validate(string value,int limit,string name){ArgumentException.ThrowIfNullOrWhiteSpace(value,name);if(value.Length>limit)throw new ArgumentOutOfRangeException(name);}
    public string Key { get; }
    public string Title { get; }
    public string Unit { get; }
}
[Bindable]
public sealed class DfuiTrendPoint
{
    internal DfuiTrendPoint(long sequence,DateTimeOffset timestamp,double? value){Sequence=sequence;Timestamp=timestamp;Value=value;}
    public long Sequence { get; }
    public DateTimeOffset Timestamp { get; }
    public double? Value { get; }
    public override string ToString()=>$"#{Sequence} {Timestamp:O} · {(Value is { } value ? value.ToString("G",CultureInfo.InvariantCulture) : "Gap")}";
}
[Bindable]
public sealed class DfuiTrendSnapshot
{
    internal DfuiTrendSnapshot(DfuiTrendDefinition definition,long revision,long evicted,int retained,DateTimeOffset from,DateTimeOffset to,IReadOnlyList<DfuiTrendPoint> points)
    {Definition=definition;Revision=revision;EvictedCount=evicted;RetainedCount=retained;From=from;To=to;Points=points;}
    public DfuiTrendDefinition Definition { get; }
    public long Revision { get; }
    public long EvictedCount { get; }
    public int RetainedCount { get; }
    public DateTimeOffset From { get; }
    public DateTimeOffset To { get; }
    public IReadOnlyList<DfuiTrendPoint> Points { get; }
}
public sealed class DfuiTrendOptions
{
    public int CapacityPerSeries { get; set; }=10000;
    public TimeSpan Retention { get; set; }=TimeSpan.FromHours(1);
    public IList<DfuiTrendDefinition> Definitions { get; }=new List<DfuiTrendDefinition>();
}
public interface IDfuiTrendStore
{
    DfuiTrendWriteStatus Write(string key,DateTimeOffset timestamp,double? value);
    DfuiTrendSnapshot Read(string key,DateTimeOffset from,DateTimeOffset to);
    DfuiTrendSnapshot ReadRecent(string key,TimeSpan window);
}
internal sealed class DfuiTrendStore : IDfuiTrendStore
{
    private sealed class Series(DfuiTrendDefinition definition)
    {public DfuiTrendDefinition Definition {get;}=definition;public Queue<DfuiTrendPoint> Points {get;}=new();public DateTimeOffset? Latest;public long Revision,Sequence,Evicted;}
    private readonly object _gate=new();private readonly Dictionary<string,Series> _series=new(StringComparer.Ordinal);private readonly int _capacity;private readonly TimeSpan _retention;private readonly TimeProvider _clock;
    public DfuiTrendStore(IOptions<DfuiTrendOptions> options,TimeProvider clock)
    {
        var value=options.Value;if(value.CapacityPerSeries is <1 or >10000||value.Retention<=TimeSpan.Zero||value.Retention>TimeSpan.FromDays(7)||value.Definitions.Count>32)throw new ArgumentOutOfRangeException(nameof(options));
        _capacity=value.CapacityPerSeries;_retention=value.Retention;_clock=clock;
        foreach(var definition in value.Definitions){ArgumentNullException.ThrowIfNull(definition);if(_series.TryGetValue(definition.Key,out var old)){if(old.Definition.Title!=definition.Title||old.Definition.Unit!=definition.Unit)throw new InvalidOperationException("Conflicting trend definition: "+definition.Key);}else _series.Add(definition.Key,new(definition));}
    }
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
    public DfuiTrendSnapshot Read(string key,DateTimeOffset from,DateTimeOffset to)
    {ArgumentException.ThrowIfNullOrWhiteSpace(key);if(to<=from)throw new ArgumentOutOfRangeException(nameof(to));lock(_gate)return Snapshot(Find(key),from.ToUniversalTime(),to.ToUniversalTime());}
    public DfuiTrendSnapshot ReadRecent(string key,TimeSpan window)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);if(window<=TimeSpan.Zero||window>TimeSpan.FromDays(7))throw new ArgumentOutOfRangeException(nameof(window));
        var now=_clock.GetUtcNow();lock(_gate){var series=Find(key);var to=series.Latest??now;var from=Subtract(to,window);if(from==to){to=to.AddTicks(1);}return Snapshot(series,from,to);}
    }
    private Series Find(string key)=>_series.TryGetValue(key,out var value)?value:throw new KeyNotFoundException("Unknown trend series: "+key);
    private static DateTimeOffset Subtract(DateTimeOffset value,TimeSpan duration)=>value.UtcTicks<duration.Ticks?DateTimeOffset.MinValue:value.Subtract(duration);
    private static DfuiTrendSnapshot Snapshot(Series series,DateTimeOffset from,DateTimeOffset to)=>new(series.Definition,series.Revision,series.Evicted,series.Points.Count,from,to,Array.AsReadOnly(series.Points.Where(point=>point.Timestamp>=from&&point.Timestamp<=to).ToArray()));
}
public static class DfuiTrendRegistration
{
    public static IServiceCollection AddDfuiTrends(this IServiceCollection services,Action<DfuiTrendOptions>? configure=null)
    {ArgumentNullException.ThrowIfNull(services);services.AddOptions<DfuiTrendOptions>();if(configure is not null)services.Configure(configure);services.TryAddSingleton(TimeProvider.System);services.TryAddSingleton<IDfuiTrendStore,DfuiTrendStore>();return services;}
}
