// ============================================================================
// 文件名称 / File Name   : GalleryRecoveryTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
// 功能说明 / Description : 验证模拟设备断线后读数和界面状态的来源。
//                          Verify recovery evidence after simulated disconnects.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 排除旧连接的温度并验证连续两次自动重连。
//                          Reject prior temperatures and exercise two consecutive reconnects.
// 关键约束 / Constraints : 每次测试使用独立的内存模拟器和宿主。
//                          Use a separate in-memory simulator and Host per test.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Gallery.Communication;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 验证当前会话有效温度是恢复采集的必要条件。
/// <para>Verify that resumed sampling requires a valid temperature from the current session.</para>
/// </summary>
[TestClass]
public sealed class GalleryRecoveryTests
{
    private const string Device = GalleryCommunicationSimulation.DeviceId;
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 0, 0, 0, TimeSpan.Zero);
    private static readonly DfuiCommunicationObservabilitySnapshot Online = new(
        2, 4, 0, 0, 2, 0, 0, 0, 2, 0, 0, 2, 0, 4, 0, CommunicationSupervisorState.Running, 1, 0, 0);

    /// <summary>
    /// 使用实际内存模拟器断线两次。页面重新取得宿主服务后必须等待新会话的有效温度。
    /// <para>Disconnect the in-memory simulator twice and reacquire page services before checking fresh readings.</para>
    /// </summary>
    /// <returns>等待模拟器完成两轮断线、重连和停止。 / Wait for two simulated reconnects and shutdown.</returns>
    [TestMethod]
    public async Task RepeatedDisconnectsRequireNewSessionsAndActualReadings()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddGalleryCommunicationSimulation();
        using var host = builder.Build();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var services = host.Services;
        var supervisor = services.GetRequiredService<CommunicationSupervisor>();
        var catalog = services.GetRequiredService<SimulatorCatalog>();
        var bridge = services.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var trends = services.GetRequiredService<IDfuiTrendStore>();

        (string Message, double? Temperature, bool DisconnectRequested) Read(bool request = false)
        {
            var latest = trends.ReadRecent(GalleryCommunicationSimulation.TemperatureTrend, TimeSpan.FromMinutes(1))
                .Points.LastOrDefault();
            return services.GetRequiredService<GallerySimulationReadings>().Read(supervisor.GetSnapshot(),
                catalog.GetSnapshot(Device), bridge.GetSnapshot(), latest?.Timestamp, latest?.Value,
                DateTimeOffset.UtcNow, request);
        }

        async Task WaitForAsync(string key)
        {
            while (Read().Message != key) await Task.Delay(20, timeout.Token);
        }

        await host.StartAsync(timeout.Token);
        try
        {
            await WaitForAsync("CommunicationSimulationReady");
            for (int i = 0; i < 2; i++)
            {
                var previous = catalog.GetSnapshot(Device).ActiveSession!;
                var request = Read(true);
                Assert.IsTrue(request.DisconnectRequested);
                Assert.IsNull(request.Temperature);
                Assert.IsFalse(Read(true).DisconnectRequested);
                catalog.Disconnect(Device);
                await WaitForAsync("CommunicationSimulationRetrying");
                Assert.IsNull(Read().Temperature);
                Assert.IsFalse(Read(true).DisconnectRequested);
                await WaitForAsync("CommunicationSimulationRecovered");
                Assert.IsNotNull(Read().Temperature);
                Assert.IsGreaterThan(previous.Generation, catalog.GetSnapshot(Device).ActiveSession!.Generation);
            }
        }
        finally
        {
            await host.StopAsync(TimeSpan.FromSeconds(5));
        }
    }

    /// <summary>
    /// 累计次数、旧会话读数、趋势缺口和过期数据不能作为重连证据。
    /// <para>Reject accumulated reads, prior sessions, trend gaps and expired samples as recovery evidence.</para>
    /// </summary>
    [TestMethod]
    public void OldOrInvalidReadingsCannotConfirmRecovery()
    {
        var readings = new GallerySimulationReadings();
        var first = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var next = new CommunicationSessionId(Device, 2, Guid.NewGuid());
        var snapshot = Supervisor(next);
        var simulation = Simulator(next);
        readings.RecordSupervisor(Supervisor(first));
        readings.RecordSample(Temperature(first, 1, Now.AddMilliseconds(-500)));
        readings.RecordSupervisor(snapshot);
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now.AddMilliseconds(-500), 22, Now).Temperature);
        readings.RecordSample(Temperature(next, 1, Now));
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now, null, Now).Temperature);
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now, 23, Now).Temperature);
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now.AddMilliseconds(-500), 22, Now).Temperature);
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now, 22, Now.AddSeconds(3)).Temperature);
        Assert.IsNull(readings.Read(snapshot, simulation, Online with { OnlineDevices = 0 }, Now, 22, Now).Temperature);
        Assert.IsNull(readings.Read(snapshot, Simulator(first), Online, Now, 22, Now).Temperature);
        readings.RecordSupervisor(Supervisor(first));
        readings.RecordSample(Temperature(first, 900, Now.AddMilliseconds(50)));
        readings.RecordSample(Temperature(new(Device, 2, Guid.NewGuid()), 900, Now.AddMilliseconds(100)));
        Assert.AreEqual(22d, readings.Read(snapshot, simulation, Online, Now, 22, Now).Temperature);
        readings.RecordSample(new(next, GalleryCommunicationSimulation.TemperaturePoint, 2, CommunicationQuality.Bad,
            null, Now.AddMilliseconds(200)));
        Assert.IsNull(readings.Read(snapshot, simulation, Online, Now, 22, Now.AddMilliseconds(250)).Temperature);
    }

    /// <summary>
    /// 停机、重试耗尽和采集任务异常须覆盖断线请求，不再显示等待重连。
    /// <para>Stop, retry exhaustion and pump failure supersede an outstanding disconnect request.</para>
    /// </summary>
    [TestMethod]
    public void TerminalStatesSupersedeThePendingRequest()
    {
        var readings = new GallerySimulationReadings();
        var session = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var current = Supervisor(session);
        var simulation = Simulator(session);
        readings.RecordSupervisor(current);
        readings.RecordSample(Temperature(session, 1, Now));
        Assert.IsTrue(readings.Read(current, simulation, Online, Now, 22, Now, true).DisconnectRequested);
        Assert.AreEqual("CommunicationDisconnectRequested", readings.Read(current, simulation, Online, Now, 22, Now).Message);
        Assert.AreEqual("CommunicationSimulationOffline", readings.Read(
            current with { State = CommunicationSupervisorState.Stopped }, simulation, Online, Now, 22, Now).Message);
        Assert.AreEqual("CommunicationRecoveryFailed", readings.Read(
            current with { Failures = [CommunicationSupervisorFailure.ReconnectExhausted] }, simulation, Online, Now, 22, Now).Message);
        readings.RecordFailure();
        Assert.AreEqual("CommunicationRecoveryFailed", readings.Read(current, simulation, Online, Now, 22, Now).Message);
    }

    private static CommunicationSample Temperature(CommunicationSessionId session, long sequence, DateTimeOffset time) =>
        new(session, GalleryCommunicationSimulation.TemperaturePoint, sequence, CommunicationQuality.Good,
            CommunicationValue.FromFloat64(22), time);

    private static SimulatorDeviceSnapshot Simulator(CommunicationSessionId session) =>
        new(Device, session, session.Generation, 267, 0, 267, 0, 0, 0);

    private static CommunicationSupervisorSnapshot Supervisor(CommunicationSessionId session)
    {
        var owner = new CommunicationSessionSnapshot(session, CommunicationSessionState.Online, false, true,
            0, 0, 1, 1, 0, 0, 0, [], 0);
        var device = new CommunicationManagedSessionSnapshot(Device, session, true, true, false, owner)
        {
            State = CommunicationManagedSessionState.Online,
            RetriesUsed = (int)session.Generation - 1,
            Polling = new(true, false, false, 1, 1, 2)
        };
        return new(CommunicationSupervisorState.Running, 0, 1, [device], []);
    }
}
