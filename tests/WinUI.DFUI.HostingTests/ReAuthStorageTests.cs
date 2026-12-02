#pragma warning disable CA2007 // Test fixtures retain their context.
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ReAuthStorageTests
{
    [TestMethod]
    public async Task SqliteReviewAuditConfirmsDualIdentityAndIntegrityWithIdempotentRegistration()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-review-" + Guid.NewGuid().ToString("N"));
        try
        {
            var builder = DfuiHost.CreateApplicationBuilder();
            builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            builder.AddDfuiSqlite(options => options.EnableAuditHashChain = true);
            builder.Services.AddDfuiSqliteAudit().AddDfuiSqliteAudit();
            using var host = builder.Build(); await host.StartAsync();
            var sink = host.Services.GetServices<IDfuiReAuthAuditSink>().Single();
            var op = new DfuiUserSession("OP-01", "Operator", DfuiRole.Operator, "A", DateTimeOffset.UtcNow);
            var reviewer = new DfuiUserSession("ENG-02", "Reviewer", DfuiRole.Engineer, "A", DateTimeOffset.UtcNow);
            foreach (var status in new[] { DfuiReAuthStatus.Approved, DfuiReAuthStatus.Denied })
                await sink.RecordAsync(new(Guid.NewGuid(), DateTimeOffset.UtcNow, op, reviewer, "ENG-02", "Recipe.Apply", "ST-01", status));
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            var rows = await audit.QueryRecentAuditAsync(); Assert.AreEqual(2, rows.Count);
            foreach (var row in rows)
            {
                Assert.AreEqual("OP-01", row.Account); Assert.AreEqual("Operator", row.Role); Assert.AreEqual("ST-01", row.Target);
                var record = System.Text.Json.JsonSerializer.Deserialize<DfuiReAuthAuditRecord>(row.Detail)!;
                Assert.AreEqual("ENG-02", record.Reviewer?.Account); Assert.AreEqual("Recipe.Apply", record.Action);
                Assert.AreEqual("ReAuth." + record.Status, row.Action);
                Assert.IsFalse(row.Detail.Contains("SecretOrCode"));
            }
            Assert.AreEqual(true, (await audit.VerifyIntegrityAsync()).IsValid);
            await host.StopAsync();
        }
        finally { SqliteConnection.ClearAllPools(); if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [TestMethod]
    public async Task SqliteReviewSinkReportsCommitFailureAndClosedQueueAdmission()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-review-failure-" + Guid.NewGuid().ToString("N"));
        try
        {
            var builder = DfuiHost.CreateApplicationBuilder();
            builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            builder.AddDfuiSqlite(); builder.Services.AddDfuiSqliteAudit();
            using var host = builder.Build(); await host.StartAsync();
            var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await Task.Run(async () =>
            {
                using var connection = await sqlite.OpenConnectionAsync(); using var command = connection.CreateCommand();
                command.CommandText = "CREATE TRIGGER reject_review BEFORE INSERT ON dfui_audit_log BEGIN SELECT RAISE(ABORT, 'fixture rejection'); END;";
                await command.ExecuteNonQueryAsync();
            });
            var sink = host.Services.GetServices<IDfuiReAuthAuditSink>().Single();
            var record = new DfuiReAuthAuditRecord(Guid.NewGuid(), DateTimeOffset.UtcNow, null, null, "", "Recipe.Apply", "ST-01", DfuiReAuthStatus.Denied);
            await Assert.ThrowsAsync<IOException>(() => sink.RecordAsync(record));
            Assert.AreEqual(0, (await host.Services.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync()).Count);
            await host.StopAsync();
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => sink.RecordAsync(record));
        }
        finally { SqliteConnection.ClearAllPools(); if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
}
