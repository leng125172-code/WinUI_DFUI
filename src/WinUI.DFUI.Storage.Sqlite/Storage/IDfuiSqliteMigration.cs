// ============================================================================
// 文件名称 / File Name   : IDfuiSqliteMigration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiSqliteStore.cs 拆分 / Extracted from IDfuiSqliteStore.cs
// 功能说明 / Description : 为 IDfuiSqliteStore 提供 ApplyAsync 操作，调用范围由 IDfuiSqliteMigration 限定。
//                          Provides ApplyAsync operations for IDfuiSqliteStore through IDfuiSqliteMigration.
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
/// 在 SqliteStore 中隔离 IDfuiSqliteMigration 的SQLite 读写与事务。
/// <para>Extensible SQLite schema migration registered via <c>AddDfuiSqliteMigration&lt;T&gt;()</c>.</para>
/// </summary>
public interface IDfuiSqliteMigration
{
    /// <summary>
    /// 供 IDfuiSqliteMigration 处理SQLite 读写与事务时使用的 Version，按 int 契约传递。
    /// <para>Carries version as int for SQLite access and transactions in IDfuiSqliteMigration.</para>
    /// </summary>
    int Version { get; }
    /// <summary>
    /// 供 IDfuiSqliteMigration 处理SQLite 读写与事务时使用的 Name，按 string 契约传递。
    /// <para>Carries name as string for SQLite access and transactions in IDfuiSqliteMigration.</para>
    /// </summary>
    string Name { get; }
    /// <summary>
    /// 在 IDfuiSqliteMigration 中调度 Apply，调用方需要观察异步结果及异常。
    /// <para>Coordinates apply in IDfuiSqliteMigration. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="connection">传给 ApplyAsync 的 SqliteConnection 输入。 / SqliteConnection input to ApplyAsync.</param>
    /// <param name="transaction">传给 ApplyAsync 的 SqliteTransaction 输入。 / SqliteTransaction input to ApplyAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task ApplyAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken);
}
