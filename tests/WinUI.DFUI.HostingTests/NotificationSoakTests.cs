// ============================================================================
// 文件名称 / File Name   : NotificationSoakTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 NotificationSoak 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for NotificationSoak.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对通知分发与显示。
//                          Checks notification delivery and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#pragma warning disable CA2007 // Test fixture cleanup preserves its test context.
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Notifications;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 NotificationSoak 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for NotificationSoak.</para>
/// </summary>
[TestClass]
public sealed class NotificationSoakTests
{
    private const int Visible = 16, Queued = 48, History = 32, BatchSize = Visible + Queued;

    private static IHost Build(TrackedClock clock)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddDfuiNotifications(options =>
        {
            options.MaxVisible = Visible; options.QueueCapacity = Queued; options.HistoryCapacity = History;
            options.ExpiryScanInterval = TimeSpan.FromMilliseconds(1);
        });
        builder.Services.AddDfuiNotifications();
        return builder.Build();
    }

    /// <summary>
    /// 在 NotificationSoak 场景下核对 <c>clock.DisposedTimers</c>，期望结果为 <c>clock.CreatedTimers</c>。
    /// <para>Checks that Ten Thousand Notifications Expire With Bounded History And One Released Timer by comparing <c>clock.DisposedTimers</c> with <c>clock.CreatedTimers</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task TenThousandNotificationsExpireWithBoundedHistoryAndOneReleasedTimer()
    {
        var clock = new TrackedClock();
        using var host = Build(clock);
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("soak", new NotificationTests.InlineDispatcher());
        var payloads = new List<WeakReference>();
        int accepted = 0, peakEntries = 0;
        await host.StartAsync();
        try
        {
            await Until(() => clock.ActiveTimers == 1, "expiry timer did not start");
            for (int batch = 0; batch < 160; batch++)
            {
                payloads.AddRange(EnqueueBatch(service)); accepted += BatchSize;
                var initial = service.GetSnapshots();
                Assert.AreEqual(Visible, initial.Count(x => x.State == DfuiNotificationState.Visible));
                Assert.AreEqual(Queued, initial.Count(x => x.State == DfuiNotificationState.Queued));
                Assert.IsTrue(initial.Where(x => x.State == DfuiNotificationState.Queued).All(x => x.ExpiresAt is null));
                Assert.AreEqual(DfuiNotificationStatus.QueueFull, service.Show(new() { Title = "overflow" }, "soak").Status);
                for (int wave = 0; wave < BatchSize / Visible; wave++)
                {
                    var before = service.GetSnapshots();
                    CheckBounds(before);
                    peakEntries = Math.Max(peakEntries, before.Count);
                    clock.Advance(TimeSpan.FromSeconds(2));
                    int expectedOpen = BatchSize - (wave + 1) * Visible;
                    await Until(() => service.GetSnapshots().Count(x => x.IsOpen) == expectedOpen,
                        $"batch {batch}, wave {wave}: expiry/promotion stalled");
                    var settled = service.GetSnapshots();
                    CheckBounds(settled);
                    Assert.AreEqual(Math.Min(Visible, expectedOpen), settled.Count(x => x.State == DfuiNotificationState.Visible));
                    Assert.AreEqual(Math.Max(0, expectedOpen - Visible), settled.Count(x => x.State == DfuiNotificationState.Queued));
                    Assert.AreEqual(1, clock.CreatedTimers, "Notification arrivals allocated additional timers.");
                    Assert.AreEqual(1, clock.ActiveTimers);
                }
                var history = service.GetSnapshots();
                Assert.AreEqual(History, history.Count);
                Assert.IsTrue(history.All(x => x.State == DfuiNotificationState.Expired && !x.ActionAvailable));
            }
            Assert.AreEqual(10_240, accepted);
            ForceCollection();
            Assert.AreEqual(0, payloads.Count(x => x.IsAlive), "Expired notifications retain action payloads, including terminal history.");
            GC.KeepAlive(service);
        }
        finally { await host.StopAsync(); }
        Assert.AreEqual(0, clock.ActiveTimers, "Host stop retained the expiry timer.");
        Assert.AreEqual(clock.CreatedTimers, clock.DisposedTimers);
        Console.WriteLine($"SOAK notifications accepted={accepted}; peakEntries={peakEntries}; bound={Visible + Queued + History}; createdTimers={clock.CreatedTimers}; activeAfterStop={clock.ActiveTimers}; retainedPayloads={payloads.Count(x => x.IsAlive)}");
    }

    /// <summary>
    /// 在 NotificationSoak 场景下核对 <c>clock.DisposedTimers</c>，期望结果为 <c>20</c>。
    /// <para>Checks that Repeated Notification Hosts Release Their Timers And Pending Action Payloads by comparing <c>clock.DisposedTimers</c> with <c>20</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RepeatedNotificationHostsReleaseTheirTimersAndPendingActionPayloads()
    {
        var clock = new TrackedClock();
        var payloads = new List<WeakReference>();
        for (int cycle = 0; cycle < 20; cycle++)
        {
            using var host = Build(clock);
            var service = host.Services.GetRequiredService<IDfuiNotificationService>();
            using var window = service.AttachWindow("soak", new NotificationTests.InlineDispatcher());
            await host.StartAsync();
            WeakReference[] current;
            try
            {
                await Until(() => clock.ActiveTimers == 1, "expiry timer did not start");
                current = EnqueueBatch(service);
                payloads.AddRange(current);
            }
            finally { await host.StopAsync(); }
            Assert.AreEqual(0, clock.ActiveTimers, $"Timer survived host cycle {cycle}.");
            var stopped = window.GetSnapshots();
            Assert.AreEqual(History, stopped.Count);
            Assert.IsTrue(stopped.All(x => x.State == DfuiNotificationState.HostStopped && !x.ActionAvailable));
            ForceCollection();
            Assert.AreEqual(0, current.Count(x => x.IsAlive), $"Stopped host {cycle} retains action payloads in its live history.");
            GC.KeepAlive(service);
        }
        ForceCollection();
        Assert.AreEqual(0, payloads.Count(x => x.IsAlive));
        Assert.AreEqual(20, clock.CreatedTimers); Assert.AreEqual(20, clock.DisposedTimers);
        Console.WriteLine($"SOAK notification hosts=20; createdTimers={clock.CreatedTimers}; disposedTimers={clock.DisposedTimers}; activeAfterStop={clock.ActiveTimers}; retainedPayloads={payloads.Count(x => x.IsAlive)}");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] EnqueueBatch(IDfuiNotificationService service)
    {
        var references = new WeakReference[BatchSize];
        var ids = new HashSet<Guid>();
        for (int i = 0; i < BatchSize; i++)
        {
            var payload = new byte[2048];
            references[i] = new WeakReference(payload);
            var result = service.Show(new()
            {
                Title = "soak", Duration = TimeSpan.FromSeconds(1), ActionLabel = "unused action",
                Action = _ => { GC.KeepAlive(payload); return Task.CompletedTask; }
            }, "soak");
            Assert.AreEqual(DfuiNotificationStatus.Accepted, result.Status);
            Assert.IsNotNull(result.NotificationId);
            Assert.IsTrue(ids.Add(result.NotificationId.Value), "Accepted notification reused an identity.");
        }
        return references;
    }

    private static void CheckBounds(IReadOnlyList<DfuiNotificationSnapshot> snapshots)
    {
        Assert.IsTrue(snapshots.Count <= Visible + Queued + History, $"Unbounded snapshot count: {snapshots.Count}");
        Assert.IsTrue(snapshots.Count(x => x.State == DfuiNotificationState.Visible) <= Visible);
        Assert.IsTrue(snapshots.Count(x => x.State == DfuiNotificationState.Queued) <= Queued);
        Assert.IsTrue(snapshots.Count(x => !x.IsOpen) <= History);
    }

    private static async Task Until(Func<bool> condition, string message)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            if (deadline.IsCancellationRequested) Assert.Fail(message);
            await Task.Delay(2);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ForceCollection()
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
    }

    // Count the real timers owned through the injected provider, rather than
    // process-global handles belonging to unrelated test hosts or the runner.
    private sealed class TrackedClock : TimeProvider
    {
        private long _ticks = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).Ticks;
        private int _created, _disposed;
        /// <summary>
        /// 供 TrackedClock 核对 Created Timers 的当前观测值，并发更新后应重新读取。
        /// <para>Observed created timers in TrackedClock. Read again after concurrent updates.</para>
        /// </summary>
        public int CreatedTimers => Volatile.Read(ref _created);
        /// <summary>
        /// 供 TrackedClock 核对 Disposed Timers 的当前观测值，并发更新后应重新读取。
        /// <para>Observed disposed timers in TrackedClock. Read again after concurrent updates.</para>
        /// </summary>
        public int DisposedTimers => Volatile.Read(ref _disposed);
        /// <summary>
        /// 由当前实例的 <c>CreatedTimers - DisposedTimers</c> 计算，读取时以 TrackedClock 的状态为准。
        /// <para>Derived from <c>CreatedTimers - DisposedTimers</c> in the current TrackedClock context.</para>
        /// </summary>
        public int ActiveTimers => CreatedTimers - DisposedTimers;
        /// <inheritdoc />
        /// <remarks>
        /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
        /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
        /// </remarks>
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        /// <summary>
        /// 在 TrackedClock 中核对 Advance 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the advance scenario in TrackedClock within the supplied test conditions.</para>
        /// </summary>
        /// <param name="duration">本次处理的 duration 字节区间，不得超出可用长度。 / Byte range for duration, bounded by the available length.</param>
        public void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
        /// <inheritdoc />
        /// <remarks>
        /// 在 TrackedClock 中核对 Create Timer 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the create timer scenario in TrackedClock within the supplied test conditions.</para>
        /// </remarks>
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var inner = TimeProvider.System.CreateTimer(callback, state, dueTime, period);
            Interlocked.Increment(ref _created);
            return new TrackedTimer(inner, this);
        }

        private sealed class TrackedTimer(ITimer inner, TrackedClock owner) : ITimer
        {
            private ITimer? _inner = inner;
            /// <summary>
            /// 在 TrackedTimer 中核对 Change 的执行结果，断言仅覆盖本次测试条件。
            /// <para>Checks the change scenario in TrackedTimer within the supplied test conditions.</para>
            /// </summary>
            /// <param name="dueTime">本次处理的 dueTime 字节区间，不得超出可用长度。 / Byte range for due time, bounded by the available length.</param>
            /// <param name="period">本次处理的 period 字节区间，不得超出可用长度。 / Byte range for period, bounded by the available length.</param>
            /// <returns>满足 Change 判定条件时为真。 / True when the change condition holds.</returns>
            public bool Change(TimeSpan dueTime, TimeSpan period) => Volatile.Read(ref _inner)?.Change(dueTime, period) ?? false;
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose()
            {
                if (Interlocked.Exchange(ref _inner, null) is not { } timer) return;
                try { timer.Dispose(); } finally { Interlocked.Increment(ref owner._disposed); }
            }
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public async ValueTask DisposeAsync()
            {
                if (Interlocked.Exchange(ref _inner, null) is not { } timer) return;
                try { await timer.DisposeAsync().ConfigureAwait(false); } finally { Interlocked.Increment(ref owner._disposed); }
            }
        }
    }
}
