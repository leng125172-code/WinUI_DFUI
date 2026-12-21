// ============================================================================
// 文件名称 / File Name   : NotificationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Notification 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Notification.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对通知分发与显示。
//                          Checks notification delivery and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 Notification 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Notification.</para>
/// </summary>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>service.Show(Persistent()).Status</c>，期望结果为 <c>DfuiNotificationStatus.Stopped</c>。
    /// <para>Checks that Notifications Reject Missing Windows And Remain Host Local by comparing <c>service.Show(Persistent()).Status</c> with <c>DfuiNotificationStatus.Stopped</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 验证 NotificationTests 的场景 NotificationQueueRejectsOverflowAndExpiresOnlyAfterDisplay，核对触发条件和可观察结果。
    /// <para>Checks that notification Queue Rejects Overflow And Expires Only After Display.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>service.GetSnapshots().Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Notification History Is Bounded And Closed Window Does Not Forward by comparing <c>service.GetSnapshots().Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 Notification 场景结束时 <c>window.GetSnapshots().Single(item =&gt; item.Id == failed).ActionAvailable</c> 为假。
    /// <para>Checks that Notification Actions Are Single Flight And Failures Are Observable. The final condition <c>window.GetSnapshots().Single(item =&gt; item.Id == failed).ActionAvailable</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 NotificationActionsAreSingleFlightAndFailuresAreObservable 所要求的操作。 / The current state prevents completion of notification actions are single flight and failures are observable.</exception>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>window.GetSnapshots().Single().State</c>，期望结果为 <c>DfuiNotificationState.WindowClosed</c>。
    /// <para>Checks that Queued Window Callbacks Are Suppressed After Detach by comparing <c>window.GetSnapshots().Single().State</c> with <c>DfuiNotificationState.WindowClosed</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>window.GetSnapshots().Single().State</c>，期望结果为 <c>DfuiNotificationState.ActionCanceled</c>。
    /// <para>Checks that Notification Caller Cancellation Skips Undispatched Action by comparing <c>window.GetSnapshots().Single().State</c> with <c>DfuiNotificationState.ActionCanceled</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>first.GetSnapshots().Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Notification History Eviction Refreshes Other Open Window by comparing <c>first.GetSnapshots().Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>await action</c>，期望结果为 <c>DfuiNotificationActionResult.Canceled</c>。
    /// <para>Checks that Notification Stop Deadline Still Tracks Started Action by comparing <c>await action</c> with <c>DfuiNotificationActionResult.Canceled</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>service.Show(Persistent()).Status</c>，期望结果为 <c>DfuiNotificationStatus.Stopped</c>。
    /// <para>Checks that Notification Host Stop Cancels Actions And Preserves Host Stopped State by comparing <c>service.Show(Persistent()).Status</c> with <c>DfuiNotificationStatus.Stopped</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 Notification 场景下核对 <c>window.GetSnapshots().Count</c>，期望结果为 <c>100</c>。
    /// <para>Checks that Notification Observers Are Coalesced And Isolate Exceptions by comparing <c>window.GetSnapshots().Count</c> with <c>100</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 NotificationObserversAreCoalescedAndIsolateExceptions 所要求的操作。 / The current state prevents completion of notification observers are coalesced and isolate exceptions.</exception>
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
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(Enumerable.Range(0, 100).Select(i => Task.Run(() => service.Show(Persistent(i.ToString()), "main"))));
            await Until(() => dispatcher.Count > 0);
            Assert.AreEqual(1, dispatcher.Count);
            dispatcher.Drain();
            Assert.AreEqual(1, observed);
            Assert.AreEqual(100, window.GetSnapshots().Count);
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 验证 NotificationTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Notification Validation Rejects Invalid Contracts by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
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
    /// <summary>
    /// 在 Notification 场景下核对 <c>actionThread</c>，期望结果为 <c>uiThread</c>。
    /// <para>Checks that Native Notification Callbacks Use Attached Dispatcher by comparing <c>actionThread</c> with <c>uiThread</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 NotificationTests 中隔离 Clock 的通知分发与显示。
    /// <para>Isolates notification delivery and display for Clock within NotificationTests.</para>
    /// </summary>
    public sealed class Clock : TimeProvider
    {
        private long _ticks = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero).Ticks;
        /// <inheritdoc />
        /// <remarks>
        /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
        /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
        /// </remarks>
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        /// <summary>
        /// 在 Clock 中核对 Advance 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the advance scenario in Clock within the supplied test conditions.</para>
        /// </summary>
        /// <param name="duration">本次处理的 duration 字节区间，不得超出可用长度。 / Byte range for duration, bounded by the available length.</param>
        public void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
    }
    /// <summary>
    /// 在 NotificationTests 中隔离 InlineDispatcher 的通知分发与显示。
    /// <para>Isolates notification delivery and display for InlineDispatcher within NotificationTests.</para>
    /// </summary>
    public class InlineDispatcher : IDfuiDispatcher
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
        /// <param name="dispatcherQueue">传给 Attach 的 DispatcherQueue 输入。 / DispatcherQueue input to Attach.</param>
        public void Attach(DispatcherQueue dispatcherQueue) { }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public virtual Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) { action(); return Task.CompletedTask; }
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
        public Task<T> EnqueueAsync<T>(Func<T> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => Task.FromResult(action());
        /// <summary>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </summary>
        /// <param name="action">本次调用使用的 action 委托，由调用方提供。 / Caller-provided delegate for action.</param>
        /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public virtual Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) => action();
    }
    /// <summary>
    /// 在 NotificationTests 中隔离 QueuedDispatcher 的通知分发与显示。
    /// <para>Isolates notification delivery and display for QueuedDispatcher within NotificationTests.</para>
    /// </summary>
    public sealed class QueuedDispatcher : InlineDispatcher
    {
        private readonly ConcurrentQueue<Action> _queue = new();
        /// <summary>
        /// 供 QueuedDispatcher 核对 Count 的当前观测值，并发更新后应重新读取。
        /// <para>Observed count in QueuedDispatcher. Read again after concurrent updates.</para>
        /// </summary>
        public int Count => _queue.Count;
        /// <inheritdoc />
        /// <remarks>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </remarks>
        public override Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Enqueue(() => { try { action(); done.TrySetResult(); } catch (Exception error) { done.TrySetException(error); } });
            return done.Task;
        }
        /// <inheritdoc />
        /// <remarks>
        /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
        /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
        /// </remarks>
        public override Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _queue.Enqueue(async () => { try { await action(); done.TrySetResult(); } catch (Exception error) { done.TrySetException(error); } });
            return done.Task;
        }
        /// <summary>
        /// 在 QueuedDispatcher 中核对 Drain 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the drain scenario in QueuedDispatcher within the supplied test conditions.</para>
        /// </summary>
        public void Drain() { while (_queue.TryDequeue(out var action)) action(); }
    }
}
