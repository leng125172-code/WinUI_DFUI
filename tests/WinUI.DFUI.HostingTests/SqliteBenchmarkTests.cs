// ============================================================================
// 文件名称 / File Name   : SqliteBenchmarkTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 SqliteBenchmark 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for SqliteBenchmark.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对SQLite 读写与事务。
//                          Checks SQLite access and transactions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#pragma warning disable CA2007 // The fixture deliberately observes a real Windows dispatcher.
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 SqliteBenchmark 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for SqliteBenchmark.</para>
/// </summary>
[TestClass]
public sealed class SqliteBenchmarkTests
{
    /// <summary>
    /// 验证 SqliteBenchmarkTests 的场景 FullBenchmarkLifecycleYieldsCallerDispatcher，核对触发条件和可观察结果。
    /// <para>Checks that full Benchmark Lifecycle Yields Caller Dispatcher.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FullBenchmarkLifecycleYieldsCallerDispatcher()
    {
        var services = new ServiceCollection();
        services.AddWinUiDfui();
        using var host = services.BuildServiceProvider();
        var dispatcher = host.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        Task? writes = null;
        try
        {
            writes = await dispatcher.EnqueueAsync<Task>(async () =>
            {
                for (int run = 0; run < 3; run++)
                {
                    var result = await DfuiSqliteBenchmark.RunAsync(200_000).ConfigureAwait(false);
                    Assert.IsTrue(result.TotalElapsedMilliseconds >= result.ElapsedMilliseconds);
                    Assert.AreEqual(200_000, result.RowCount);
                }
            }).WaitAsync(TimeSpan.FromSeconds(3));
            bool active = await dispatcher.EnqueueAsync(() => !writes.IsCompleted).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.IsTrue(active, "The caller dispatcher could not process a heartbeat during real SQLite writes.");
            await writes.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            try { if (writes is not null) await writes; }
            finally { await controller.ShutdownQueueAsync(); }
        }
    }

    /// <summary>
    /// 验证 SqliteBenchmarkTests 的场景 CancelledBenchmarkNeverReportsSuccessfulWrites，核对触发条件和可观察结果。
    /// <para>Checks that cancelled Benchmark Never Reports Successful Writes.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelledBenchmarkNeverReportsSuccessfulWrites()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        try
        {
            await DfuiSqliteBenchmark.RunAsync(5_000, source.Token);
            Assert.Fail("A cancelled benchmark reported success.");
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
    }
}
