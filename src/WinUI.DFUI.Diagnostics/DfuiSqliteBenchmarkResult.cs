// ============================================================================
// 文件名称 / File Name   : DfuiSqliteBenchmarkResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteBenchmark.cs 拆分 / Extracted from DfuiSqliteBenchmark.cs
// 功能说明 / Description : 处理 SqliteBenchmark 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteBenchmark.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Diagnostics 内协调调用方和 SqliteBenchmark 的数据边界。
//                          Coordinates data exchanged with SqliteBenchmark in Diagnostics.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace WinUI.DFUI.Diagnostics;

/// <summary>
/// 处理 SqliteBenchmark 中的SQLite 读写与事务。
/// <para>Handles SQLite access and transactions in SqliteBenchmark.</para>
/// </summary>
/// <param name="RowCount">参与本次统计的记录数，计算吞吐量时与耗时采用同一范围。 / Rows covered by the elapsed interval used for throughput.</param>
/// <param name="ElapsedMilliseconds">本次测量的耗时，单位为毫秒。 / Duration of the measured operation in milliseconds.</param>
/// <param name="RowsPerSecond">按本次处理行数和实际耗时计算的平均吞吐量。 / Average row throughput over the measured interval.</param>
/// <param name="JournalMode">SQLite 事务日志模式，影响读写并发与恢复方式。 / SQLite journaling mode governing concurrent access and recovery.</param>
public sealed record DfuiSqliteBenchmarkResult(
    int RowCount, double ElapsedMilliseconds, double RowsPerSecond, string JournalMode)
{
    /// <summary>
    /// 供 DfuiSqliteBenchmarkResult 处理SQLite 读写与事务时使用的 TotalElapsedMilliseconds，按 double 契约传递。
    /// <para>Full background operation, including database initialization, disposal and cleanup.</para>
    /// </summary>
    public double TotalElapsedMilliseconds { get; init; }
}
