// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : WinUI.DFUI.SqlCipherSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WinUI.DFUI.SqlCipherSmoke 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WinUI.DFUI.SqlCipherSmoke.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将 SqlCipherSmoke 的实际输出与场景预期比对。
//                          Compare the observed SqlCipherSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

Console.WriteLine($"DFUI runtime OS={RuntimeInformation.OSArchitecture} Process={RuntimeInformation.ProcessArchitecture} RID={RuntimeInformation.RuntimeIdentifier}");
if (args.Contains("--require-native-arm64", StringComparer.Ordinal) &&
    (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.Arm64 ||
     RuntimeInformation.ProcessArchitecture != Architecture.Arm64))
{
    Console.Error.WriteLine("The SQLCipher probe requires a native Windows ARM64 process.");
    return 2;
}

const string key = "DFUI smoke ' passphrase";
const string cacheMarker = "dfui-encrypted-cache-payload";
const string auditMarker = "dfui-encrypted-audit-payload";
var work = Directory.CreateTempSubdirectory("dfui-sqlcipher-");

try
{
    var missing = Path.Combine(work.FullName, "missing");
    using (var host = CreateHost(missing))
    {
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await ExpectAsync<InvalidOperationException>(() => store.InitializeAsync());
        Require(!File.Exists(store.DatabasePath), "A missing password created a database.");
    }

    var plain = Path.Combine(work.FullName, "legacy");
    Directory.CreateDirectory(plain);
    string plainFile = Path.Combine(plain, "dfui-local.db");
    using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = plainFile, Pooling = false }.ToString()))
    {
        connection.Open();
        Execute(connection, "CREATE TABLE legacy(value TEXT); INSERT INTO legacy VALUES ('legacy plaintext');");
    }
    var plainHash = FileHash(plainFile);
    using (var host = CreateHost(plain, key))
    {
        await ExpectAsync<SqliteException>(() => host.Services.GetRequiredService<IDfuiSqliteStore>().InitializeAsync());
        Require(plainHash.SequenceEqual(FileHash(plainFile)), "Opening a plaintext database with a password changed it.");
    }

    var encrypted = Path.Combine(work.FullName, "encrypted");
    string replayFile = Path.Combine(encrypted, "dfui-deadletter.jsonl");
    var (database, cipherVersion, sealedAudit) = await WithStartedHostAsync(encrypted, key, async services =>
    {
        var storage = services.GetRequiredService<IDfuiSqliteStore>();
        var audits = services.GetRequiredService<IDfuiAuditStore>();
        using var connection = await storage.OpenConnectionAsync();
        Require(!connection.ConnectionString.Contains(key, StringComparison.Ordinal), "The public connection exposed the passphrase.");
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA cipher_version;";
        string version = (string?)command.ExecuteScalar() ?? throw new InvalidOperationException("SQLCipher is missing.");
        Require((await storage.GetStatsAsync()).JournalMode == "wal", "SQLCipher did not use WAL.");
        await storage.SetCacheAsync("fixture", cacheMarker);
        Require(await storage.GetCacheAsync("fixture") == cacheMarker, "The keyed read did not return the original value.");
        byte[] wal = await ReadLiveWalAsync(storage.DatabasePath + "-wal");
        Require(wal.Length > 32 && BinaryPrimitives.ReadUInt32BigEndian(wal) is 0x377f0682 or 0x377f0683,
            "The live WAL did not contain any frames.");
        Require(!ContainsText(wal, cacheMarker), "The live WAL contained the plaintext payload.");
        var bundle = await services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Path.Combine(work.FullName, "cipher-support.zip"));
        using (var zip = ZipFile.OpenRead(bundle.FilePath))
        {
            foreach (var entry in zip.Entries)
            {
                using var reader = new StreamReader(entry.Open()); string text = reader.ReadToEnd();
                Require(!text.Contains(key, StringComparison.Ordinal) && !text.Contains(cacheMarker, StringComparison.Ordinal)
                    && !text.Contains(storage.DatabasePath, StringComparison.Ordinal), "Diagnostics exposed encrypted-storage secrets.");
                if (entry.FullName == "sources/sqlite.json")
                { using var summary = JsonDocument.Parse(text); Require(summary.RootElement.GetProperty("status").GetString() == "collected", "SQLCipher diagnostics did not collect its summary."); }
            }
            Require(zip.GetEntry("sources/sqlite.json") is not null, "SQLCipher diagnostics source missing.");
        }

        Execute(connection, "CREATE TRIGGER fixture_reject_audit BEFORE INSERT ON dfui_audit_log BEGIN SELECT RAISE(ABORT, 'fixture unavailable'); END;");
        Require(audits.EnqueueAudit("operator-fixture", "Operator", "DemoAudit", "Fixture", auditMarker), "The fixture audit was rejected.");
        await ExpectAsync<IOException>(() => storage.FlushAsync()).WaitAsync(TimeSpan.FromSeconds(15));
        var lines = File.ReadAllLines(replayFile);
        Require(lines is [var line] && line.StartsWith("dpapi-v1:", StringComparison.Ordinal)
            && !line.Contains(auditMarker, StringComparison.Ordinal), "The failed audit was not protected on disk.");
        Execute(connection, "DROP TRIGGER fixture_reject_audit;");
        Execute(connection, """
            CREATE TRIGGER fixture_require_full_audit BEFORE INSERT ON dfui_audit_log
            WHEN (SELECT synchronous FROM pragma_synchronous) <> 2
            BEGIN SELECT RAISE(ABORT, 'encrypted audit requires FULL'); END;
            """);
        return (storage.DatabasePath, version, lines[0]);
    });

    byte[] file = File.ReadAllBytes(database);
    Require(file.Length > 16 && !file.AsSpan().StartsWith("SQLite format 3\0"u8) && !ContainsText(file, cacheMarker),
        "The database still exposes SQLite plaintext.");
    using (var host = CreateHost(encrypted, "wrong test password"))
    {
        await ExpectAsync<SqliteException>(() => host.Services.GetRequiredService<IDfuiSqliteStore>().InitializeAsync());
        Require(file.SequenceEqual(File.ReadAllBytes(database)) && File.ReadAllLines(replayFile).Single() == sealedAudit,
            "Using a wrong password changed the database or its pending audit records.");
    }
    using (var unkeyed = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = database, Mode = SqliteOpenMode.ReadOnly, Pooling = false
    }.ToString()))
    {
        await ExpectAsync<SqliteException>(() =>
        {
            unkeyed.Open();
            Execute(unkeyed, "SELECT name FROM sqlite_master;");
            return Task.CompletedTask;
        });
    }

    for (int run = 0; run < 2; run++)
    {
        if (run == 1)
            File.WriteAllLines(replayFile, [sealedAudit]);
        bool retained = await WithStartedHostAsync(encrypted, key, async services =>
        {
            var storage = services.GetRequiredService<IDfuiSqliteStore>();
            await storage.FlushAsync().WaitAsync(TimeSpan.FromSeconds(15));
            Require(!File.Exists(replayFile), "Successful encrypted replay retained the sidecar.");
            var recovered = await services.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync();
            Require(recovered is [{ Detail: auditMarker }], "Replay lost or duplicated the protected audit.");
            return await storage.GetCacheAsync("fixture") == cacheMarker;
        });
        Require(retained, "The key did not reopen the database.");
    }
    Require((await DfuiSqliteBenchmark.RunAsync(100)).RowCount == 100, "Diagnostics failed in the SQLCipher app.");
    Console.WriteLine($"PASS SQLCipher {cipherVersion}: no key, wrong key, legacy database, keyed reads, encrypted WAL, DPAPI replay at FULL synchronization, deduplication and diagnostics");
}
finally
{
    SqliteConnection.ClearAllPools();
    work.Delete(recursive: true);
}

return 0;

static IHost CreateHost(string directory, string? password = null)
{
    var builder = DfuiHost.CreateApplicationBuilder();
    builder.Logging.ClearProviders();
    builder.Logging.AddSimpleConsole();
    builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
    builder.AddDfuiSqlite(options => options.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(15));
    builder.Services.AddDfuiSqliteAudit();
    builder.Services.AddDfuiDiagnosticsBundles();
    if (password is not null)
        builder.Services.AddDfuiSqliteEncryption(_ => password);
    return builder.Build();
}

static async Task<T> WithStartedHostAsync<T>(string directory, string password, Func<IServiceProvider, Task<T>> verify)
{
    using var host = CreateHost(directory, password);
    await host.StartAsync();
    try { return await verify(host.Services); }
    finally { await host.StopAsync(); }
}

static async Task<byte[]> ReadLiveWalAsync(string path)
{
    await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    var bytes = new byte[checked((int)stream.Length)];
    await stream.ReadExactlyAsync(bytes);
    return bytes;
}

static void Execute(SqliteConnection connection, string sql)
{
    using var command = connection.CreateCommand();
    command.CommandText = sql;
    command.ExecuteNonQuery();
}

static byte[] FileHash(string path) => SHA256.HashData(File.ReadAllBytes(path));
static bool ContainsText(byte[] bytes, string value) => bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(value)) >= 0;

static async Task ExpectAsync<TException>(Func<Task> action) where TException : Exception
{
    try { await action(); }
    catch (TException) { return; }
    throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
