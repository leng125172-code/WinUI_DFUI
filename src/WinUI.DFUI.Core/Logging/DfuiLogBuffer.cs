using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Logging;

/// <summary>Opt-in, bounded diagnostic memory. File logs and durable audits are independent.</summary>
public sealed class DfuiLogBufferOptions
{
    public int Capacity { get; set; } = 1000;
    public int MaximumTextLength { get; set; } = 4096;
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
}

[Bindable]
public sealed class DfuiLogEntry
{
    internal DfuiLogEntry(long sequence, DateTimeOffset timestamp, LogLevel level, string category, int eventId, string message, string? exception, bool truncated)
    { Sequence = sequence; Timestamp = timestamp; Level = level; Category = category; EventId = eventId; Message = message; Exception = exception; IsTruncated = truncated; }
    public long Sequence { get; }
    public DateTimeOffset Timestamp { get; }
    public LogLevel Level { get; }
    public string Category { get; }
    public int EventId { get; }
    public string Message { get; }
    public string? Exception { get; }
    public bool IsTruncated { get; }
    public override string ToString() => $"[{Level}] {Message}";
    public string Detail => $"{Timestamp:O} [{Level}] {Category} ({EventId})\n{Message}" + (Exception is null ? "" : "\n" + Exception);
}

public sealed class DfuiLogSnapshot
{
    internal DfuiLogSnapshot(long revision, long evicted, long truncated, IReadOnlyList<DfuiLogEntry> entries)
    { Revision = revision; EvictedCount = evicted; TruncatedCount = truncated; Entries = entries; }
    public long Revision { get; }
    public long EvictedCount { get; }
    public long TruncatedCount { get; }
    public IReadOnlyList<DfuiLogEntry> Entries { get; }
}

public interface IDfuiLogBuffer
{
    int Capacity { get; }
    bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0);
    DfuiLogSnapshot Read();
    DfuiLogSnapshot Clear();
}

internal sealed class DfuiLogBuffer : IDfuiLogBuffer
{
    private readonly object _gate = new();
    private readonly Queue<DfuiLogEntry> _entries = new();
    private readonly TimeProvider _clock;
    private readonly int _limit;
    private readonly LogLevel _minimum;
    private long _sequence, _revision, _evicted, _truncated;
    public DfuiLogBuffer(IOptions<DfuiLogBufferOptions> options, TimeProvider clock)
    {
        var value = options.Value;
        if (value.Capacity is < 1 or > 10000 || value.MaximumTextLength is < 64 or > 65536 || value.MinimumLevel is < LogLevel.Trace or > LogLevel.None)
            throw new ArgumentOutOfRangeException(nameof(options), "Capacity: 1..10000; text length: 64..65536; minimum level: Trace..None.");
        Capacity = value.Capacity; _limit = value.MaximumTextLength; _minimum = value.MinimumLevel; _clock = clock;
    }
    public int Capacity { get; }
    public bool Write(LogLevel level, string category, string message, string? exception = null, int eventId = 0)
    {
        ArgumentNullException.ThrowIfNull(category); ArgumentNullException.ThrowIfNull(message);
        if (level is < LogLevel.Trace or > LogLevel.None) throw new ArgumentOutOfRangeException(nameof(level));
        if (level == LogLevel.None || level < _minimum) return false;
        bool truncated = false;
        string Trim(string text, int maximum)
        {
            if (text.Length <= maximum) return text;
            truncated = true; int end = maximum - 1;
            if (char.IsHighSurrogate(text[end - 1])) end--;
            return text[..end] + "…";
        }
        category = Trim(category, Math.Min(512, _limit)); message = Trim(message, _limit); exception = exception is null ? null : Trim(exception, _limit);
        var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (_entries.Count == Capacity) { _entries.Dequeue(); _evicted++; }
            _entries.Enqueue(new(++_sequence, now, level, category, eventId, message, exception, truncated));
            if (truncated) _truncated++;
            _revision++; return true;
        }
    }
    public DfuiLogSnapshot Read() { lock (_gate) return new(_revision, _evicted, _truncated, Array.AsReadOnly(_entries.ToArray())); }
    public DfuiLogSnapshot Clear() { lock (_gate) { _entries.Clear(); _evicted = _truncated = 0; return new(++_revision, 0, 0, Array.Empty<DfuiLogEntry>()); } }
}

public static class DfuiLogRegistration
{
    /// <summary>Add once per host. Configuration delegates compose; duplicate calls share one buffer/provider.</summary>
    public static IServiceCollection AddDfuiLogBuffer(this IServiceCollection services, Action<DfuiLogBufferOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging(); services.AddOptions<DfuiLogBufferOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IDfuiLogBuffer, DfuiLogBuffer>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, DfuiBufferLoggerProvider>());
        return services;
    }
}

[ProviderAlias("DfuiBuffer")]
internal sealed class DfuiBufferLoggerProvider(IDfuiLogBuffer buffer, IOptions<DfuiLogBufferOptions> options) : ILoggerProvider
{
    private readonly LogLevel _minimum = options.Value.MinimumLevel;
    private readonly IDfuiLogBuffer _buffer = buffer;
    private int _disposed;
    public ILogger CreateLogger(string categoryName) => new BufferLogger(this, categoryName);
    public void Dispose() => Interlocked.Exchange(ref _disposed, 1);
    private sealed class BufferLogger(DfuiBufferLoggerProvider owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => Volatile.Read(ref owner._disposed) == 0 && level >= owner._minimum && level < LogLevel.None;
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(level)) owner._buffer.Write(level, category, formatter(state, exception), exception?.ToString(), eventId.Id);
        }
    }
}
