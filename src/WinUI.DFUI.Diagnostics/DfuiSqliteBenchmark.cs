using System.Diagnostics;
using Microsoft.Data.Sqlite;
using SQLitePCL;

namespace WinUI.DFUI.Diagnostics;

public sealed record DfuiSqliteBenchmarkResult(
    int RowCount, double ElapsedMilliseconds, double RowsPerSecond, string JournalMode)
{
    /// <summary>Full background operation, including database initialization, disposal and cleanup.</summary>
    public double TotalElapsedMilliseconds { get; init; }
}

public static class DfuiSqliteBenchmark
{
    /// <summary>Measures a prepared transaction in a private temporary WAL database.</summary>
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
