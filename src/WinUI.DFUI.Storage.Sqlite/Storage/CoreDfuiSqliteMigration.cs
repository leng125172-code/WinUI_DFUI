// ============================================================================
// 文件名称 / File Name   : CoreDfuiSqliteMigration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteStore.cs 拆分 / Extracted from DfuiSqliteStore.cs
// 功能说明 / Description : 为 DfuiSqliteStore 提供 ApplyAsync 操作，调用范围由 CoreDfuiSqliteMigration 限定。
//                          Provides ApplyAsync operations for DfuiSqliteStore through CoreDfuiSqliteMigration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStore 的数据边界。
//                          Coordinates data exchanged with SqliteStore in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Storage;

internal sealed class CoreDfuiSqliteMigration : IDfuiSqliteMigration
{
    /// <summary>
    /// 由当前实例的 <c>1</c> 计算，读取时以 CoreDfuiSqliteMigration 的状态为准。
    /// <para>Derived from <c>1</c> in the current CoreDfuiSqliteMigration context.</para>
    /// </summary>
    public int Version => 1;
    /// <summary>
    /// 供 CoreDfuiSqliteMigration 处理SQLite 读写与事务时使用的 Name，按 string 契约传递。
    /// <para>Carries name as string for SQLite access and transactions in CoreDfuiSqliteMigration.</para>
    /// </summary>
    public string Name => "CoreIndustrialTables";

    /// <summary>
    /// 在 CoreDfuiSqliteMigration 中执行 Apply，等待 ExecuteNonQueryAsync 返回后再继续后续处理。
    /// <para>Coordinates apply in CoreDfuiSqliteMigration, awaiting ExecuteNonQueryAsync before continuing.</para>
    /// </summary>
    /// <param name="connection">传给 ApplyAsync 的 SqliteConnection 输入。 / SqliteConnection input to ApplyAsync.</param>
    /// <param name="transaction">用于初始化 Transaction 的 SqliteTransaction 值。 / SqliteTransaction value used to initialize Transaction.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task ApplyAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE IF NOT EXISTS dfui_kv_cache (
                key TEXT PRIMARY KEY,
                value_json TEXT NOT NULL,
                updated_utc_ms INTEGER NOT NULL,
                expires_utc_ms INTEGER NULL
            );
            """;
        using var cmd = connection.CreateCommand();
        cmd.Transaction = transaction;
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
