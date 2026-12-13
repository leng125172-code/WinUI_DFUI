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

[TestClass]
public sealed class ObservabilityBridgeTests
{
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
        public ManualResetEventSlim Started { get; } = new();
        public ManualResetEventSlim Release { get; } = new();
        public int Calls => Volatile.Read(ref _calls);
        private int _calls;

        public IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher) =>
            throw new NotSupportedException();

        public DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null)
        {
            Interlocked.Increment(ref _calls);
            Started.Set();
            Release.Wait();
            throw new InvalidOperationException("Controlled notification failure.");
        }

        public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null) =>
            Array.Empty<DfuiNotificationSnapshot>();
    }

    private sealed class ImmediateDispatcher : IDfuiDispatcher
    {
        public bool IsAttached => true;
        public bool HasThreadAccess => true;
        public void Attach(DispatcherQueue dispatcherQueue) => ArgumentNullException.ThrowIfNull(dispatcherQueue);
        public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            action();
            return Task.CompletedTask;
        }
        public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) =>
            Task.FromResult(function());
        public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => action();
    }
}
