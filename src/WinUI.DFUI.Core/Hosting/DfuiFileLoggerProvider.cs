// ============================================================================
// 文件名称 / File Name   : DfuiFileLoggerProvider.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiFileLogging.cs 拆分 / Extracted from DfuiFileLogging.cs
// 功能说明 / Description : 为 DfuiFileLogging 提供 CreateLogger, IsEnabled, PrepareForShutdown 操作，调用范围由 DfuiFileLoggerProvider 限定。
//                          Provides CreateLogger, IsEnabled, PrepareForShutdown operations for DfuiFileLogging through DfuiFileLoggerProvider.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 FileLogging 的数据边界。
//                          Coordinates data exchanged with FileLogging in Hosting.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Hosting;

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

    /// <summary>
    /// DfuiFileLoggerProvider 处理 Create Logger 时使用 FileLogger，结果受本次调用上下文约束。
    /// <para>Uses FileLogger in the DfuiFileLoggerProvider path for create logger.</para>
    /// </summary>
    /// <param name="categoryName">传给 FileLogger 的 string 输入。 / string input to FileLogger.</param>
    /// <returns>供调用方继续处理的 ILogger 结果。 / ILogger result for the caller of create logger.</returns>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        lock (_gate)
            _disposed = true;
    }

    private sealed class FileLogger(DfuiFileLoggerProvider provider, string category) : ILogger
    {
        /// <summary>
        /// 为 FileLogger 约定 Is Enabled 的调用边界，依据日志记录与显示的当前状态处理。
        /// <para>Defines the is enabled operation for log capture and display within FileLogger.</para>
        /// </summary>
        /// <param name="logLevel">传给 IsEnabled 的 LogLevel 输入。 / LogLevel input to IsEnabled.</param>
        /// <returns>满足 IsEnabled 判定条件时为真。 / True when the is enabled condition holds.</returns>
        public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(logLevel);
        /// <summary>
        /// 为 FileLogger 约定 Begin Scope 的调用边界，依据日志记录与显示的当前状态处理。
        /// <para>Defines the begin scope operation for log capture and display within FileLogger.</para>
        /// </summary>
        /// <typeparam name="TState">约束 BeginScope 所用的 TState 类型。 / Type used for the TState contract in BeginScope.</typeparam>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <returns>可用时返回 IDisposable，否则为空。 / A IDisposable when available, otherwise null.</returns>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <summary>
        /// FileLogger 处理 Log 时使用 IsEnabled，结果受本次调用上下文约束。
        /// <para>Uses IsEnabled in the FileLogger path for log.</para>
        /// </summary>
        /// <typeparam name="TState">约束 Log 所用的 TState 类型。 / Type used for the TState contract in Log.</typeparam>
        /// <param name="logLevel">传给 Append 的 LogLevel 输入。 / LogLevel input to Append.</param>
        /// <param name="eventId">传给 Append 的 EventId 输入。 / EventId input to Append.</param>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <param name="exception">保留原始故障原因，向用户展示或记录前需去除敏感内容。 / Original cause for diagnostics. Redact sensitive data before display or logging.</param>
        /// <param name="formatter">本次调用使用的 formatter 委托，由调用方提供。 / Caller-provided delegate for formatter.</param>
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
