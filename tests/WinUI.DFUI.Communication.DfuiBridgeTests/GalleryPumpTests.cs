// ============================================================================
// 文件名称 / File Name   : GalleryPumpTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
// 功能说明 / Description : 验证 Gallery 采集故障与停机等待。
//                          Verify Gallery sampling failures and shutdown waits.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 区分监督异常与调用方取消停机等待。
//                          Distinguish supervisor failure from caller cancellation during shutdown.
// 关键约束 / Constraints : 每次测试使用独立的内存模拟器和宿主。
//                          Use a separate in-memory simulator and Host per test.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Gallery.Communication;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 在采样仍可继续时检查监督任务退出与停止等待。
/// <para>Check supervisor termination and shutdown waits while sampling remains available.</para>
/// </summary>
[TestClass]
public sealed class GalleryPumpTests
{
    /// <summary>
    /// 监督异常应在宿主运行期间报告，不能等到关闭宿主才被观察到。
    /// <para>Report observer failures while the Host is running, before shutdown begins.</para>
    /// </summary>
    /// <returns>等待原始故障日志以及宿主清理。 / Wait for the original error log and Host cleanup.</returns>
    [TestMethod]
    public async Task SupervisorFailureIsReportedBeforeHostShutdown()
    {
        var observer = new GalleryPumpObserver { Failure = new InvalidOperationException("Supervisor test") };
        using var host = CreateHost(observer);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await host.StartAsync(timeout.Token);
        try
        {
            await observer.Entered.Task.WaitAsync(timeout.Token);
            observer.Release.TrySetResult();
            var error = await observer.Logged.Task.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.AreSame(observer.Failure, error);
        }
        finally
        {
            observer.Release.TrySetResult();
            await host.StopAsync(TimeSpan.FromSeconds(5));
        }
    }

    /// <summary>
    /// 监督回调尚未返回时，取消停机等待不能报告成功，后续仍可等待清理。
    /// <para>A cancelled stop wait must not succeed while an observer is blocked. A later wait can join cleanup.</para>
    /// </summary>
    /// <returns>等待回调退出并检查正常停止无异常。 / Wait for observer exit and check clean shutdown.</returns>
    [TestMethod]
    public async Task CancelledStopCanBeAwaitedAgainUntilObserverReturns()
    {
        var observer = new GalleryPumpObserver();
        using var host = CreateHost(observer);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await host.StartAsync(timeout.Token);
        try
        {
            await observer.Entered.Task.WaitAsync(timeout.Token);
            var pump = host.Services.GetServices<IHostedService>().OfType<GalleryCommunicationSimulationPump>().Single();
            await Assert.ThrowsAsync<OperationCanceledException>(() => pump.StopAsync(new CancellationToken(true)));
            var pending = pump.StopAsync(timeout.Token);
            Assert.IsFalse(pending.IsCompleted);
            observer.Release.TrySetResult();
            await pending;
            Assert.IsFalse(observer.Logged.Task.IsCompleted);
        }
        finally
        {
            observer.Release.TrySetResult();
            await host.StopAsync(TimeSpan.FromSeconds(5));
        }
    }

    private static IHost CreateHost(GalleryPumpObserver observer)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddGalleryCommunicationSimulation();
        builder.Services.AddSingleton<IDfuiCommunicationObservabilityBridge>(observer);
        builder.Services.AddSingleton<ILogger<GalleryCommunicationSimulationPump>>(observer);
        return builder.Build();
    }
}
