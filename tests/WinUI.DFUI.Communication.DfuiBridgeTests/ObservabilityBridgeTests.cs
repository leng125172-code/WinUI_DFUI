// ============================================================================
// 文件名称 / File Name   : ObservabilityBridgeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 核对通知阻塞时的停机与取消 / Check shutdown and cancellation during a blocked notification
//                          2026-12-29 Codex 以错误和拥塞样本核对诊断脱敏 / Test redaction with faulted and backlogged sessions
// 功能说明 / Description : 验证 ObservabilityBridge 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ObservabilityBridge.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 通过独立用例核对通讯健康状态与告警。
//                          Checks communication health and alarms using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 验证 ObservabilityBridge 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ObservabilityBridge.</para>
/// </summary>
[TestClass]
public sealed class ObservabilityBridgeTests
{
    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>snapshot.AlarmApplied</c>，期望结果为 <c>2L</c>。
    /// <para>Checks that Quality Debounce Writes Trend Gaps And Recovers Alarm by comparing <c>snapshot.AlarmApplied</c> with <c>2L</c>.</para>
    /// </summary>
    [TestMethod]
    public void QualityDebounceWritesTrendGapsAndRecoversAlarm()
    {
        using var provider = CreateProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var trends = provider.GetRequiredService<IDfuiTrendStore>();
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var start = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);

        bridge.ApplySamples(Batch(session, Sample(session, 1, start, CommunicationQuality.Good, CommunicationValue.FromDecimal(12.5m))));
        bridge.ApplySamples(Batch(session, Sample(session, 2, start.AddSeconds(1), CommunicationQuality.Bad, null)));
        Assert.AreEqual(0, alarms.Read().Entries.Count);
        bridge.ApplySamples(Batch(session, Sample(session, 3, start.AddSeconds(2), CommunicationQuality.Bad, null)));

        var active = alarms.Read().Entries.Single();
        Assert.IsTrue(active.IsActive);
        var trend = trends.Read("temperature.trend", start.AddSeconds(-1), start.AddSeconds(3));
        Assert.AreEqual(3, trend.Points.Count);
        Assert.AreEqual(12.5, trend.Points[0].Value);
        Assert.IsNull(trend.Points[1].Value);
        Assert.IsNull(trend.Points[2].Value);

        bridge.ApplySamples(Batch(session, Sample(session, 4, start.AddSeconds(3), CommunicationQuality.Good, CommunicationValue.FromDecimal(13m))));
        bridge.ApplySamples(Batch(session, Sample(session, 5, start.AddSeconds(4), CommunicationQuality.Good, CommunicationValue.FromDecimal(13.5m))));
        Assert.IsFalse(alarms.Read().Entries.Single().IsActive);

        var snapshot = bridge.GetSnapshot();
        Assert.AreEqual(5L, snapshot.SamplesObserved);
        Assert.AreEqual(2L, snapshot.TrendGaps);
        Assert.AreEqual(2L, snapshot.AlarmApplied);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>bridge.GetSnapshot().InvalidSamples</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Wrong Good Type Becomes Gap Without Fabricating Bad Quality Evidence by comparing <c>bridge.GetSnapshot().InvalidSamples</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod]
    public void WrongGoodTypeBecomesGapWithoutFabricatingBadQualityEvidence()
    {
        using var provider = CreateProvider(qualityDebounce: 1);
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var trends = provider.GetRequiredService<IDfuiTrendStore>();
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;

        bridge.ApplySamples(Batch(session, Sample(session, 1, now, CommunicationQuality.Good, CommunicationValue.FromText("not-a-number"))));

        Assert.AreEqual(0, alarms.Read().Entries.Count);
        Assert.IsNull(trends.Read("temperature.trend", now.AddSeconds(-1), now.AddSeconds(1)).Points.Single().Value);
        Assert.AreEqual(1L, bridge.GetSnapshot().InvalidSamples);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>bridge.GetSnapshot().SamplesIgnored</c>，期望结果为 <c>3L</c>。
    /// <para>Checks that Stale And Ambiguous Session Samples Cannot Change Alarm State by comparing <c>bridge.GetSnapshot().SamplesIgnored</c> with <c>3L</c>.</para>
    /// </summary>
    [TestMethod]
    public void StaleAndAmbiguousSessionSamplesCannotChangeAlarmState()
    {
        using var provider = CreateProvider(qualityDebounce: 1);
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var first = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var ambiguous = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var next = new CommunicationSessionId("device-a", 2, Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;

        bridge.ApplySamples(Batch(first, Sample(first, 2, now, CommunicationQuality.Good, CommunicationValue.FromDecimal(1m))));
        bridge.ApplySamples(Batch(first, Sample(first, 1, now.AddSeconds(1), CommunicationQuality.Bad, null)));
        bridge.ApplySamples(Batch(first, Sample(first, 3, now.AddSeconds(-1), CommunicationQuality.Bad, null)));
        bridge.ApplySamples(Batch(ambiguous, Sample(ambiguous, 4, now.AddSeconds(2), CommunicationQuality.Bad, null)));
        Assert.AreEqual(0, alarms.Read().Entries.Count);

        bridge.ApplySamples(Batch(next, Sample(next, 0, now.AddSeconds(3), CommunicationQuality.Bad, null)));
        Assert.IsTrue(alarms.Read().Entries.Single().IsActive);
        Assert.AreEqual(3L, bridge.GetSnapshot().SamplesIgnored);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>bridge.GetSnapshot().SamplesIgnored</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Device Session Fence Rejects Obsolete Samples Across Points by comparing <c>bridge.GetSnapshot().SamplesIgnored</c> with <c>1L</c>.</para>
    /// </summary>
    [TestMethod]
    public void DeviceSessionFenceRejectsObsoleteSamplesAcrossPoints()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.Points.Add(new("device-a", "temperature.raw", CommunicationValueKind.Decimal));
            options.Points.Add(new("device-a", "pressure.raw", CommunicationValueKind.Decimal, null,
                [new(CommunicationQuality.Bad, new DfuiAlarmDefinition("pressure.bad", "Pressure quality", "device-a"))]));
        });
        using var provider = services.BuildServiceProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var current = new CommunicationSessionId("device-a", 2, Guid.NewGuid());
        var obsolete = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;

        bridge.ApplySamples(new CommunicationSampleBatch(current,
            [new(current, "temperature.raw", 1, CommunicationQuality.Good, CommunicationValue.FromDecimal(1m), now)]));
        bridge.ApplySamples(new CommunicationSampleBatch(obsolete,
            [new(obsolete, "pressure.raw", 1, CommunicationQuality.Bad, null, now.AddSeconds(1))]));

        Assert.AreEqual(0, alarms.Read().Entries.Count);
        Assert.AreEqual(1L, bridge.GetSnapshot().SamplesIgnored);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>snapshot.TimedOutDevices</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Availability And Timeout Alarms Are Separate And Debounced by comparing <c>snapshot.TimedOutDevices</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void AvailabilityAndTimeoutAlarmsAreSeparateAndDebounced()
    {
        using var provider = CreateProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var connectionId = Guid.NewGuid();

        bridge.ApplySupervisorSnapshot(1, Supervisor(CommunicationManagedSessionState.Online, connectionId: connectionId));
        bridge.ApplySupervisorSnapshot(2, Supervisor(CommunicationManagedSessionState.Online, connectionId: connectionId));
        Assert.AreEqual(0, alarms.Read().Entries.Count);

        bridge.ApplySupervisorSnapshot(3, Supervisor(CommunicationManagedSessionState.Faulted, timeout: true, connectionId: connectionId));
        bridge.ApplySupervisorSnapshot(4, Supervisor(CommunicationManagedSessionState.Faulted, timeout: true, connectionId: connectionId));
        var active = alarms.Read().Entries.Where(item => item.IsActive).Select(item => item.Definition.Key).Order().ToArray();
        CollectionAssert.AreEqual(new[] { "device.offline", "device.timeout" }, active);

        bridge.ApplySupervisorSnapshot(5, Supervisor(CommunicationManagedSessionState.Online, connectionId: connectionId));
        bridge.ApplySupervisorSnapshot(6, Supervisor(CommunicationManagedSessionState.Online, connectionId: connectionId));
        Assert.IsTrue(alarms.Read().Entries.All(item => !item.IsActive));
        var snapshot = bridge.GetSnapshot();
        Assert.AreEqual(1, snapshot.OnlineDevices);
        Assert.AreEqual(0, snapshot.OfflineDevices);
        Assert.AreEqual(0, snapshot.TimedOutDevices);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>alarms.Read().Entries.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Incomplete And Stale Supervisor Snapshots Cannot Regress State by comparing <c>alarms.Read().Entries.Count</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void IncompleteAndStaleSupervisorSnapshotsCannotRegressState()
    {
        using var provider = CreateProvider(qualityDebounce: 1);
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var incomplete = new CommunicationSupervisorSnapshot(CommunicationSupervisorState.Faulted, 0, 0,
            Array.Empty<CommunicationManagedSessionSnapshot>(), Array.Empty<CommunicationSupervisorFailure>());

        bridge.ApplySupervisorSnapshot(2, incomplete);
        bridge.ApplySupervisorSnapshot(1, Supervisor(CommunicationManagedSessionState.Faulted, timeout: true));
        var malformedDevice = new CommunicationManagedSessionSnapshot("device-a",
            new CommunicationSessionId("device-a", 2, Guid.NewGuid()), true, true, false, null)
        {
            State = (CommunicationManagedSessionState)999,
            LastFaults = null!,
            Requirement = CommunicationDeviceRequirement.Required
        };
        bridge.ApplySupervisorSnapshot(3, new(CommunicationSupervisorState.Running, 0, 1, [malformedDevice],
            Array.Empty<CommunicationSupervisorFailure>()));
        var nullFaultsDevice = malformedDevice with
        {
            State = CommunicationManagedSessionState.Faulted,
            LastFaults = null!
        };
        bridge.ApplySupervisorSnapshot(4, new(CommunicationSupervisorState.Running, 0, 1, [nullFaultsDevice],
            Array.Empty<CommunicationSupervisorFailure>()));

        var rejected = bridge.GetSnapshot();
        Assert.AreEqual(0L, rejected.SupervisorSnapshots);
        Assert.AreEqual(4L, rejected.SupervisorSnapshotsRejected);
        Assert.AreEqual(CommunicationSupervisorState.Created, rejected.SupervisorState);
        Assert.AreEqual(0, alarms.Read().Entries.Count);

        bridge.ApplySupervisorSnapshot(5, Supervisor(CommunicationManagedSessionState.Online, generation: 2));
        var obsolete = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        bridge.ApplySamples(Batch(obsolete, Sample(obsolete, 1, DateTimeOffset.UtcNow, CommunicationQuality.Bad, null)));
        Assert.AreEqual(1L, bridge.GetSnapshot().SupervisorSnapshots);
        Assert.AreEqual(1L, bridge.GetSnapshot().SamplesIgnored);
        Assert.AreEqual(0, alarms.Read().Entries.Count);
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>alarms.Read().Entries.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Supervisor Snapshot With Unconfigured Device Cannot Change Bound Device State by comparing <c>alarms.Read().Entries.Count</c> with <c>0</c>.</para>
    /// </summary>
    [TestMethod]
    public void SupervisorSnapshotWithUnconfiguredDeviceCannotChangeBoundDeviceState()
    {
        using var provider = CreateProvider(qualityDebounce: 1);
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var alarms = provider.GetRequiredService<IDfuiAlarmService>();
        var first = Supervisor(CommunicationManagedSessionState.Online);
        bridge.ApplySupervisorSnapshot(1, first);

        var extraSession = new CommunicationSessionId("device-b", 1, Guid.NewGuid());
        var extraDevice = new CommunicationManagedSessionSnapshot("device-b", extraSession, true, true, false, null)
        {
            State = CommunicationManagedSessionState.Faulted,
            LastFaults = Array.Empty<CommunicationSessionFault>(),
            Requirement = CommunicationDeviceRequirement.Required
        };
        var changed = Supervisor(CommunicationManagedSessionState.Faulted);
        bridge.ApplySupervisorSnapshot(2, changed with { Devices = [.. changed.Devices, extraDevice] });

        var result = bridge.GetSnapshot();
        Assert.AreEqual(1L, result.SupervisorSnapshots);
        Assert.AreEqual(1L, result.SupervisorSnapshotsRejected);
        Assert.AreEqual(1, result.OnlineDevices);
        Assert.AreEqual(0, result.OfflineDevices);
        Assert.AreEqual(0, alarms.Read().Entries.Count);
    }

    /// <summary>
    /// 验证 ObservabilityBridgeTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Alarm Keys Must Be Exclusive To The Bridge by requiring InvalidOperationException.</para>
    /// </summary>
    [TestMethod]
    public void AlarmKeysMustBeExclusiveToTheBridge()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDfuiAlarms(options =>
            options.Definitions.Add(new DfuiAlarmDefinition("temperature.bad", "Bad temperature quality", "device-a")));
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.Points.Add(new("device-a", "temperature.raw", CommunicationValueKind.Decimal,
                new DfuiTrendDefinition("temperature.trend", "Temperature", "°C"),
                [new(CommunicationQuality.Bad, new DfuiAlarmDefinition("temperature.bad", "Bad temperature quality", "device-a"))]));
        });
        using var provider = services.BuildServiceProvider();

        Assert.ThrowsExactly<InvalidOperationException>(() => provider.GetRequiredService<IDfuiAlarmService>());
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>bridge.GetSnapshot().NotificationsAccepted</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Alarm Transitions Reach The Existing Notification Service by comparing <c>bridge.GetSnapshot().NotificationsAccepted</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AlarmTransitionsReachTheExistingNotificationService()
    {
        await using var provider = CreateProvider(qualityDebounce: 1);
        var hosted = provider.GetServices<IHostedService>().ToArray();
        foreach (var service in hosted) await service.StartAsync(CancellationToken.None);
        try
        {
            var notifications = provider.GetRequiredService<IDfuiNotificationService>();
            using var window = notifications.AttachWindow("main", new ImmediateDispatcher());
            window.SetActive(true);
            var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
            var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());

            bridge.ApplySamples(Batch(session, Sample(session, 1, DateTimeOffset.UtcNow,
                CommunicationQuality.Bad, null)));

            await WaitUntilAsync(() => notifications.GetSnapshots("main").Count == 1);
            var notification = notifications.GetSnapshots("main").Single();
            Assert.AreEqual("Communication alarm", notification.Title);
            Assert.AreEqual("A communication condition requires attention.", notification.Message);
            Assert.AreEqual(DfuiNotificationSeverity.Error, notification.Severity);
            Assert.IsFalse(notification.Title.Contains("temperature", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(notification.Message.Contains("device-a", StringComparison.Ordinal));
            Assert.AreEqual(1L, bridge.GetSnapshot().NotificationsAccepted);
        }
        finally
        {
            foreach (var service in hosted.Reverse()) await service.StopAsync(CancellationToken.None);
        }
    }

    /// <summary>
    /// 在 ObservabilityBridge 场景下核对 <c>bridge.GetSnapshot().NotificationsRejected</c>，期望结果为 <c>1L</c>。
    /// <para>Checks that Blocking Notification Service Cannot Block Or Grow The Ingestion Queue by comparing <c>bridge.GetSnapshot().NotificationsRejected</c> with <c>1L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BlockingNotificationServiceCannotBlockOrGrowTheIngestionQueue()
    {
        var blocking = new BlockingNotificationService();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IDfuiNotificationService>(blocking);
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.NotificationQueueCapacity = 1;
            options.Points.Add(new("device-a", "temperature.raw", CommunicationValueKind.Decimal, null,
                [new(CommunicationQuality.Bad, new DfuiAlarmDefinition("temperature.bad", "sensitive-title", "secret@endpoint"))]));
        });
        using var provider = services.BuildServiceProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;

        bridge.ApplySamples(Batch(session, Sample(session, 1, now, CommunicationQuality.Bad, null)));
        Assert.IsTrue(blocking.Started.Wait(TimeSpan.FromSeconds(5)));
        var timer = Stopwatch.StartNew();
        bridge.ApplySamples(Batch(session, Sample(session, 2, now.AddSeconds(1), CommunicationQuality.Good, CommunicationValue.FromDecimal(1m))));
        bridge.ApplySamples(Batch(session, Sample(session, 3, now.AddSeconds(2), CommunicationQuality.Bad, null)));
        timer.Stop();

        Assert.IsTrue(timer.Elapsed < TimeSpan.FromSeconds(1));
        Assert.AreEqual(1L, bridge.GetSnapshot().NotificationsRejected);
        blocking.Release.Set();
        await WaitUntilAsync(() => blocking.Calls >= 2);
    }

    /// <summary>
    /// 验证 ObservabilityBridgeTests 的场景 DiagnosticsExposeOnlyAggregateSanitizedEvidence，核对触发条件和可观察结果。
    /// <para>Checks that diagnostics Expose Only Aggregate Sanitized Evidence.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DiagnosticsExposeOnlyAggregateSanitizedEvidence()
    {
        using var provider = CreateProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var diagnostics = provider.GetServices<IDfuiDiagnosticsSource>().Single(item => item.Name == "communication-bridge");
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        bridge.ApplySamples(Batch(session, Sample(session, 1, DateTimeOffset.UtcNow, CommunicationQuality.Good, CommunicationValue.FromDecimal(1m))));
        bridge.ApplySupervisorSnapshot(1, Supervisor(CommunicationManagedSessionState.Online,
            connectionId: session.ConnectionId));

        var json = (await diagnostics.CaptureAsync()).GetRawText();

        StringAssert.Contains(json, "\"observed\":1");
        StringAssert.Contains(json, "\"online\":1");
        Assert.IsFalse(json.Contains("device-a", StringComparison.Ordinal));
        Assert.IsFalse(json.Contains("temperature.raw", StringComparison.Ordinal));
    }

    /// <summary>
    /// 只导出已接受快照的数值和枚举，拒绝旧世代及无效诊断覆盖。
    /// <para>Only accepted counters and enum values may appear in diagnostics. Reject older generations.</para>
    /// </summary>
    /// <returns>核对桥接导出内容的任务。 / A task verifying the exported bridge record.</returns>
    [TestMethod]
    public async Task DiagnosticsKeepLastAcceptedSessionWithoutIdentifiersOrPayloads()
    {
        using var provider = CreateProvider();
        var bridge = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var source = provider.GetServices<IDfuiDiagnosticsSource>().Single(item => item.Name == "communication-bridge");
        var snapshot = Supervisor(CommunicationManagedSessionState.Backoff, true, 7);
        var device = snapshot.Devices.Single() with
        {
            RetriesUsed = 3,
            Commands = new(true, false, 3, 240, 2, true, 6, 14, 3, 11),
            Publishing = new(true, false, 1, 45, 1, false, 3, 7, 2, 6, 0)
        };
        var devices = new[] { device };
        bridge.ApplySupervisorSnapshot(1, snapshot with { Devices = devices });
        devices[0] = device with { RetriesUsed = 12 };
        bridge.ApplySupervisorSnapshot(2, Supervisor(CommunicationManagedSessionState.Online, generation: 6));
        var data = await source.CaptureAsync();
        var entry = data.GetProperty("sessions")[0];
        Assert.AreEqual(7L, entry.GetProperty("generation").GetInt64());
        Assert.AreEqual(3, entry.GetProperty("retries").GetInt32());
        Assert.AreEqual("ReadTimedOut", entry.GetProperty("lastFailure").GetString());
        Assert.AreEqual("Timeout", entry.GetProperty("failureKind").GetString());
        Assert.AreEqual(2, entry.GetProperty("commandsQueued").GetInt32());
        Assert.AreEqual(3L, entry.GetProperty("commandsRejected").GetInt64());
        Assert.AreEqual(1, entry.GetProperty("publishesQueued").GetInt32());
        Assert.AreEqual(2L, entry.GetProperty("publishesRejected").GetInt64());
        Assert.AreEqual(1L, data.GetProperty("supervisorSnapshots").GetProperty("rejected").GetInt64());
        string json = data.GetRawText();
        Assert.IsFalse(json.Contains("device-a", StringComparison.Ordinal));
        Assert.IsFalse(json.Contains(device.Session.ConnectionId.ToString(), StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(json.Contains("temperature.raw", StringComparison.Ordinal));
    }

    private static ServiceProvider CreateProvider(int qualityDebounce = 2)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = qualityDebounce;
            options.AvailabilityDebounceSnapshots = 2;
            options.Points.Add(new("device-a", "temperature.raw", CommunicationValueKind.Decimal,
                new DfuiTrendDefinition("temperature.trend", "Temperature", "°C"),
                [new(CommunicationQuality.Bad, new DfuiAlarmDefinition("temperature.bad", "Bad temperature quality", "device-a"))]));
            options.Devices.Add(new("device-a",
                new DfuiAlarmDefinition("device.offline", "Device offline", "device-a"),
                new DfuiAlarmDefinition("device.timeout", "Device timeout", "device-a")));
        });
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>
    /// 停机拒绝排队通知，必须等正在显示的通知退出才能报告完成。
    /// <para>Shutdown rejects queued notifications and waits for an active display callback.</para>
    /// </summary>
    /// <param name="cancelWait">先取消一次停机等待，再等真实退出。 / Cancel the first stop wait before joining the callback.</param>
    /// <returns>等待停机及计数核对完成的任务。 / A task that checks shutdown and delivery counts.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task HostStopFencesQueuedAndFutureNotifications(bool cancelWait)
    {
        var blocking = new BlockingNotificationService();
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Services.AddSingleton<IDfuiNotificationService>(blocking);
        builder.Services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.Points.Add(new("device-a", "temperature.raw", CommunicationValueKind.Decimal, null,
                [new(CommunicationQuality.Bad, new DfuiAlarmDefinition("temperature.bad", "Bad temperature quality", "device-a"))]));
        });
        using var host = builder.Build();
        await host.StartAsync();
        var bridge = host.Services.GetRequiredService<IDfuiCommunicationObservabilityBridge>();
        var session = new CommunicationSessionId("device-a", 1, Guid.NewGuid());
        var now = DateTimeOffset.UtcNow;
        Task stopping;
        try
        {
            bridge.ApplySamples(Batch(session, Sample(session, 1, now, CommunicationQuality.Bad, null)));
            Assert.IsTrue(blocking.Started.Wait(TimeSpan.FromSeconds(5)));
            bridge.ApplySamples(Batch(session, Sample(session, 2, now.AddSeconds(1),
                CommunicationQuality.Good, CommunicationValue.FromDecimal(1m))));
            using var cancellation = new CancellationTokenSource();
            stopping = host.StopAsync(cancellation.Token);
            await WaitUntilAsync(() => stopping.IsCompleted || bridge.GetSnapshot().NotificationsRejected == 1);
            Assert.IsFalse(stopping.IsCompleted);
            Assert.AreEqual(1L, bridge.GetSnapshot().NotificationsRejected);
            if (cancelWait)
            {
                cancellation.Cancel();
                await Assert.ThrowsAsync<OperationCanceledException>(() => stopping.WaitAsync(TimeSpan.FromSeconds(5)));
                stopping = host.StopAsync();
                Assert.IsFalse(stopping.IsCompleted);
            }
        }
        finally
        {
            blocking.Release.Set();
        }
        await stopping.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(2L, bridge.GetSnapshot().NotificationsRejected);
        bridge.ApplySamples(Batch(session, Sample(session, 3, now.AddSeconds(2), CommunicationQuality.Bad, null)));
        Assert.AreEqual(3L, bridge.GetSnapshot().NotificationsRejected);
        Assert.AreEqual(1, blocking.Calls);
    }

    private static CommunicationSampleBatch Batch(CommunicationSessionId session, CommunicationSample sample) => new(session, [sample]);

    private static CommunicationSample Sample(CommunicationSessionId session, long sequence, DateTimeOffset receivedAt,
        CommunicationQuality quality, CommunicationValue? value) =>
        new(session, "temperature.raw", sequence, quality, value, receivedAt);

    private static async Task WaitUntilAsync(Func<bool> predicate)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!predicate()) await Task.Delay(10, timeout.Token);
    }

    private static CommunicationSupervisorSnapshot Supervisor(CommunicationManagedSessionState state, bool timeout = false,
        long generation = 1, Guid? connectionId = null)
    {
        var session = new CommunicationSessionId("device-a", generation, connectionId ?? Guid.NewGuid());
        var device = new CommunicationManagedSessionSnapshot("device-a", session, true, true, false, null)
        {
            State = state,
            LastFaults = timeout
                ? [new CommunicationSessionFault(CommunicationSessionFailure.ReadTimedOut, CommunicationFailureKind.Timeout)]
                : Array.Empty<CommunicationSessionFault>(),
            Requirement = CommunicationDeviceRequirement.Required
        };
        return new(CommunicationSupervisorState.Running, 0, 1, [device], Array.Empty<CommunicationSupervisorFailure>());
    }

    private sealed class BlockingNotificationService : IDfuiNotificationService
    {
        /// <summary>
        /// 记录 BlockingNotificationService 场景中的 Started，用于核对预期和实际行为。
        /// <para>Captures started for comparing expected and observed behavior in BlockingNotificationService.</para>
        /// </summary>
        public ManualResetEventSlim Started { get; } = new();
        /// <summary>
        /// 供测试端解除等待，以便核对后续状态转换。
        /// <para>Lets the fixture release blocked work and observe subsequent transitions.</para>
        /// </summary>
        public ManualResetEventSlim Release { get; } = new();
        /// <summary>
        /// 供 BlockingNotificationService 核对 Calls 的当前观测值，并发更新后应重新读取。
        /// <para>Observed calls in BlockingNotificationService. Read again after concurrent updates.</para>
        /// </summary>
        public int Calls => Volatile.Read(ref _calls);
        private int _calls;

        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
        /// <param name="dispatcher">传给 AttachWindow 的 IDfuiDispatcher 输入。 / IDfuiDispatcher input to AttachWindow.</param>
        /// <returns>供调用方继续处理的 IDfuiNotificationWindow 结果。 / IDfuiNotificationWindow result for the caller of attach window.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 AttachWindow 所要求的操作。 / The current state prevents completion of attach window.</exception>
        public IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher) =>
            throw new NotSupportedException();

        /// <summary>
        /// 在 BlockingNotificationService 中核对 Show 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the show scenario in BlockingNotificationService within the supplied test conditions.</para>
        /// </summary>
        /// <param name="notification">传给 InvalidOperationException 的 DfuiNotification 输入。 / DfuiNotification input to InvalidOperationException.</param>
        /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
        /// <returns>供调用方继续处理的 DfuiNotificationResult 结果。 / DfuiNotificationResult result for the caller of show.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Show 所要求的操作。 / The current state prevents completion of show.</exception>
        public DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null)
        {
            Interlocked.Increment(ref _calls);
            Started.Set();
            Release.Wait();
            throw new InvalidOperationException("Controlled notification failure.");
        }

        /// <summary>
        /// 在 BlockingNotificationService 中核对 Get Snapshots 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the get snapshots scenario in BlockingNotificationService within the supplied test conditions.</para>
        /// </summary>
        /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
        /// <returns>供调用方继续处理的 IReadOnlyList&lt;DfuiNotificationSnapshot&gt; 结果。 / IReadOnlyList&lt;DfuiNotificationSnapshot&gt; result for the caller of get snapshots.</returns>
        public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null) =>
            Array.Empty<DfuiNotificationSnapshot>();
    }

    private sealed class ImmediateDispatcher : IDfuiDispatcher
    {
        /// <summary>
        /// 当前是否已建立绑定，用于避免重复挂接。
        /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
        /// </summary>
        public bool IsAttached => true;
        /// <summary>
        /// 判断能否直接更新所属线程的对象，否则应交给调度器。
        /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
        /// </summary>
        public bool HasThreadAccess => true;
        /// <summary>
        /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
        /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
        /// </summary>
        /// <param name="dispatcherQueue">把界面更新投递到控件所属线程，关闭期间需处理投递失败。不可为空。 / Dispatches UI updates to the owning thread. Handle rejection during shutdown. Required.</param>
        /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
        public void Attach(DispatcherQueue dispatcherQueue) => ArgumentNullException.ThrowIfNull(dispatcherQueue);
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            action();
            return Task.CompletedTask;
        }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="function">本次调用使用的 function 委托，由调用方提供。 / Caller-provided delegate for function.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) =>
            Task.FromResult(function());
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => action();
    }
}
