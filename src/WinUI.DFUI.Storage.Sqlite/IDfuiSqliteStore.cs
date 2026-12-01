using Microsoft.Data.Sqlite;

namespace WinUI.DFUI.Storage;

/// <summary>
/// Extensible SQLite schema migration registered via <c>AddDfuiSqliteMigration&lt;T&gt;()</c>.
/// </summary>
public interface IDfuiSqliteMigration
{
    int Version { get; }
    string Name { get; }
    Task ApplyAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken);
}

public sealed record DfuiTelemetryRecord(
    long Id,
    DateTimeOffset TimestampUtc,
    string StationCode,
    string MetricName,
    double MetricValue,
    string Unit,
    string Status);

public sealed record DfuiAuditRecord(
    long Id,
    DateTimeOffset TimestampUtc,
    string Account,
    string Role,
    string Action,
    string Target,
    string Detail);

public sealed record DfuiSqliteStats(
    string DatabasePath,
    long FileSizeBytes,
    string JournalMode,
    long TelemetryRowCount,
    long AuditRowCount,
    long TotalBatchesCommitted,
    long TotalQueuedRowsWritten,
    double LastFlushMilliseconds)
{
    public long DroppedTelemetryCount { get; init; }
}

/// <summary>
/// WAL-tuned SQLite client storage engine with batched background writes,
/// schema migrations, key-value cache, and industrial telemetry/audit queries.
/// </summary>
public interface IDfuiSqliteStore
{
    string DatabasePath { get; }
    bool IsInitialized { get; }

    Task InitializeAsync(CancellationToken cancellationToken = default);
    /// <summary>Opens the connection off the caller thread. Consumers must schedule subsequent SQLite commands themselves.</summary>
    Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>Queues a record for the registered batch writer of its type. The return value confirms admission to memory.</summary>
    ValueTask<bool> EnqueueAsync<T>(T record, CancellationToken cancellationToken = default);

    /// <summary>
    /// Waits for all earlier queued commands. Reports batch delivery errors, including audits saved for replay.
    /// Cache and checkpoint commands report their own errors. Telemetry dropped under backpressure is counted separately.
    /// </summary>
    Task FlushAsync(CancellationToken cancellationToken = default);

    /// <summary>Queues a cache update and completes when it commits. Also available before host startup.</summary>
    Task SetCacheAsync(string key, string valueJson, TimeSpan? timeToLive = null, CancellationToken cancellationToken = default);
    Task<string?> GetCacheAsync(string key, CancellationToken cancellationToken = default);

    Task<DfuiSqliteStats> GetStatsAsync(CancellationToken cancellationToken = default);
    /// <summary>Runs a WAL checkpoint in the writer after earlier queued commands. Also available before host startup.</summary>
    Task CheckpointAsync(CancellationToken cancellationToken = default);
}

/// <summary>Writes a homogeneous batch using the engine's connection and transaction.</summary>
public interface IDfuiBatchWriter<T>
{
    Task WriteAsync(SqliteConnection connection, SqliteTransaction transaction, IReadOnlyList<T> records,
        CancellationToken cancellationToken);
}

public interface IDfuiTelemetryStore
{
    long DroppedTelemetryCount { get; }
    bool EnqueueTelemetry(string stationCode, string metricName, double metricValue, string unit = "", string status = "OK", DateTimeOffset? timestampUtc = null);
    Task<IReadOnlyList<DfuiTelemetryRecord>> QueryRecentTelemetryAsync(string? stationCode = null, int limit = 50, CancellationToken cancellationToken = default);
}

/// <summary>The chain check result and a tail digest that consumers may checkpoint externally.</summary>
public sealed record DfuiAuditIntegrityReport(
    bool Enabled, bool? IsValid, long VerifiedRows, long? FirstInvalidRowId, string? TailHash, bool GuardsPresent);

public interface IDfuiAuditStore
{
    /// <summary>Admits a record to the non-dropping in-memory audit queue. Flush confirms SQLite commit or reports a delivery failure.</summary>
    bool EnqueueAudit(string account, string role, string action, string target, string detail = "", DateTimeOffset? timestampUtc = null);
    Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditAsync(int limit = 50, CancellationToken cancellationToken = default);
    Task<DfuiAuditIntegrityReport> VerifyIntegrityAsync(CancellationToken cancellationToken = default);
}
