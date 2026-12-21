// ============================================================================
// 文件名称 / File Name   : WindowPlacementIntegrationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WindowPlacementIntegration 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WindowPlacementIntegration.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口位置恢复。
//                          Checks window placement restoration using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 WindowPlacementIntegration 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for WindowPlacementIntegration.</para>
/// </summary>
[TestClass]
public sealed class WindowPlacementIntegrationTests
{
    /// <summary>
    /// 验证 WindowPlacementIntegrationTests 的场景 RealJsonStoreRoundTripsMultiplePlacementsInANewHost，核对触发条件和可观察结果。
    /// <para>Checks that real Json Store Round Trips Multiple Placements In ANew Host.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RealJsonStoreRoundTripsMultiplePlacementsInANewHost()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-placement-" + Guid.NewGuid().ToString("N"));
        var normal = new DfuiWindowPlacement(new(-1800, 100, 900, 700), true);
        var child = new DfuiWindowPlacement(new(200, 120, 600, 500), false);
        try
        {
            var builder = DfuiHost.CreateApplicationBuilder();
            builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            using (var host = builder.Build())
            {
                var placement = host.Services.GetRequiredService<DfuiWindowPlacementStore>();
                await placement.LoadAsync().ConfigureAwait(false);
                placement.Queue("main", normal); placement.Queue("telemetry", child);
                await placement.FlushAsync().ConfigureAwait(false);
                var config = host.Services.GetRequiredService<IDfuiConfigStore>();
                string original = await File.ReadAllTextAsync(config.FilePath).ConfigureAwait(false);
                // A future root schema would fail a disk read. Startup theme restoration
                // must instead reuse the snapshot that async placement loading committed.
                await File.WriteAllTextAsync(config.FilePath, "{\"schemaVersion\":2147483647}").ConfigureAwait(false);
                try { Assert.AreSame(config.Snapshot, config.ReadStartupSnapshot()); }
                finally { await File.WriteAllTextAsync(config.FilePath, original).ConfigureAwait(false); }
            }
            var next = DfuiHost.CreateApplicationBuilder();
            next.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            using var restarted = next.Build();
            var loaded = restarted.Services.GetRequiredService<DfuiWindowPlacementStore>();
            await loaded.LoadAsync().ConfigureAwait(false);
            Assert.AreEqual(normal, loaded.Get("main")); Assert.AreEqual(child, loaded.Get("telemetry"));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    /// <summary>
    /// 验证 WindowPlacementIntegrationTests 的场景 RepeatedFrameworkRegistrationHasOneHostLocalPlacementStore，核对触发条件和可观察结果。
    /// <para>Checks that repeated Framework Registration Has One Host Local Placement Store.</para>
    /// </summary>
    [TestMethod]
    public void RepeatedFrameworkRegistrationHasOneHostLocalPlacementStore()
    {
        var first = DfuiHost.CreateApplicationBuilder(); first.Services.AddWinUiDfui().AddWinUiDfui();
        var second = DfuiHost.CreateApplicationBuilder();
        using var host = first.Build(); using var other = second.Build();
        Assert.AreEqual(1, host.Services.GetServices<DfuiWindowPlacementStore>().Count());
        Assert.AreNotSame(host.Services.GetRequiredService<DfuiWindowPlacementStore>(), other.Services.GetRequiredService<DfuiWindowPlacementStore>());
        Assert.AreSame(host.Services.GetRequiredService<DfuiWindowManager>(), host.Services.GetRequiredService<IDfuiWindowManager>());
    }
}
