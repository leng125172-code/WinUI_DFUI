// ============================================================================
// 文件名称 / File Name   : DemoCommunicationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
//                          2026-12-29 Codex 验证离线、当前会话及断开后的脱敏诊断 / Verify offline, current and disconnected diagnostic snapshots
//                          2026-12-29 Codex 按模拟连接状态显示离页提示与停止结果 / Show navigation guidance and stop status for the active simulator state
// 功能说明 / Description : 验证读数失效、模拟会话切换和趋势生命周期。
//                          Verify invalid readings, simulated session changes and trend lifetime.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 验证读数失效、模拟会话切换和趋势生命周期。
//                          Verify invalid readings, simulated session changes and trend lifetime.
// 关键约束 / Constraints : 通过内存模拟器检查连接过程，不访问现场设备。
//                          Exercise connection transitions in memory without field access.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 核对设备接入页读取的不可变快照，区分宿主、设备会话和点位质量。
/// <para>Verify the Demo snapshot at the Host, device session and reading quality boundaries.</para>
/// </summary>
[TestClass]
public sealed class DemoCommunicationTests
{
    private const string Device = DemoCommunicationConnectionService.DeviceId;
    private const string Temperature = DemoCommunicationConnectionService.TemperaturePoint;
    private const string Counter = DemoCommunicationConnectionService.CyclePoint;
    private const string TrendKey = DemoCommunicationConnectionService.TemperatureTrend;
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 0, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// 每次显式重连都应创建新宿主。断开时，界面不能再显示旧的趋势或瞬时值。
    /// <para>Explicit reconnect creates a new Host. Disconnect removes live values and the previous trend.</para>
    /// </summary>
    /// <returns>等待重连、读数和关闭检查完成。 / Completes after reconnection, sampling and shutdown checks.</returns>
    [TestMethod]
    public async Task ManualConnectionReplacesTheSessionAndClearsOldReadings()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        await using var service = new DemoCommunicationConnectionService(
            NullLogger<DemoCommunicationConnectionService>.Instance);
        Assert.IsFalse(service.Snapshot.HostActive);
        Assert.IsFalse(service.Snapshot.ShowPollingNotice);
        Assert.IsFalse(service.Snapshot.Connected);
        Assert.IsNull(service.Snapshot.Trend);
        await service.ConnectAsync(token);
        var first = await WaitForReadingsAsync(service, token);
        Assert.AreEqual(1, first.Generation);
        Assert.IsTrue(first.ShowPollingNotice);
        Assert.AreEqual(first.OnlineSession, first.TemperatureSample?.Session);
        Assert.AreEqual(first.OnlineSession, first.CycleSample?.Session);
        Assert.AreEqual(TrendKey, first.Trend!.Definition.Key);
        Assert.AreEqual(first.Temperature, first.Trend.Points.Last().Value);
        Assert.IsTrue(first.SamplesObserved >= 4);
        await service.ConnectAsync(token);
        Assert.AreEqual(first.OnlineSession, service.Snapshot.OnlineSession);
        await service.ReconnectAsync(token);
        var second = await WaitForReadingsAsync(service, token);
        Assert.AreEqual(2, second.Generation);
        Assert.AreNotEqual(first.OnlineSession, second.OnlineSession);
        Assert.AreNotSame(first.Trend, second.Trend);
        Assert.IsTrue(second.Trend!.Points.First().Timestamp > first.Trend.Points.Last().Timestamp);
        await service.DisconnectAsync(token);
        var stopped = service.Snapshot;
        Assert.IsFalse(stopped.HostActive);
        Assert.IsFalse(stopped.ShowPollingNotice);
        Assert.IsFalse(stopped.Connected);
        Assert.IsNull(stopped.Temperature);
        Assert.IsNull(stopped.CycleCount);
        Assert.IsNull(stopped.Trend);
    }

    private static DemoCommunicationConnectionService WithObserver(DemoStopObserver observer) =>
        new(NullLogger<DemoCommunicationConnectionService>.Instance,
            services => services.AddSingleton<IHostedService>(_ => observer));

    /// <summary>
    /// 关闭请求排在断开之后时，已排队的连接不得再创建宿主。重复释放必须幂等。
    /// <para>Once closing starts, queued connections must not reopen a Host or break repeated disposal.</para>
    /// </summary>
    /// <returns>等待排队请求和关闭操作结束。 / Completes after the queued start and shutdown finish.</returns>
    [TestMethod]
    public async Task DisposeFencesAnAlreadyQueuedConnect()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var observer = new DemoStopObserver();
        var service = WithObserver(observer);
        await service.ConnectAsync(token);
        Task disconnect = service.DisconnectAsync(token);
        await observer.Stopping.Task.WaitAsync(token);
        Task connect = service.ConnectAsync(token);
        Task closing = service.DisposeAsync().AsTask();
        observer.Release.TrySetResult();
        await disconnect;
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => connect);
        await closing.WaitAsync(token);
        await service.DisposeAsync();
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => service.ReconnectAsync(token));
        Assert.AreEqual(1, observer.DisposeCount);
        Assert.AreEqual(1, service.Snapshot.Generation);
        Assert.IsFalse(service.Snapshot.HostActive);
    }

    /// <summary>
    /// 超时只结束本次等待，必须等后台释放完毕才允许重新连接。
    /// <para>A caller timeout must not abandon cleanup or overlap the next connection.</para>
    /// </summary>
    /// <returns>等待上轮释放并检查新一轮启动。 / Completes after the original release and subsequent start.</returns>
    [TestMethod]
    public async Task CancelledDisconnectRetainsItsPendingCleanup()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var wait = new CancellationTokenSource();
        var token = deadline.Token;
        var observer = new DemoStopObserver();
        await using var service = WithObserver(observer);
        await service.ConnectAsync(token);
        Task disconnect = service.DisconnectAsync(wait.Token);
        await observer.Stopping.Task.WaitAsync(token);
        wait.Cancel();
        try
        {
            await Assert.ThrowsAsync<OperationCanceledException>(() => disconnect);
            Assert.IsTrue(service.Snapshot.Transitioning);
            Assert.IsFalse(service.Snapshot.Connected);
            Task retry = service.ConnectAsync(token);
            Assert.IsFalse(retry.IsCompleted);
            Assert.AreEqual(1, service.Snapshot.Generation);
            observer.Release.TrySetResult();
            await retry;
            Assert.AreEqual(1, observer.DisposeCount);
            Assert.AreEqual(2, service.Snapshot.Generation);
        }
        finally { observer.Release.TrySetResult(); }
    }

    /// <summary>
    /// 停机后即使设备已离线，释放异常仍要阻止新建连接和重连。
    /// <para>Disposal failure blocks new connections and reconnects even after the device goes offline.</para>
    /// </summary>
    /// <returns>等待全部拒绝路径完成。 / Completes after testing every rejected transition.</returns>
    [TestMethod]
    public async Task DisposalFailureCannotBeClearedByAnotherButton()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var observer = new DemoStopObserver(failDisposal: true);
        observer.Release.TrySetResult();
        var service = WithObserver(observer);
        await service.ConnectAsync(token);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.DisconnectAsync(token));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.ConnectAsync(token));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.ReconnectAsync(token));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => service.DisposeAsync().AsTask());
        Assert.AreEqual(1, observer.DisposeCount);
        Assert.AreEqual(1, service.Snapshot.Generation);
        Assert.IsTrue(service.Snapshot.CleanupFailed);
        Assert.IsFalse(service.Snapshot.ShowPollingNotice);
        Assert.IsFalse(service.Snapshot.Connected);
        Assert.IsFalse(service.Snapshot.Transitioning);
        Assert.AreEqual("Faulted", service.Snapshot.SupervisorState);
    }

    /// <summary>
    /// 导出诊断不启动采集，活动会话的报告只含计数和分类，断开后不残留订阅数据。
    /// <para>Export never initiates polling. A running session reports counters and categories without retaining them after disconnect.</para>
    /// </summary>
    /// <returns>等待读数、导出和停机验证完成。 / Completes after reading, export and shutdown checks.</returns>
    [TestMethod]
    public async Task DiagnosticsAreColdSanitizedAndScopedToTheActiveSession()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        await using var service = new DemoCommunicationConnectionService(
            NullLogger<DemoCommunicationConnectionService>.Instance);
        var source = new DemoCommunicationDiagnosticsSource(service);
        var before = await source.CaptureAsync(token);
        Assert.AreEqual("disabled", before.GetProperty("status").GetString());
        Assert.IsFalse(before.GetProperty("hostActive").GetBoolean());
        Assert.AreEqual(0, before.GetProperty("hostGeneration").GetInt32());
        Assert.AreEqual("not-applicable", before.GetProperty("license").GetString());
        Assert.IsFalse(before.GetProperty("fieldConnection").GetBoolean());
        Assert.IsFalse(before.GetProperty("writesEnabled").GetBoolean());
        await service.ConnectAsync(token);
        var current = await WaitForReadingsAsync(service, token);
        var running = await source.CaptureAsync(token);
        Assert.AreEqual("collected", running.GetProperty("status").GetString());
        Assert.IsTrue(running.GetProperty("hostActive").GetBoolean());
        Assert.IsNotNull(running.GetProperty("assemblyVersion").GetString());
        Assert.AreEqual(current.OnlineSession!.Generation, running.GetProperty("sessionGeneration").GetInt64());
        var stats = running.GetProperty("subscription");
        long delivered = stats.GetProperty("Delivered").GetInt64();
        Assert.IsTrue(delivered > 0);
        Assert.AreEqual(stats.GetProperty("Offered").GetInt64(), delivered + stats.GetProperty("Coalesced").GetInt64()
            + stats.GetProperty("Dropped").GetInt64() + stats.GetProperty("Buffered").GetInt32());
        Assert.IsTrue(stats.GetProperty("LatestReceiveToPumpMilliseconds").GetDouble() >= 0);
        Assert.IsFalse(running.GetRawText().Contains(current.OnlineSession.ConnectionId.ToString(), StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(running.GetRawText().Contains(Device, StringComparison.Ordinal));
        Assert.IsFalse(running.GetRawText().Contains(Temperature, StringComparison.Ordinal));
        await service.DisconnectAsync(token);
        var stopped = await source.CaptureAsync(token);
        Assert.IsFalse(stopped.GetProperty("hostActive").GetBoolean());
        Assert.AreEqual(System.Text.Json.JsonValueKind.Null, stopped.GetProperty("subscription").ValueKind);
        Assert.AreEqual(System.Text.Json.JsonValueKind.Null, stopped.GetProperty("sessionGeneration").ValueKind);
    }

    /// <summary>
    /// 比对送达采集循环的时间，拒绝把时钟回拨或空批次记为零延迟。
    /// <para>Measure delivery to the pump without reporting a clock reversal or empty batch as zero delay.</para>
    /// </summary>
    [TestMethod]
    public void SubscriptionDelayIsUnavailableOnClockReversalOrEmptyRead()
    {
        var session = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var stats = new CommunicationSampleSubscriptionSnapshot(session, false, false, false, 1, 8, 3, 24,
            6, 2, 2, 1, Now);
        var old = new CommunicationSample(session, Temperature, 1, CommunicationQuality.Good,
            CommunicationValue.FromFloat64(9), Now.AddMilliseconds(-200));
        var latest = new CommunicationSample(session, Counter, 1, CommunicationQuality.Good,
            CommunicationValue.FromUInt64(7), Now.AddMilliseconds(-5));
        var read = new CommunicationSampleReadResult(session, [latest, old], false, stats);
        var result = DemoSubscriptionDiagnostics.From(read, Now);
        Assert.AreEqual(5d, result.LatestReceiveToPumpMilliseconds);
        Assert.AreEqual(1L, result.Dropped);
        Assert.AreEqual(2L, result.Coalesced);
        Assert.AreEqual(3, result.PeakBuffered);
        Assert.IsNull(DemoSubscriptionDiagnostics.From(read, Now.AddMilliseconds(-20)).LatestReceiveToPumpMilliseconds);
        Assert.IsNull(DemoSubscriptionDiagnostics.From(read with { Samples = [] }, Now).LatestReceiveToPumpMilliseconds);
    }

    private static async Task<DemoCommunicationSnapshot> WaitForReadingsAsync(
        DemoCommunicationConnectionService service, CancellationToken token)
    {
        while (true)
        {
            var snapshot = service.Snapshot;
            if (snapshot.Connected && snapshot.Temperature.HasValue && snapshot.CycleCount.HasValue &&
                snapshot.TrendPoints >= 2) return snapshot;
            Assert.AreNotEqual("Faulted", snapshot.SupervisorState);
            await Task.Delay(20, token);
        }
    }

    /// <summary>
    /// 质量变坏、类型不符、时间戳超前或读数过期时仅清除对应点位。
    /// <para>Bad quality, a type mismatch, future time or expiry invalidates only the affected point.</para>
    /// </summary>
    /// <param name="quality">模拟采样质量。 / Simulated sample quality.</param>
    /// <param name="age">距观察时刻的毫秒数。 / Age in milliseconds at observation.</param>
    /// <param name="wrongType">以无符号数代替温度浮点值。 / Substitute an unsigned value for a floating-point reading.</param>
    [TestMethod]
    [DataRow(CommunicationQuality.Bad, 0, false)]
    [DataRow(CommunicationQuality.Uncertain, 0, false)]
    [DataRow(CommunicationQuality.Stale, 0, false)]
    [DataRow(CommunicationQuality.Good, 2001, false)]
    [DataRow(CommunicationQuality.Good, -1, false)]
    [DataRow(CommunicationQuality.Good, 0, true)]
    public void InvalidTemperatureDoesNotMaskTheLiveCounter(CommunicationQuality quality, int age, bool wrongType)
    {
        var session = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var state = new DemoCommunicationState();
        state.BeginTransition(1, "CommunicationStatusStarting");
        var initial = new CommunicationSample(session, Temperature, 1, CommunicationQuality.Good,
            CommunicationValue.FromFloat64(30), Now.AddSeconds(-4));
        var next = new CommunicationSample(session, Temperature, 2, quality, wrongType
            ? CommunicationValue.FromUInt64(33) : CommunicationValue.FromFloat64(33), Now.AddMilliseconds(-age));
        var latest = DemoCommunicationPump.Latest(initial, next);
        Assert.AreSame(next, latest);
        Publish(state, 1, session, latest, CommunicationManagedSessionState.Online);
        Assert.IsTrue(state.Current.Connected);
        Assert.IsTrue(state.Current.HostActive);
        Assert.IsNull(state.Current.Temperature);
        Assert.AreEqual(100UL, state.Current.CycleCount);
        Assert.AreEqual("CommunicationStatusIncomplete", state.Current.Status);
    }

    /// <summary>
    /// 旧连接、乱序点位和停机后回调均不得覆盖新代数的界面状态。
    /// <para>Fence stale connections, out-of-order readings and callbacks that outlive their Host.</para>
    /// </summary>
    [TestMethod]
    public void OfflineFaultedAndSupersededSessionsCannotRestoreOldMeasurements()
    {
        var state = new DemoCommunicationState();
        var session = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var other = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var sample = new CommunicationSample(session, Temperature, 3, CommunicationQuality.Good,
            CommunicationValue.FromFloat64(20.5), Now.AddSeconds(-2));
        state.BeginTransition(1, "CommunicationStatusStarting");
        Publish(state, 1, session, sample, CommunicationManagedSessionState.Online);
        Assert.AreEqual(20.5, state.Current.Temperature);
        foreach (var candidate in new[]
        {
            new CommunicationSample(session, Temperature, 2, CommunicationQuality.Bad, null, Now),
            new CommunicationSample(session, Temperature, 4, CommunicationQuality.Bad, null, Now.AddSeconds(-3)),
            new CommunicationSample(other, Temperature, 4, CommunicationQuality.Bad, null, Now)
        }) Assert.AreSame(sample, DemoCommunicationPump.Latest(sample, candidate));
        Publish(state, 1, session, sample, CommunicationManagedSessionState.Backoff);
        Assert.IsTrue(state.Current.HostActive);
        Assert.IsFalse(state.Current.Connected);
        Assert.IsNull(state.Current.Trend);
        Assert.IsNull(state.Current.Temperature);
        Assert.IsNull(state.Current.CycleCount);
        Publish(state, 1, other, sample, CommunicationManagedSessionState.Online);
        Assert.IsNull(state.Current.Trend);
        Assert.IsNull(state.Current.Temperature);
        state.SetRuntimeFailed(1);
        Assert.IsTrue(state.Current.HostActive);
        Assert.IsFalse(state.Current.Connected);
        Assert.IsNull(state.Current.Trend);
        state.BeginTransition(1, "CommunicationStatusStopping");
        state.SetDisconnected(1, "CommunicationStatusStopped");
        Publish(state, 1, session, sample, CommunicationManagedSessionState.Online);
        Assert.IsFalse(state.Current.HostActive);
        state.BeginTransition(2, "CommunicationStatusStarting");
        state.SetRuntimeFailed(1);
        Publish(state, 1, session, sample, CommunicationManagedSessionState.Online);
        Assert.AreEqual(2, state.Current.Generation);
        Assert.IsTrue(state.Current.Transitioning);
        Assert.IsFalse(state.Current.Connected);
    }

    /// <summary>
    /// 同一宿主自动重连后，保留存储中的历史点，界面只显示新会话的读数及缺口。
    /// <para>After automatic reconnect keep the history in the store but plot the new session and its gaps only.</para>
    /// </summary>
    [TestMethod]
    public void ReconnectedTrendStartsWithTheFirstNewReadingAndKeepsGaps()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDfuiCommunicationObservability(options =>
            options.Points.Add(new(Device, Temperature, CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TrendKey, "Simulated temperature", "°C"))));
        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IDfuiTrendStore>();
        var trend = new DemoTemperatureTrend(store);
        var prior = new CommunicationSessionId(Device, 1, Guid.NewGuid());
        var active = new CommunicationSessionId(Device, 2, Guid.NewGuid());
        void Record(CommunicationSessionId id, DateTimeOffset at, long sequence, double? number)
        {
            Assert.AreEqual(DfuiTrendWriteStatus.Accepted, store.Write(TrendKey, at, number));
            trend.Observe(new CommunicationSample(id, Temperature, sequence,
                number.HasValue ? CommunicationQuality.Good : CommunicationQuality.Bad,
                number is double value ? CommunicationValue.FromFloat64(value) : null, at));
        }
        Assert.IsNull(trend.Read());
        Record(prior, Now.AddTicks(-1), 9, 37);
        var previous = trend.Read();
        Record(active, Now, 1, 21);
        var first = trend.Read();
        Assert.AreNotSame(previous, first);
        Assert.AreEqual(21d, first!.Points.Single().Value);
        Assert.AreSame(first, trend.Read());
        Record(active, Now.AddSeconds(1), 2, null);
        Record(active, Now.AddSeconds(2), 3, 23);
        var current = trend.Read()!;
        Assert.AreEqual(3, current.Points.Count);
        Assert.IsNull(current.Points[1].Value);
        Assert.AreEqual(4, store.ReadRecent(TrendKey, TimeSpan.FromMinutes(10)).Points.Count);
        trend.Observe(new CommunicationSample(prior, Temperature, 10, CommunicationQuality.Good,
            CommunicationValue.FromFloat64(40), Now.AddSeconds(3)));
        Assert.AreSame(current, trend.Read());
    }

    private static void Publish(DemoCommunicationState state, int generation, CommunicationSessionId session,
        CommunicationSample? input, CommunicationManagedSessionState deviceState)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDfuiCommunicationObservability(options =>
            options.Points.Add(new(Device, Temperature, CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TrendKey, "Simulated temperature", "°C"))));
        using var provider = services.BuildServiceProvider();
        var observation = provider.GetRequiredService<IDfuiCommunicationObservabilityBridge>().GetSnapshot();
        var trend = provider.GetRequiredService<IDfuiTrendStore>().ReadRecent(TrendKey, TimeSpan.FromMinutes(10));
        var device = new CommunicationManagedSessionSnapshot(Device, session, true, true, false, null)
            { State = deviceState };
        var supervisor = new CommunicationSupervisorSnapshot(CommunicationSupervisorState.Running, 0, 1, [device], []);
        var counter = new CommunicationSample(session, Counter, 2, CommunicationQuality.Good,
            CommunicationValue.FromUInt64(100), Now);
        state.SetObservation(generation, supervisor, observation, input, counter, trend, 0, Now);
    }
}
