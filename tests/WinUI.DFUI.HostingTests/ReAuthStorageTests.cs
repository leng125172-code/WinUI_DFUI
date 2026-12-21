// ============================================================================
// 文件名称 / File Name   : ReAuthStorageTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ReAuthStorage 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ReAuthStorage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对身份验证和会话权限。
//                          Checks identity and session permissions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#pragma warning disable CA2007 // Test fixtures retain their context.
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ReAuthStorage 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ReAuthStorage.</para>
/// </summary>
[TestClass]
public sealed class ReAuthStorageTests
{
    /// <summary>
    /// 在 ReAuthStorage 场景下核对 <c>(await audit.VerifyIntegrityAsync()).IsValid</c>，期望结果为 <c>true</c>。
    /// <para>Checks that Sqlite Review Audit Confirms Dual Identity And Integrity With Idempotent Registration by comparing <c>(await audit.VerifyIntegrityAsync()).IsValid</c> with <c>true</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 ReAuthStorageTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Sqlite Review Sink Reports Commit Failure And Closed Queue Admission by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
