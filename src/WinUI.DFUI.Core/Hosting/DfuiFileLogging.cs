using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Hosting;

/// <summary>Settings for the built-in rolling logs in the application data directory.</summary>
public sealed class DfuiFileLoggingOptions
{
    public bool Enabled { get; set; } = true;
    public LogLevel MinimumLevel { get; set; } = LogLevel.Information;
    public long MaximumFileBytes { get; set; } = 5 * 1024 * 1024;
    public int RetainedFiles { get; set; } = 7;
}

[ProviderAlias("DfuiFile")]
internal sealed class DfuiFileLoggerProvider(
    IOptions<DfuiFileLoggingOptions> options,
    IOptions<DfuiHostOptions> host,
    IOptions<DfuiStorageOptions> storage,
    TimeProvider clock) : ILoggerProvider
{
    private readonly object _gate = new();
    private readonly DfuiFileLoggingOptions _options = options.Value;
    private DateOnly _date;
    private int _segment;
    private long _length;
    private string? _file;
    private (string Directory, string AppId)? _destination;
    private bool _disposed;

    public ILogger CreateLogger(string categoryName) => new FileLogger(this, categoryName);

    private bool IsEnabled(LogLevel level) => _options.Enabled && level >= _options.MinimumLevel && level < LogLevel.None;

    internal void PrepareForShutdown()
    {
        if (!IsEnabled(LogLevel.Critical))
            return;
        lock (_gate)
            GetDestination();
    }

    internal bool TryWriteShutdownException(LogLevel level, Exception? error, string origin) =>
        IsEnabled(level) && Append(level, typeof(DfuiHostLifecycle).FullName!, default,
            $"DFUI exception boundary {origin}", error, finalShutdown: true);

    private bool Append(LogLevel level, string category, EventId eventId, string message, Exception? exception, bool finalShutdown = false)
    {
        var now = clock.GetUtcNow();
        var date = DateOnly.FromDateTime(now.UtcDateTime);
        var record = JsonSerializer.SerializeToUtf8Bytes(new
        {
            utc = now,
            level = level.ToString(),
            category,
            eventId = eventId.Id,
            message,
            exception = exception?.ToString()
        });

        lock (_gate)
        {
            if (finalShutdown ? _destination is null : _disposed)
                return false;
            var rotate = _file is null || _date != date;
            if (rotate)
            {
                _date = date;
                _segment = 0;
            }
            else if (_length > 0 && _length + record.Length + 1 > Math.Max(1024, _options.MaximumFileBytes))
            {
                _segment++;
                rotate = true;
            }

            if (rotate)
                OpenSegment(date);

            using var stream = new FileStream(_file!, FileMode.Append, FileAccess.Write, FileShare.Read);
            stream.Write(record);
            stream.WriteByte((byte)'\n');
            stream.Flush(flushToDisk: finalShutdown || level == LogLevel.Critical);
            _length = stream.Length;
            if (rotate)
                RemoveExpiredSegments();
            return true;
        }
    }

    private (string Directory, string AppId) GetDestination()
    {
        if (_destination is { } destination)
            return destination;
        var hostOptions = host.Value;
        var resolved = (Path.Combine(storage.Value.ResolveApplicationDataDirectory(hostOptions), "logs"), hostOptions.AppId);
        _destination = resolved;
        return resolved;
    }

    private void OpenSegment(DateOnly date)
    {
        var (directory, appId) = GetDestination();
        Directory.CreateDirectory(directory);
        string stem = $"{appId}-{date:yyyyMMdd}-{Environment.ProcessId}";
        // A process ID can be reused on the same day. Avoid appending to a former process's segment.
        string candidate;
        do { candidate = Path.Combine(directory, $"{stem}-{_segment++:D4}.jsonl"); }
        while (File.Exists(candidate));
        _segment--;
        _file = candidate;
        _length = 0;
    }

    private void RemoveExpiredSegments()
    {
        try
        {
            var (directory, appId) = GetDestination();
            var older = new DirectoryInfo(directory).EnumerateFiles($"{appId}-*.jsonl")
                .Where(file => !string.Equals(file.FullName, _file, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .ThenByDescending(file => file.Name, StringComparer.OrdinalIgnoreCase)
                .Skip(Math.Max(1, _options.RetainedFiles) - 1);
            foreach (var file in older)
                file.Delete();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("DFUI file log retention failed: {0}", error);
        }
    }

    public void Dispose()
    {
        lock (_gate)
            _disposed = true;
    }

    private sealed class FileLogger(DfuiFileLoggerProvider provider, string category) : ILogger
    {
        public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(logLevel);
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;
            try { provider.Append(logLevel, category, eventId, formatter(state, exception), exception); }
            catch (Exception error) { Trace.TraceError("DFUI file logging failed: {0}", error); }
        }
    }
}
