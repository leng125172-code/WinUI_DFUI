#pragma warning disable CA2007 // Regression fixtures preserve their test context.
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Notifications;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class NotificationTests
{
    private static IHost Build(Clock? clock = null, Action<DfuiNotificationOptions>? configure = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<TimeProvider>(clock ?? new Clock());
        builder.Services.AddDfuiNotifications(options => options.ExpiryScanInterval = TimeSpan.FromMilliseconds(10));
        builder.Services.AddDfuiNotifications(configure);
        builder.Services.AddDfuiMessaging();
        return builder.Build();
    }
    private static DfuiNotification Persistent(string title = "notice") => new() { Title = title, Duration = null };
    private static async Task Until(Func<bool> condition)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        while (!condition()) await Task.Delay(10, deadline.Token);
    }

    [TestMethod]
    public async Task NotificationsRejectMissingWindowsAndRemainHostLocal()
    {
        using var host = Build();
        using var other = Build();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        Assert.AreEqual(1, host.Services.GetServices<IDfuiNotificationService>().Count());
        Assert.AreEqual(DfuiNotificationStatus.Stopped, service.Show(Persistent()).Status);
        using var window = service.AttachWindow("main", new InlineDispatcher());
        Assert.ThrowsExactly<InvalidOperationException>(() => service.AttachWindow("main", new InlineDispatcher()));
        await host.StartAsync();
        await other.StartAsync();
        try
        {
            Assert.AreEqual(DfuiNotificationStatus.NoActiveWindow, service.Show(Persistent()).Status);
            Assert.AreEqual(DfuiNotificationStatus.WindowUnavailable, service.Show(Persistent(), "missing").Status);
            window.SetActive(true);
            var result = await Task.Run(() => service.Show(Persistent()));
            Assert.AreEqual(DfuiNotificationStatus.Accepted, result.Status);
            Assert.IsNotNull(result.NotificationId);
            Assert.AreEqual(0, other.Services.GetRequiredService<IDfuiNotificationService>().GetSnapshots().Count);
            window.SetActive(false);
            Assert.AreEqual(DfuiNotificationStatus.NoActiveWindow, service.Show(Persistent()).Status);
            Assert.AreEqual(DfuiNotificationStatus.Accepted, service.Show(Persistent(), "main").Status);
        }
        finally { await host.StopAsync(); await other.StopAsync(); }
        Assert.AreEqual(DfuiNotificationStatus.Stopped, service.Show(Persistent()).Status);
    }

    [TestMethod]
    public async Task NotificationQueueRejectsOverflowAndExpiresOnlyAfterDisplay()
    {
        var clock = new Clock();
        using var host = Build(clock, options => { options.MaxVisible = 1; options.QueueCapacity = 1; });
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", new InlineDispatcher());
        await host.StartAsync();
        try
        {
            var first = service.Show(Persistent(), "main");
            var second = service.Show(new() { Title = "expires", Duration = TimeSpan.FromSeconds(5) }, "main");
            Assert.AreEqual(DfuiNotificationStatus.QueueFull, service.Show(Persistent(), "main").Status);
            var queued = window.GetSnapshots().Single(item => item.Id == second.NotificationId);
            Assert.AreEqual(DfuiNotificationState.Queued, queued.State);
            Assert.IsNull(queued.ExpiresAt);
            clock.Advance(TimeSpan.FromHours(1));
            Assert.IsTrue(window.Dismiss(first.NotificationId!.Value));
            var visible = window.GetSnapshots().Single(item => item.Id == second.NotificationId);
            Assert.AreEqual(DfuiNotificationState.Visible, visible.State);
            Assert.AreEqual(clock.GetUtcNow() + TimeSpan.FromSeconds(5), visible.ExpiresAt);
            clock.Advance(TimeSpan.FromSeconds(6));
            await Until(() => window.GetSnapshots().Single(item => item.Id == second.NotificationId).State == DfuiNotificationState.Expired);
            Assert.AreEqual(DfuiNotificationStatus.Accepted, service.Show(Persistent(), "main").Status);
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public async Task NotificationHistoryIsBoundedAndClosedWindowDoesNotForward()
    {
        using var host = Build(configure: options => options.HistoryCapacity = 1);
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var first = service.AttachWindow("one", new InlineDispatcher());
        using var second = service.AttachWindow("two", new InlineDispatcher());
        await host.StartAsync();
        try
        {
            first.SetActive(true); second.SetActive(true);
            var active = service.Show(Persistent());
            Assert.AreEqual("two", service.GetSnapshots().Single().WindowId);
            Assert.IsFalse(first.Dismiss(active.NotificationId!.Value));
            second.Dispose();
            Assert.AreEqual(DfuiNotificationState.WindowClosed, second.GetSnapshots().Single().State);
            Assert.AreEqual(DfuiNotificationStatus.WindowUnavailable, service.Show(Persistent(), "two").Status);
            Assert.AreEqual(0, first.GetSnapshots().Count);
            using var reused = service.AttachWindow("two", new InlineDispatcher());
            var fresh = service.Show(Persistent("new lifetime"), "two");
            Assert.AreEqual(1, second.GetSnapshots().Count);
            Assert.IsTrue(reused.Dismiss(fresh.NotificationId!.Value));
            Assert.AreEqual(0, second.GetSnapshots().Count);
            Assert.AreEqual(1, service.GetSnapshots().Count);
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public async Task NotificationActionsAreSingleFlightAndFailuresAreObservable()
    {
        using var host = Build();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", new InlineDispatcher());
        await host.StartAsync();
        try
        {
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var id = service.Show(new() { Title = "action", Duration = null, ActionLabel = "Run", Action = async _ => { entered.TrySetResult(); await release.Task; } }, "main").NotificationId!.Value;
            var running = window.InvokeActionAsync(id);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(DfuiNotificationActionResult.NotAvailable, await window.InvokeActionAsync(id));
            Assert.IsFalse(window.Dismiss(id));
            release.TrySetResult();
            Assert.AreEqual(DfuiNotificationActionResult.Completed, await running);
            Assert.AreEqual(DfuiNotificationState.ActionCompleted, window.GetSnapshots().Single().State);
            var failed = service.Show(new() { Title = "failure", Duration = null, ActionLabel = "Fail", Action = _ => throw new InvalidOperationException("notification action fixture") }, "main").NotificationId!.Value;
            Assert.AreEqual(DfuiNotificationActionResult.Failed, await window.InvokeActionAsync(failed));
            Assert.Contains("notification action fixture", window.GetSnapshots().Single(item => item.Id == failed).Error!);
            Assert.IsFalse(window.GetSnapshots().Single(item => item.Id == failed).ActionAvailable);
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public async Task QueuedWindowCallbacksAreSuppressedAfterDetach()
    {
        using var host = Build();
        var dispatcher = new QueuedDispatcher();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", dispatcher);
        await host.StartAsync();
        try
        {
            int observed = 0, invoked = 0;
            window.Changed += (_, _) => observed++;
            var id = service.Show(new() { Title = "pending", Duration = null, ActionLabel = "Run", Action = _ => { invoked++; return Task.CompletedTask; } }, "main").NotificationId!.Value;
            await Until(() => dispatcher.Count > 0);
            var action = window.InvokeActionAsync(id);
            window.Dispose();
            Assert.AreEqual(DfuiNotificationActionResult.Canceled, await action.WaitAsync(TimeSpan.FromSeconds(5)));
            dispatcher.Drain();
            Assert.AreEqual(0, observed);
            Assert.AreEqual(0, invoked);
            Assert.AreEqual(DfuiNotificationState.WindowClosed, window.GetSnapshots().Single().State);
        }
        finally { dispatcher.Drain(); await host.StopAsync(); }
    }

    [TestMethod]
    public async Task NotificationCallerCancellationSkipsUndispatchedAction()
    {
        using var host = Build();
        var dispatcher = new QueuedDispatcher();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", dispatcher);
        await host.StartAsync();
        int calls = 0;
        try
        {
            var id = service.Show(new() { Title = "cancel", Duration = null, ActionLabel = "Run", Action = _ => { calls++; return Task.CompletedTask; } }, "main").NotificationId!.Value;
            using var cancellation = new CancellationTokenSource();
            var action = window.InvokeActionAsync(id, cancellation.Token);
            cancellation.Cancel();
            Assert.AreEqual(DfuiNotificationActionResult.Canceled, await action.WaitAsync(TimeSpan.FromSeconds(5)));
            dispatcher.Drain();
            Assert.AreEqual(0, calls);
            Assert.AreEqual(DfuiNotificationState.ActionCanceled, window.GetSnapshots().Single().State);
        }
        finally { await host.StopAsync(); dispatcher.Drain(); }
    }

    [TestMethod]
    public async Task NotificationHistoryEvictionRefreshesOtherOpenWindow()
    {
        using var host = Build(configure: options => options.HistoryCapacity = 1);
        var dispatcher = new QueuedDispatcher();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var first = service.AttachWindow("one", dispatcher);
        using var second = service.AttachWindow("two", new InlineDispatcher());
        int refreshes = 0;
        first.Changed += (_, _) => refreshes++;
        await host.StartAsync();
        try
        {
            var id = service.Show(Persistent(), "one").NotificationId!.Value;
            first.Dismiss(id);
            await Until(() => dispatcher.Count > 0);
            dispatcher.Drain();
            Assert.AreEqual(1, refreshes);
            second.Dismiss(service.Show(Persistent(), "two").NotificationId!.Value);
            await Until(() => dispatcher.Count > 0);
            dispatcher.Drain();
            Assert.AreEqual(2, refreshes);
            Assert.AreEqual(0, first.GetSnapshots().Count);
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public async Task NotificationStopDeadlineStillTracksStartedAction()
    {
        using var host = Build();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", new InlineDispatcher());
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await host.StartAsync();
        var id = service.Show(new() { Title = "deadline", Duration = null, ActionLabel = "Wait", Action = async _ => { entered.TrySetResult(); await release.Task; } }, "main").NotificationId!.Value;
        var action = window.InvokeActionAsync(id);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
            bool timedOut = false;
            try { await host.StopAsync(deadline.Token); }
            catch (OperationCanceledException) { timedOut = true; }
            Assert.IsTrue(timedOut);
            Assert.IsFalse(action.IsCompleted);
            Assert.AreEqual(DfuiNotificationState.HostStopped, window.GetSnapshots().Single().State);
        }
        finally { release.TrySetResult(); await action.WaitAsync(TimeSpan.FromSeconds(5)); }
        Assert.AreEqual(DfuiNotificationActionResult.Canceled, await action);
    }

    [TestMethod]
    public async Task NotificationHostStopCancelsActionsAndPreservesHostStoppedState()
    {
        using var host = Build();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", new InlineDispatcher());
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await host.StartAsync();
        var id = service.Show(new() { Title = "stop", Duration = null, ActionLabel = "Wait", Action = async token => { entered.TrySetResult(); await Task.Delay(Timeout.Infinite, token); } }, "main").NotificationId!.Value;
        var running = window.InvokeActionAsync(id);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(DfuiNotificationActionResult.Canceled, await running);
        Assert.AreEqual(DfuiNotificationState.HostStopped, window.GetSnapshots().Single().State);
        Assert.AreEqual(DfuiNotificationStatus.Stopped, service.Show(Persistent()).Status);
    }

    [TestMethod]
    public async Task NotificationObserversAreCoalescedAndIsolateExceptions()
    {
        using var host = Build(configure: options => options.MaxVisible = 100);
        var dispatcher = new QueuedDispatcher();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("main", dispatcher);
        int observed = 0;
        window.Changed += (_, _) => throw new InvalidOperationException("observer fixture");
        window.Changed += (_, _) => observed++;
        await host.StartAsync();
        try
        {
            await Task.WhenAll(Enumerable.Range(0, 100).Select(i => Task.Run(() => service.Show(Persistent(i.ToString()), "main"))));
            await Until(() => dispatcher.Count > 0);
            Assert.AreEqual(1, dispatcher.Count);
            dispatcher.Drain();
            Assert.AreEqual(1, observed);
            Assert.AreEqual(100, window.GetSnapshots().Count);
        }
        finally { await host.StopAsync(); }
    }

    [TestMethod]
    public void NotificationValidationRejectsInvalidContracts()
    {
        using var host = Build();
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        Assert.ThrowsExactly<ArgumentException>(() => service.Show(new() { Title = "" }));
        Assert.ThrowsExactly<ArgumentException>(() => service.Show(new() { Title = "bad", Duration = TimeSpan.Zero }));
        Assert.ThrowsExactly<ArgumentException>(() => service.Show(new() { Title = "bad", ActionLabel = "no callback" }));
        Assert.ThrowsExactly<ArgumentException>(() => service.Show(new() { Title = "bad", Severity = (DfuiNotificationSeverity)99 }));
        using var bad = Build(configure: options => options.MaxVisible = 0);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => bad.Services.GetRequiredService<IDfuiNotificationService>());
        using var badInterval = Build(configure: options => options.ExpiryScanInterval = TimeSpan.FromTicks(1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => badInterval.Services.GetRequiredService<IDfuiNotificationService>());
    }

#if WINDOWS
    [TestMethod]
    public async Task NativeNotificationCallbacksUseAttachedDispatcher()
    {
        using var host = Build();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        dispatcher.Attach(controller.DispatcherQueue);
        var service = host.Services.GetRequiredService<IDfuiNotificationService>();
        using var window = service.AttachWindow("native", dispatcher);
        await host.StartAsync();
        try
        {
            int uiThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            var observed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            window.Changed += (_, _) => observed.TrySetResult(Environment.CurrentManagedThreadId);
            int actionThread = 0;
            var result = await Task.Run(() => service.Show(new() { Title = "native", Duration = null, ActionLabel = "Run",
                Action = _ => { actionThread = Environment.CurrentManagedThreadId; return Task.CompletedTask; } }, "native"));
            Assert.AreEqual(uiThread, await observed.Task.WaitAsync(TimeSpan.FromSeconds(5)));
            Assert.AreEqual(DfuiNotificationActionResult.Completed, await Task.Run(() => window.InvokeActionAsync(result.NotificationId!.Value)));
            Assert.AreEqual(uiThread, actionThread);
        }
        finally { await host.StopAsync(); await controller.ShutdownQueueAsync(); }
    }
#endif

    public sealed class Clock : TimeProvider
    {
        private long _ticks = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).Ticks;
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        public void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
    }
    public class InlineDispatcher : IDfuiDispatcher
    {
        public bool IsAttached => true;
        public bool HasThreadAccess => true;
        public void Attach(DispatcherQueue dispatcherQueue) { }
        public virtual Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) { action(); return Task.CompletedTask; }
        public Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => Task.FromResult(action());
        public virtual Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => action();
    }
    public sealed class QueuedDispatcher : InlineDispatcher
    {
        private readonly ConcurrentQueue<Action> _queue = new();
        public int Count => _queue.Count;
        public override Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Enqueue(() => { try { action(); done.TrySetResult(); } catch (Exception error) { done.TrySetException(error); } });
            return done.Task;
        }
        public override Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Enqueue(async () => { try { await action(); done.TrySetResult(); } catch (Exception error) { done.TrySetException(error); } });
            return done.Task;
        }
        public void Drain() { while (_queue.TryDequeue(out var action)) action(); }
    }
}
