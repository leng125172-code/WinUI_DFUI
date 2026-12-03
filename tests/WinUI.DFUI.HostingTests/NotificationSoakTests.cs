#pragma warning disable CA2007 // Test fixture cleanup preserves its test context.
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Notifications;

namespace WinUI.DFUI.HostingTests;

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
        public int CreatedTimers => Volatile.Read(ref _created);
        public int DisposedTimers => Volatile.Read(ref _disposed);
        public int ActiveTimers => CreatedTimers - DisposedTimers;
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        public void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var inner = TimeProvider.System.CreateTimer(callback, state, dueTime, period);
            Interlocked.Increment(ref _created);
            return new TrackedTimer(inner, this);
        }

        private sealed class TrackedTimer(ITimer inner, TrackedClock owner) : ITimer
        {
            private ITimer? _inner = inner;
            public bool Change(TimeSpan dueTime, TimeSpan period) => Volatile.Read(ref _inner)?.Change(dueTime, period) ?? false;
            public void Dispose()
            {
                if (Interlocked.Exchange(ref _inner, null) is not { } timer) return;
                try { timer.Dispose(); } finally { Interlocked.Increment(ref owner._disposed); }
            }
            public async ValueTask DisposeAsync()
            {
                if (Interlocked.Exchange(ref _inner, null) is not { } timer) return;
                try { await timer.DisposeAsync().ConfigureAwait(false); } finally { Interlocked.Increment(ref owner._disposed); }
            }
        }
    }
}
