// ============================================================================
// 文件名称 / File Name   : IDfuiTelemetryStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 为 IDfuiSqliteStore 提供 EnqueueTelemetry, QueryRecentTelemetryAsync 操作，调用范围由 IDfuiTelemetryStore 限定。
//                          Provides EnqueueTelemetry, QueryRecentTelemetryAsync operations for IDfuiSqliteStore through IDfuiTelemetryStore.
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
/// 在 SqliteStore 中隔离 IDfuiTelemetryStore 的SQLite 读写与事务。
/// <para>Isolates SQLite access and transactions for IDfuiTelemetryStore within SqliteStore.</para>
/// </summary>
public interface IDfuiTelemetryStore
{
    /// <summary>
    /// 供 IDfuiTelemetryStore 核对 Dropped Telemetry Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dropped telemetry count in IDfuiTelemetryStore. Read again after concurrent updates.</para>
    /// </summary>
    long DroppedTelemetryCount { get; }
    /// <summary>
    /// 为 IDfuiTelemetryStore 约定 Enqueue Telemetry 的调用边界，依据SQLite 读写与事务的当前状态处理。
    /// <para>Defines the enqueue telemetry operation for SQLite access and transactions within IDfuiTelemetryStore.</para>
    /// </summary>
    /// <param name="stationCode">传给 EnqueueTelemetry 的 string 输入。 / string input to EnqueueTelemetry.</param>
    /// <param name="metricName">传给 EnqueueTelemetry 的 string 输入。 / string input to EnqueueTelemetry.</param>
    /// <param name="metricValue">传给 EnqueueTelemetry 的 double 输入。 / double input to EnqueueTelemetry.</param>
    /// <param name="unit">传给 EnqueueTelemetry 的 string 输入。省略时为 <c>""</c>。 / string input to EnqueueTelemetry. Defaults to <c>""</c>.</param>
    /// <param name="status">本次调用的 status 输入，按 string 约定处理。省略时为 <c>"OK"</c>。 / string input for status in this operation. Defaults to <c>"OK"</c>.</param>
    /// <param name="timestampUtc">用于跨时区比较事件先后的 UTC 时间。省略时为 <c>null</c>。 / UTC event time for ordering records across time zones. Defaults to <c>null</c>.</param>
    /// <returns>满足 EnqueueTelemetry 判定条件时为真。 / True when the enqueue telemetry condition holds.</returns>
    bool EnqueueTelemetry(string stationCode, string metricName, double metricValue, string unit = "", string status = "OK", DateTimeOffset? timestampUtc = null);
    /// <summary>
    /// 在 IDfuiTelemetryStore 中调度 Query Recent Telemetry，调用方需要观察异步结果及异常。
    /// <para>Coordinates query recent telemetry in IDfuiTelemetryStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="stationCode">传给 QueryRecentTelemetryAsync 的 string? 输入。省略时为 <c>null</c>。 / string? input to QueryRecentTelemetryAsync. Defaults to <c>null</c>.</param>
    /// <param name="limit">传给 QueryRecentTelemetryAsync 的 int 输入。省略时为 <c>50</c>。 / int input to QueryRecentTelemetryAsync. Defaults to <c>50</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 QueryRecentTelemetryAsync 的处理结果。 / Await for the result of query recent telemetry.</returns>
    Task<IReadOnlyList<DfuiTelemetryRecord>> QueryRecentTelemetryAsync(string? stationCode = null, int limit = 50, CancellationToken cancellationToken = default);
}
