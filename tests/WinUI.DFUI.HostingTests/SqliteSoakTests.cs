// ============================================================================
// 文件名称 / File Name   : SqliteSoakTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 SqliteSoak 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for SqliteSoak.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对SQLite 读写与事务。
//                          Checks SQLite access and transactions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Soak;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 SqliteSoak 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for SqliteSoak.</para>
/// </summary>
[TestClass]
public sealed class SqliteSoakTests
{
    /// <summary>
    /// 在 SqliteSoak 场景下核对 <c>result.Rounds</c>，期望结果为 <c>12</c>。
    /// <para>Checks that Repeated Production Writes Retain Audits And Reuse Telemetry Space Within Memory Bounds by comparing <c>result.Rounds</c> with <c>12</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RepeatedProductionWritesRetainAuditsAndReuseTelemetrySpaceWithinMemoryBounds()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-storage-soak-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var result = await SqliteRetentionSoak.RunAsync(directory, timeout.Token).ConfigureAwait(false);
            Assert.AreEqual("PASS", result.Result); Assert.AreEqual(12, result.Rounds);
            Console.WriteLine("SOAK SQLite " + JsonSerializer.Serialize(result));
        }
        finally { SqliteConnection.ClearAllPools(); if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
}
