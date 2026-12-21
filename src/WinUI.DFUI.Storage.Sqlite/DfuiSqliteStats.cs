// ============================================================================
// 文件名称 / File Name   : DfuiSqliteStats.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 将 DroppedTelemetryCount 等关联数据传给 IDfuiSqliteStore，保持同一份上下文。
//                          Groups DroppedTelemetryCount in a single DfuiSqliteStats context for IDfuiSqliteStore.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStore 的数据边界。
//                          Coordinates data exchanged with SqliteStore in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Data.Sqlite;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 将 SqliteStore 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related SqliteStore fields together for a single invocation.</para>
/// </summary>
/// <param name="DatabasePath">当前存储实例使用的数据库文件位置。 / Database file selected for this store instance.</param>
/// <param name="FileSizeBytes">按字节统计的大小，不能直接当作记录条数。 / Size in bytes independent of record count.</param>
/// <param name="JournalMode">SQLite 事务日志模式，影响读写并发与恢复方式。 / SQLite journaling mode governing concurrent access and recovery.</param>
/// <param name="TelemetryRowCount">统计时数据库中的遥测记录数。 / Telemetry rows present at measurement time.</param>
/// <param name="AuditRowCount">统计时数据库中的审计记录数。 / Audit rows present at measurement time.</param>
/// <param name="TotalBatchesCommitted">事务已提交的批次数，排队中的批次不计入。 / Batches committed to storage, excluding pending work.</param>
/// <param name="TotalQueuedRowsWritten">通过队列完成写入的累计记录数。 / Cumulative rows written through the queue.</param>
/// <param name="LastFlushMilliseconds">上一次刷新耗时，单位为毫秒。 / Duration of the latest flush in milliseconds.</param>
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
    /// <summary>
    /// 供 DfuiSqliteStats 核对 Dropped Telemetry Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dropped telemetry count in DfuiSqliteStats. Read again after concurrent updates.</para>
    /// </summary>
    public long DroppedTelemetryCount { get; init; }
}
