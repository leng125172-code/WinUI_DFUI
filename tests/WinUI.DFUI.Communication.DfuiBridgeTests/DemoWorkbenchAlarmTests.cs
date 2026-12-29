// ============================================================================
// 文件名称 / File Name   : DemoWorkbenchAlarmTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 复核工作台告警、设备页计数、通知及停止顺序。
//                          Check shell alarms, page counters, notifications and shutdown ordering.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 复核工作台告警、设备页计数、通知及停止顺序。
//                          Check shell alarms, page counters, notifications and shutdown ordering.
// 关键约束 / Constraints : 使用托管模拟器和内存服务，禁止访问现场设备。
//                          Use the managed simulator and in-memory services only. No field devices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Notifications;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 验证工作台存活期间可多次创建和释放模拟 Host，不丢弃其他告警。
/// <para>Exercise repeated child Hosts while the workbench keeps its unrelated alarms.</para>
/// </summary>
[TestClass]
public sealed class DemoWorkbenchAlarmTests
{
    private const string Other = "demo.communication.other";
    private static readonly DemoCommunicationAlarmCatalog Catalog = new(key => "test-" + key);

    private static ServiceProvider Shell(int capacity = 12)
    {
        var services = new ServiceCollection();
        services.AddDfuiNotifications();
        services.AddDfuiAlarms(options =>
        {
            options.Capacity = capacity;
            foreach (var definition in Catalog.Definitions) options.Definitions.Add(definition);
            options.Definitions.Add(new(Other, "Another signal", "Other"));
        });
        return services.BuildServiceProvider();
    }

    /// <summary>
    /// 子宿主重新计数后仍可报警。拒绝乱序、跨来源和前一轮迟到的更新。
    /// <para>Accept a fresh Host counter while rejecting reordered, unrelated and retired updates.</para>
    /// </summary>
    [TestMethod]
    public void NewHostCanRaiseAfterAcknowledgementAndTheOldHostStaysFenced()
    {
        using var shell = Shell();
        var alarms = shell.GetRequiredService<IDfuiAlarmService>();
        long revision = 0;
        var old = new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision);
        string key = Catalog["device.offline"].Key;
        Assert.AreEqual(5, Catalog.Definitions.Count());
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, alarms.SetActive(Other, true, 0));
        Guid unrelated = alarms.Read().Entries.Single().Id;
        Assert.AreEqual(DfuiAlarmUpdateStatus.UnknownKey, old.SetActive(Other, false, 1));
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.NotFound, old.Acknowledge(unrelated, "operator"));
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, old.SetActive(key, true, 93));
        Assert.AreEqual(DfuiAlarmUpdateStatus.Stale, old.SetActive(key, false, 93));
        Assert.AreEqual(DfuiAlarmUpdateStatus.Stale, old.SetActive(key, false, 89));
        Assert.AreEqual(1, Catalog.ActiveCount(alarms.Read()));
        Guid id = alarms.Read().Entries.Single(item => item.Definition.Key == key).Id;
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.Acknowledged, alarms.Acknowledge(id, "operator"));
        Assert.ThrowsExactly<InvalidOperationException>(old.EndSimulation);
        old.BeginStop();
        Assert.AreEqual(1, Catalog.ActiveCount(alarms.Read()));
        old.EndSimulation();
        old.EndSimulation();
        Assert.AreEqual(0, Catalog.ActiveCount(alarms.Read()));
        var next = new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision);
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, next.SetActive(key, true, 0));
        Assert.AreEqual(DfuiAlarmUpdateStatus.Stale, old.SetActive(key, false, 1000));
        Assert.AreEqual(3L, revision);
        var entries = alarms.Read().Entries;
        Assert.IsTrue(entries.Single(item => item.Id == id).IsClosed);
        Assert.IsFalse(entries.Single(item => item.Id == unrelated).IsAcknowledged);
        Assert.IsTrue(entries.Single(item => item.Id == unrelated).IsActive);
        Assert.AreEqual(1, Catalog.ActiveCount(alarms.Read()));
    }

    /// <summary>
    /// 同一信号在下一轮再次发生时，新的子宿主无权确认上一轮的历史记录。
    /// <para>A repeated signal does not give the next Host ownership of a past occurrence.</para>
    /// </summary>
    [TestMethod]
    public void OldUnacknowledgedOccurrenceRemainsUnderShellControl()
    {
        using var shell = Shell();
        var alarms = shell.GetRequiredService<IDfuiAlarmService>();
        long revision = 0;
        var old = new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision);
        var current = new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision);
        string key = Catalog["device.timeout"].Key;
        old.SetActive(key, true, 7);
        Guid previous = alarms.Read().Entries.Single().Id;
        old.BeginStop();
        old.EndSimulation();
        current.SetActive(key, true, 1);
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.NotFound, current.Acknowledge(previous, "operator"));
        Assert.IsFalse(alarms.Read().Entries.Single(row => row.Id == previous).IsAcknowledged);
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.Acknowledged, alarms.Acknowledge(previous, "operator"));
        Assert.AreEqual(1, current.ActiveCount);
        Assert.IsFalse(alarms.Read().Entries.Single(row => row.IsActive).IsAcknowledged);
    }

    /// <summary>
    /// 工作台已满时保留拒绝状态。清出已结束且已确认的记录后，允许重试上一修订。
    /// <para>Propagate capacity rejection. Allow a retry after a closed record can be evicted.</para>
    /// </summary>
    [TestMethod]
    public void CapacityRejectionDoesNotConsumeTheChildRevision()
    {
        using var shell = Shell(capacity: 1);
        var alarms = shell.GetRequiredService<IDfuiAlarmService>();
        long revision = 0;
        var relay = new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision);
        string key = Catalog["device.timeout"].Key;
        alarms.SetActive(Other, true, 1);
        Assert.AreEqual(DfuiAlarmUpdateStatus.CapacityExceeded, relay.SetActive(key, true, 1));
        alarms.Acknowledge(alarms.Read().Entries.Single().Id, "operator");
        alarms.SetActive(Other, false, 2);
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, relay.SetActive(key, true, 1));
        Assert.AreEqual(1, Catalog.ActiveCount(alarms.Read()));
    }

    /// <summary>
    /// 用模拟点质量变化检查桥接器是否把告警和本地化通知送至同一个窗口。
    /// <para>Send quality changes through the bridge to the shell and its active notification window.</para>
    /// </summary>
    /// <returns>等候投递与有序停机。 / Wait for delivery and orderly shutdown.</returns>
    [TestMethod]
    public async Task QualityTransitionsReachTheShellWithoutDeviceTextOrRepeatMessages()
    {
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = limit.Token;
        await using var shell = Shell();
        var workers = shell.GetServices<IHostedService>().ToArray();
        foreach (var worker in workers) await worker.StartAsync(token);
        try
        {
            var alarms = shell.GetRequiredService<IDfuiAlarmService>();
            var notifications = shell.GetRequiredService<IDfuiNotificationService>();
            using var window = notifications.AttachWindow("main", new GalleryRecordingDispatcher { Inline = true });
            window.SetActive(true);
            var services = new ServiceCollection();
            long revision = 0;
            services.AddSingleton<IDfuiAlarmService>(new DemoCommunicationAlarmRelay(Catalog, alarms, () => ++revision));
            services.AddSingleton<IDfuiNotificationService>(new DemoCommunicationNotifications(notifications, key => "test-" + key));
            services.AddDfuiCommunicationObservability(options =>
            {
                options.QualityDebounceObservations = 1;
                options.Points.Add(new("sim", "sensor", CommunicationValueKind.Float64, null,
                    [new(CommunicationQuality.Bad, Catalog["temperature.bad"])]));
            });
            await using var child = services.BuildServiceProvider();
            var bridge = child.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
            var session = new CommunicationSessionId("sim", 1, Guid.NewGuid());
            var start = DateTimeOffset.UtcNow;
            void Supply(int sequence, CommunicationQuality quality) =>
                bridge.ApplySamples(new(session, [new CommunicationSample(session, "sensor", sequence, quality,
                    quality == CommunicationQuality.Good ? CommunicationValue.FromFloat64(21.5) : null, start.AddMilliseconds(sequence))]));
            Supply(1, CommunicationQuality.Bad);
            Supply(2, CommunicationQuality.Bad);
            Assert.AreEqual(1, Catalog.ActiveCount(alarms.Read()));
            Assert.AreEqual("test-CommunicationAlarmBad", alarms.Read().Entries.Single().Definition.Title);
            Supply(3, CommunicationQuality.Good);
            while (bridge.GetSnapshot().NotificationsAccepted < 2) await Task.Delay(15, token);
            Assert.AreEqual(0, Catalog.ActiveCount(alarms.Read()));
            var notices = notifications.GetSnapshots("main");
            Assert.AreEqual(2, notices.Count);
            Assert.AreEqual("test-CommunicationAlarmRaised", notices.Single(row => row.Severity == DfuiNotificationSeverity.Error).Title);
            Assert.AreEqual("test-CommunicationAlarmClearedDetails", notices.Single(row => row.Severity == DfuiNotificationSeverity.Success).Message);
            Assert.AreEqual(2L, bridge.GetSnapshot().AlarmApplied);
        }
        finally
        {
            foreach (var worker in workers.Reverse()) await worker.StopAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// 在同一连接服务上重建子宿主。两代从相同本地修订起步，工作台必须记录两次独立发生。
    /// <para>Rebuild the child through the connection service. Equal local revisions must yield separate occurrences.</para>
    /// </summary>
    /// <returns>等候两次连接和资源释放。 / Await both connections and resource release.</returns>
    [TestMethod]
    public async Task ReconnectRestartsLocalRevisionAndFencesTheDrainedHost()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var token = deadline.Token;
        await using var shell = Shell();
        var alarms = shell.GetRequiredService<IDfuiAlarmService>();
        var relays = new List<DemoCommunicationAlarmRelay>();
        await using var service = new DemoCommunicationConnectionService(NullLogger<DemoCommunicationConnectionService>.Instance,
            services => services.AddSingleton<IHostedService>(provider =>
            {
                relays.Add(provider.GetRequiredService<DemoCommunicationAlarmRelay>());
                var observer = new DemoStopObserver();
                observer.Release.TrySetResult();
                return observer;
            }))
        {
            AlarmCatalog = Catalog,
            WorkbenchAlarms = alarms
        };
        await service.ConnectAsync(token);
        while (!service.Snapshot.Connected) await Task.Delay(15, token);
        string key = Catalog["temperature.stale"].Key;
        var first = relays.Single();
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, first.SetActive(key, true, 1));
        Guid earlier = alarms.Read().Entries.Single(row => row.Definition.Key == key).Id;
        await service.ReconnectAsync(token);
        while (!service.Snapshot.Connected) await Task.Delay(15, token);
        Assert.AreEqual(2, service.Snapshot.Generation);
        Assert.AreEqual(2, relays.Count);
        Assert.AreNotSame(first, relays[1]);
        Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, relays[1].SetActive(key, true, 1));
        Assert.AreEqual(DfuiAlarmUpdateStatus.Stale, first.SetActive(key, false, 2));
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.NotFound, relays[1].Acknowledge(earlier, "operator"));
        var history = alarms.Read().Entries.Where(row => row.Definition.Key == key).ToArray();
        Assert.AreEqual(2, history.Length);
        Assert.IsFalse(history.Single(row => row.Id == earlier).IsActive);
        Assert.IsFalse(history.Single(row => row.Id == earlier).IsAcknowledged);
        Assert.IsTrue(history.Single(row => row.Id != earlier).IsActive);
        await service.DisconnectAsync(token);
        Assert.AreEqual(0, Catalog.ActiveCount(alarms.Read()));
        Assert.AreEqual(DfuiAlarmAcknowledgeStatus.Acknowledged, alarms.Acknowledge(earlier, "operator"));
    }

    /// <summary>
    /// 模拟设备停机时先阻止迟到告警。释放失败保留原活动条件及失败提示。
    /// <para>Fence late callbacks at shutdown. Keep the active condition and failure status if disposal fails.</para>
    /// </summary>
    /// <param name="failDisposal">要求测试服务在释放时抛出异常。 / Cause the test service to throw during disposal.</param>
    /// <returns>等候停止与资源检查。 / Wait for shutdown and resource checks.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RealPumpCountsOnlySimulatorAlarmsAndClearsOnlyAfterConfirmedStop(bool failDisposal)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var token = deadline.Token;
        await using var shell = Shell();
        var alarms = shell.GetRequiredService<IDfuiAlarmService>();
        alarms.SetActive(Other, true, 1);
        var observer = new DemoStopObserver(failDisposal);
        DemoCommunicationAlarmRelay? relay = null;
        var service = new DemoCommunicationConnectionService(NullLogger<DemoCommunicationConnectionService>.Instance,
            services => services.AddSingleton<IHostedService>(provider =>
            {
                relay = provider.GetRequiredService<DemoCommunicationAlarmRelay>();
                Assert.AreSame(relay, provider.GetRequiredService<IDfuiAlarmService>());
                Assert.IsInstanceOfType<DemoCommunicationNotifications>(provider.GetRequiredService<IDfuiNotificationService>());
                return observer;
            }))
        {
            AlarmCatalog = Catalog,
            WorkbenchAlarms = alarms,
            WorkbenchNotifications = new DemoCommunicationNotifications(shell.GetRequiredService<IDfuiNotificationService>(), key => key)
        };
        try
        {
            await service.ConnectAsync(token);
            while (!service.Snapshot.Connected) await Task.Delay(20, token);
            Assert.IsNotNull(relay);
            Assert.AreEqual(0, service.Snapshot.ActiveAlarms);
            string key = Catalog["temperature.bad"].Key;
            Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, relay.SetActive(key, true, 100));
            while (service.Snapshot.ActiveAlarms != 1) await Task.Delay(20, token);
            // 在两次泵刷新之间增加第二个条件，设备页不能继续使用旧的活动数。
            // Add one more condition between refreshes. The retiring page must not reuse a stale count.
            Assert.AreEqual(DfuiAlarmUpdateStatus.Applied, relay.SetActive(Catalog["device.timeout"].Key, true, 150));
            var diagnostics = new DemoCommunicationDiagnosticsSource(service);
            Task stop = service.DisconnectAsync(token);
            Assert.IsTrue(service.Snapshot.Transitioning);
            Assert.AreEqual(DfuiAlarmUpdateStatus.Stale, relay.SetActive(key, false, 101));
            Assert.AreEqual(2, service.Snapshot.ActiveAlarms);
            Assert.AreEqual(2, (await diagnostics.CaptureAsync(token)).GetProperty("activeAlarms").GetInt32());
            await observer.Stopping.Task.WaitAsync(token);
            Assert.AreEqual(2, Catalog.ActiveCount(alarms.Read()));
            observer.Release.TrySetResult();
            if (failDisposal)
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => stop);
            else
                await stop;
            Assert.AreEqual(failDisposal, service.Snapshot.CleanupFailed);
            int remaining = failDisposal ? 2 : 0;
            Assert.AreEqual(remaining, Catalog.ActiveCount(alarms.Read()));
            Assert.AreEqual(remaining, service.Snapshot.ActiveAlarms);
            Assert.AreEqual(remaining, (await diagnostics.CaptureAsync(token)).GetProperty("activeAlarms").GetInt32());
            Assert.IsTrue(alarms.Read().Entries.Single(row => row.Definition.Key == Other).IsActive);
            Assert.IsFalse(alarms.Read().Entries.Single(row => row.Definition.Key == key).IsAcknowledged);
        }
        finally
        {
            observer.Release.TrySetResult();
            if (failDisposal && service.Snapshot.CleanupFailed)
                await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.DisposeAsync().AsTask());
            else
                await service.DisposeAsync();
        }
    }
}
