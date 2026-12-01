namespace WinUI.DFUI.Storage;

/// <summary>Options for the optional SQLite engine and built-in telemetry module.</summary>
public sealed class DfuiSqliteOptions
{
    public string DatabaseFileName { get; set; } = "dfui-local.db";

    /// <summary>Enables and backfills the versioned audit hash chain. An enabled database remains protected across restarts.</summary>
    public bool EnableAuditHashChain { get; set; }

    /// <summary>
    /// SQLite <c>PRAGMA busy_timeout</c> in milliseconds.
    /// </summary>
    public int SqliteBusyTimeoutMs { get; set; } = 5_000;

    /// <summary>
    /// SQLite <c>PRAGMA cache_size</c> in KiB (applied as negative value so SQLite treats it as KiB).
    /// </summary>
    public int SqliteCacheSizeKiB { get; set; } = 32_768;

    /// <summary>
    /// SQLite <c>PRAGMA mmap_size</c> in bytes (128 MiB default for zero-copy read throughput).
    /// </summary>
    public long SqliteMmapSizeBytes { get; set; } = 134_217_728;

    /// <summary>
    /// Maximum number of queued telemetry/audit items committed inside one batched transaction.
    /// </summary>
    public int WriteBatchMaxSize { get; set; } = 256;

    /// <summary>
    /// Maximum wait before flushing buffered write queue items to SQLite.
    /// </summary>
    public TimeSpan WriteBatchFlushInterval { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// Capacity of the telemetry buffer. Audit records and flush barriers have a separate queue.
    /// </summary>
    public int WriteQueueCapacity { get; set; } = 16_384;

    /// <summary>Age limit for telemetry rows. Set to null to retain all telemetry. Does not affect audit rows.</summary>
    public TimeSpan? TelemetryRetention { get; set; } = TimeSpan.FromDays(30);

    /// <summary>Time between background telemetry retention runs.</summary>
    public TimeSpan TelemetryMaintenanceInterval { get; set; } = TimeSpan.FromHours(1);
}
