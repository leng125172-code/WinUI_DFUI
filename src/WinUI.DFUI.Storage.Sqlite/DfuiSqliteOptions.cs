// ============================================================================
// 文件名称 / File Name   : DfuiSqliteOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteOptions 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteOptions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteOptions 的数据边界。
//                          Coordinates data exchanged with SqliteOptions in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 SqliteOptions 中的SQLite 读写与事务。
/// <para>Options for the optional SQLite engine and built-in telemetry module.</para>
/// </summary>
public sealed class DfuiSqliteOptions
{
    /// <summary>
    /// 供 DfuiSqliteOptions 处理SQLite 读写与事务时使用的 DatabaseFileName，按 string 契约传递。
    /// <para>Carries database file name as string for SQLite access and transactions in DfuiSqliteOptions.</para>
    /// </summary>
    public string DatabaseFileName { get; set; } = "dfui-local.db";

    /// <summary>
    /// 供 DfuiSqliteOptions 在处理 Enable Audit Hash Chain 条件时选择分支，状态变化后需重新判断。
    /// <para>Enables and backfills the versioned audit hash chain. An enabled database remains protected across restarts.</para>
    /// </summary>
    public bool EnableAuditHashChain { get; set; }

    /// <summary>
    /// 数据库繁忙时等待锁释放的时限，单位为毫秒。
    /// <para>Time in milliseconds to wait for a busy database lock.</para>
    /// </summary>
    public int SqliteBusyTimeoutMs { get; set; } = 5_000;

    /// <summary>
    /// 按 KiB 指定的 SQLite 页缓存预算。
    /// <para>SQLite page cache budget in KiB.</para>
    /// </summary>
    public int SqliteCacheSizeKiB { get; set; } = 32_768;

    /// <summary>
    /// 允许 SQLite 用于内存映射的字节上限。
    /// <para>Upper bound in bytes for SQLite memory mapping.</para>
    /// </summary>
    public long SqliteMmapSizeBytes { get; set; } = 134_217_728;

    /// <summary>
    /// 单批最多提交的记录数，剩余数据留给后续批次。
    /// <para>Maximum rows per commit, leaving excess work for later batches.</para>
    /// </summary>
    public int WriteBatchMaxSize { get; set; } = 256;

    /// <summary>
    /// 用于 DfuiSqliteOptions 的 Write Batch Flush Interval 时间计算，调用方应保持计时基准一致。
    /// <para>Maximum wait before flushing buffered write queue items to SQLite.</para>
    /// </summary>
    public TimeSpan WriteBatchFlushInterval { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>
    /// 用于 DfuiSqliteOptions 的 Write Queue Capacity 边界判断，应在分配或执行前核对。
    /// <para>Capacity of the telemetry buffer. Audit records and flush barriers have a separate queue.</para>
    /// </summary>
    public int WriteQueueCapacity { get; set; } = 16_384;

    /// <summary>
    /// 用于 DfuiSqliteOptions 的 Telemetry Retention 时间计算，调用方应保持计时基准一致。
    /// <para>Age limit for telemetry rows. Set to null to retain all telemetry. Does not affect audit rows.</para>
    /// </summary>
    public TimeSpan? TelemetryRetention { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// 用于 DfuiSqliteOptions 的 Telemetry Maintenance Interval 时间计算，调用方应保持计时基准一致。
    /// <para>Time between background telemetry retention runs.</para>
    /// </summary>
    public TimeSpan TelemetryMaintenanceInterval { get; set; } = TimeSpan.FromHours(1);
}
