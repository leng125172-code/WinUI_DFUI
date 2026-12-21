// ============================================================================
// 文件名称 / File Name   : DfuiSqliteBenchmark.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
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
public static class DfuiSqliteBenchmark
{
    /// <summary>
    /// 在 DfuiSqliteBenchmark 中调度 Run，调用方需要观察异步结果及异常。
    /// <para>Measures a prepared transaction in a private temporary WAL database.</para>
    /// </summary>
    /// <param name="rowCount">传给 Clamp 的 int 输入。省略时为 <c>5_000</c>。 / int input to Clamp. Defaults to <c>5_000</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 RunAsync 的处理结果。 / Await for the result of run.</returns>
    public static Task<DfuiSqliteBenchmarkResult> RunAsync(int rowCount = 5_000, CancellationToken cancellationToken = default) =>
        Task.Run(() =>
        {
            var total = Stopwatch.StartNew();
            var result = RunCore(Math.Clamp(rowCount, 100, 200_000), cancellationToken);
            return result with { TotalElapsedMilliseconds = total.Elapsed.TotalMilliseconds };
        }, cancellationToken);

    private static DfuiSqliteBenchmarkResult RunCore(int count, CancellationToken cancellationToken)
    {
        EnsureSqliteProvider();
        var directory = Directory.CreateTempSubdirectory("dfui-benchmark-");
        try
        {
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(directory.FullName, "benchmark.db"),
                Pooling = false
            }.ToString());
            connection.Open();
            string mode;
            using (var setup = connection.CreateCommand())
            {
                setup.CommandText = "PRAGMA journal_mode=WAL;";
                mode = (string)setup.ExecuteScalar()!;
                setup.CommandText = """
                    PRAGMA synchronous=NORMAL;
                    CREATE TABLE benchmark (id INTEGER PRIMARY KEY, ts INTEGER NOT NULL, code TEXT NOT NULL, value REAL NOT NULL);
                    """;
                setup.ExecuteNonQuery();
            }

            long baseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var watch = Stopwatch.StartNew();
            using var transaction = connection.BeginTransaction();
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT INTO benchmark (ts, code, value) VALUES ($timestamp, 'ST-02', $value);";
            var timestamp = insert.Parameters.Add("$timestamp", SqliteType.Integer);
            var value = insert.Parameters.Add("$value", SqliteType.Real);
            insert.Prepare();
            for (int row = 0; row < count; row++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                timestamp.Value = baseTimestamp + row;
                value.Value = 8.4 + (row % 10) * 0.01;
                insert.ExecuteNonQuery();
            }
            transaction.Commit();
            watch.Stop();
            double milliseconds = Math.Max(0.1, watch.Elapsed.TotalMilliseconds);
            return new DfuiSqliteBenchmarkResult(count, milliseconds, count * 1_000 / milliseconds, mode);
        }
        finally
        {
            try { directory.Delete(recursive: true); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Trace.TraceWarning("Could not remove temporary SQLite benchmark data: {0}", error);
            }
        }
    }

    private static void EnsureSqliteProvider()
    {
        // Microsoft.Data.Sqlite initializes the app's bundle on first use.
        if (Type.GetType("SQLitePCL.Batteries_V2, SQLitePCLRaw.batteries_v2") is not null)
            return;

        lock (typeof(raw))
        {
            try { _ = raw.GetNativeLibraryName(); }
            catch (Exception error) when (error.Message.StartsWith("You need to call SQLitePCL.raw.SetProvider()", StringComparison.Ordinal))
            {
                raw.SetProvider(new SQLite3Provider_e_sqlite3());
                raw.FreezeProvider();
            }
        }
    }
}
