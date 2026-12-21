// ============================================================================
// 文件名称 / File Name   : RuntimeTaskTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 RuntimeTask 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for RuntimeTask.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对后台任务与进度。
//                          Checks background tasks and progress using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#pragma warning disable CA2007 // Test assertions intentionally run on their calling test context.
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 RuntimeTask 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for RuntimeTask.</para>
/// </summary>
[TestClass]
public sealed class RuntimeTaskTests
{
    private static IHost Build(Action<IServiceCollection>? register = null, Action<DfuiTaskOptions>? configure = null)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton<Probe>();
        builder.Services.AddScoped<Lease>();
        builder.Services.AddDfuiTasks(configure);
        register?.Invoke(builder.Services);
        return builder.Build();
    }

    private static Task Wait(Task task) => task.WaitAsync(TimeSpan.FromSeconds(5));
    private static Task<DfuiTaskSnapshot> Complete(DfuiTaskHandle handle) => handle.Completion.WaitAsync(TimeSpan.FromSeconds(5));

    /// <summary>
    /// 验证 RuntimeTaskTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Runtime Task Registration Is Idempotent And Host Local by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeTaskRegistrationIsIdempotentAndHostLocal()
    {
        using var first = Build(services => services.AddDfuiTask<ImmediateTask>("work").AddDfuiTask<ImmediateTask>("work").AddDfuiTasks());
        using var second = Build(services => services.AddDfuiTask<ImmediateTask>("work"));
        var tasks = first.Services.GetRequiredService<IDfuiTaskService>();
        Assert.AreEqual(1, first.Services.GetServices<IDfuiTaskService>().Count());
        Assert.ThrowsExactly<InvalidOperationException>(() => tasks.Enqueue("work"));
        await first.StartAsync();
        await second.StartAsync();
        try
        {
            var handle = tasks.Enqueue("work");
            Assert.AreEqual(DfuiTaskState.Succeeded, (await Complete(handle)).State);
            Assert.AreEqual(1, first.Services.GetRequiredService<Probe>().Disposed);
            Assert.IsNull(second.Services.GetRequiredService<IDfuiTaskService>().GetSnapshot(handle.ExecutionId));
            Assert.ThrowsExactly<KeyNotFoundException>(() => tasks.Enqueue("missing"));
        }
        finally { await first.StopAsync(); await second.StopAsync(); }
        Assert.ThrowsExactly<InvalidOperationException>(() => tasks.Enqueue("work"));
    }

    /// <summary>
    /// 验证 RuntimeTaskTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Runtime Task Definitions Reject Conflicts Without Mutating Services by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void RuntimeTaskDefinitionsRejectConflictsWithoutMutatingServices()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDfuiTask<ImmediateTask>("work");
        var original = services.ToArray();
        Assert.ThrowsExactly<InvalidOperationException>(() => services.AddDfuiTask<FailureTask>("work"));
        Assert.ThrowsExactly<InvalidOperationException>(() => services.AddDfuiTask<ImmediateTask>("work", 2));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => services.AddDfuiTask<ImmediateTask>("other", 0));
        CollectionAssert.AreEqual(original, services.ToArray());
        using var host = Build(configure: options => options.EventCapacity = 0);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => host.Services.GetRequiredService<IDfuiTaskService>());
    }

    /// <summary>
    /// 在 RuntimeTask 场景下核对 <c>probe.Disposed</c>，期望结果为 <c>4</c>。
    /// <para>Checks that Runtime Queue Limits Concurrency And Skips Blocked Definitions by comparing <c>probe.Disposed</c> with <c>4</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeQueueLimitsConcurrencyAndSkipsBlockedDefinitions()
    {
        using var host = Build(services => services.AddDfuiTask<BlockingTask>("a").AddDfuiTask<BlockingTask>("b"),
            options => { options.QueueCapacity = 2; options.MaxConcurrency = 2; });
        await host.StartAsync();
        var probe = host.Services.GetRequiredService<Probe>();
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        try
        {
            var a1 = tasks.Enqueue("a");
            await Wait(probe.FirstEntered.Task);
            var a2 = tasks.Enqueue("a");
            var b1 = tasks.Enqueue("b");
            await Wait(probe.SecondEntered.Task);
            Assert.AreEqual(DfuiTaskState.Queued, a2.Snapshot.State);
            Assert.AreEqual(DfuiTaskState.Running, b1.Snapshot.State);
            var b2 = tasks.Enqueue("b");
            Assert.ThrowsExactly<InvalidOperationException>(() => tasks.Enqueue("a"));
            Assert.IsTrue(tasks.Cancel(a2.ExecutionId));
            Assert.AreEqual(DfuiTaskState.Canceled, (await Complete(a2)).State);
            var a3 = tasks.Retry(a2.ExecutionId);
            Assert.AreEqual(a2.ExecutionId, a3.Snapshot.RetryOfExecutionId);
            Assert.AreEqual(2, probe.MaximumActive);
            Assert.AreEqual(1, probe.MaximumPerDefinition["a"]);
            probe.Release.TrySetResult();
            foreach (var handle in new[] { a1, b1, b2, a3 })
                Assert.AreEqual(DfuiTaskState.Succeeded, (await Complete(handle)).State);
            Assert.IsTrue(probe.MaximumActive <= 2);
            Assert.IsTrue(probe.MaximumPerDefinition.Values.All(value => value == 1));
            Assert.AreEqual(4, probe.Disposed);
        }
        finally { probe.Release.TrySetResult(); await host.StopAsync(); }
    }

    /// <summary>
    /// 在 RuntimeTask 场景下核对 <c>probe.Disposed</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Runtime Cancellation Does Not Turn Normal Return Into Success by comparing <c>probe.Disposed</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeCancellationDoesNotTurnNormalReturnIntoSuccess()
    {
        using var host = Build(services => services.AddDfuiTask<NonCooperativeTask>("wait"));
        await host.StartAsync();
        var probe = host.Services.GetRequiredService<Probe>();
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        try
        {
            var handle = tasks.Enqueue("wait");
            await Wait(probe.FirstEntered.Task);
            Assert.IsTrue(tasks.Cancel(handle.ExecutionId));
            Assert.IsFalse(tasks.Cancel(handle.ExecutionId));
            Assert.AreEqual(DfuiTaskState.Running, handle.Snapshot.State);
            Assert.IsTrue(handle.Snapshot.CancellationRequested);
            probe.Release.TrySetResult();
            var result = await Complete(handle);
            Assert.AreEqual(DfuiTaskState.Canceled, result.State);
            Assert.AreNotEqual(1d, result.Progress);
            Assert.IsFalse(tasks.Cancel(handle.ExecutionId));
            Assert.AreEqual(1, probe.Disposed);
        }
        finally { probe.Release.TrySetResult(); await host.StopAsync(); }
    }

    /// <summary>
    /// 验证 RuntimeTaskTests 的场景 RuntimeFailureRetryHasIndependentIdentityAndDependencyScope，核对触发条件和可观察结果。
    /// <para>Checks that runtime Failure Retry Has Independent Identity And Dependency Scope.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeFailureRetryHasIndependentIdentityAndDependencyScope()
    {
        using var host = Build(services => services.AddDfuiTask<FailureTask>("retry").AddDfuiTask<UnexpectedCancellationTask>("oce"));
        await host.StartAsync();
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        try
        {
            var first = tasks.Enqueue("retry");
            Assert.AreEqual(DfuiTaskState.Failed, (await Complete(first)).State);
            Assert.Contains("task failure fixture", first.Snapshot.Error!);
            var retry = tasks.Retry(first.ExecutionId);
            var result = await Complete(retry);
            Assert.AreEqual(DfuiTaskState.Succeeded, result.State);
            Assert.AreEqual(first.ExecutionId, result.RetryOfExecutionId);
            Assert.AreNotEqual(first.ExecutionId, result.ExecutionId);
            Assert.AreEqual(DfuiTaskState.Failed, first.Snapshot.State);
            Assert.ThrowsExactly<InvalidOperationException>(() => tasks.Retry(retry.ExecutionId));
            Assert.AreEqual(DfuiTaskState.Failed, (await Complete(tasks.Enqueue("oce"))).State);
            Assert.AreEqual(2, host.Services.GetRequiredService<Probe>().Disposed);
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 在 RuntimeTask 场景下核对 <c>handle.Snapshot.Progress</c>，期望结果为 <c>1d</c>。
    /// <para>Checks that Runtime Progress And Events Remain Ordered When Subscriber Fails by comparing <c>handle.Snapshot.Progress</c> with <c>1d</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 RuntimeProgressAndEventsRemainOrderedWhenSubscriberFails 所要求的操作。 / The current state prevents completion of runtime progress and events remain ordered when subscriber fails.</exception>
    [TestMethod]
    public async Task RuntimeProgressAndEventsRemainOrderedWhenSubscriberFails()
    {
        using var host = Build(services => services.AddDfuiTask<ProgressTask>("progress"));
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        var events = new ConcurrentQueue<DfuiTaskEvent>();
        using var scope = bus.CreateScope();
        scope.Subscribe<DfuiTaskEvent>(events.Enqueue);
        scope.Subscribe<DfuiTaskEvent>(_ => throw new InvalidOperationException("event observer fixture"));
        await host.StartAsync();
        var handle = tasks.Enqueue("progress");
        Assert.AreEqual(DfuiTaskState.Succeeded, (await Complete(handle)).State);
        await host.StopAsync();
        var received = events.ToArray();
        CollectionAssert.AreEqual(new[] { DfuiTaskEventKind.Queued, DfuiTaskEventKind.Started,
            DfuiTaskEventKind.Progress, DfuiTaskEventKind.Progress, DfuiTaskEventKind.Completed }, received.Select(item => item.Kind).ToArray());
        Assert.IsTrue(received.All(item => item.Snapshot.ExecutionId == handle.ExecutionId));
        CollectionAssert.AreEqual(new long[] { 1, 2, 3, 4, 5 }, received.Select(item => item.Snapshot.Revision).ToArray());
        Assert.AreEqual(5L, tasks.FailedEvents);
        var context = host.Services.GetRequiredService<Probe>().Context!;
        Assert.IsFalse(context.ReportProgress(1, "late"));
        Assert.AreEqual(1d, handle.Snapshot.Progress);
    }

    /// <summary>
    /// 在 RuntimeTask 场景下核对 <c>tasks.GetSnapshot(handle.ExecutionId)!.State</c>，期望结果为 <c>DfuiTaskState.Succeeded</c>。
    /// <para>Checks that Slow Task Observers Have Bounded Backlog Without Blocking Execution by comparing <c>tasks.GetSnapshot(handle.ExecutionId)!.State</c> with <c>DfuiTaskState.Succeeded</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SlowTaskObserversHaveBoundedBacklogWithoutBlockingExecution()
    {
        using var host = Build(services => services.AddDfuiTask<ProgressBurstTask>("burst"), options => options.EventCapacity = 1);
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        var probe = host.Services.GetRequiredService<Probe>();
        var observerEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseObserver = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = host.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
        scope.SubscribeAsync<DfuiTaskEvent>(async (_, _) => { observerEntered.TrySetResult(); await releaseObserver.Task; });
        await host.StartAsync();
        try
        {
            var handle = tasks.Enqueue("burst");
            await Wait(observerEntered.Task);
            probe.Release.TrySetResult();
            Assert.AreEqual(DfuiTaskState.Succeeded, (await Complete(handle)).State);
            Assert.IsTrue(tasks.DroppedEvents > 0);
            Assert.AreEqual(DfuiTaskState.Succeeded, tasks.GetSnapshot(handle.ExecutionId)!.State);
            releaseObserver.TrySetResult();
            await host.StopAsync();
        }
        finally { probe.Release.TrySetResult(); releaseObserver.TrySetResult(); }
    }

    /// <summary>
    /// 验证 RuntimeTaskTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Runtime Host Stop Cancels Queued And Active Work And Awaits Scope Disposal by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeHostStopCancelsQueuedAndActiveWorkAndAwaitsScopeDisposal()
    {
        using var host = Build(services => services.AddDfuiTask<CancellableTask>("wait"));
        await host.StartAsync();
        var probe = host.Services.GetRequiredService<Probe>();
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        var active = tasks.Enqueue("wait");
        await Wait(probe.FirstEntered.Task);
        var queued = tasks.Enqueue("wait");
        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(DfuiTaskState.Canceled, (await Complete(active)).State);
        Assert.AreEqual(DfuiTaskState.Canceled, (await Complete(queued)).State);
        Assert.IsNull(queued.Snapshot.StartedAt);
        Assert.AreEqual(1, probe.Disposed);
        Assert.ThrowsExactly<InvalidOperationException>(() => tasks.Enqueue("wait"));
    }

    /// <summary>
    /// 在 RuntimeTask 场景下核对 <c>probe.Disposed</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Runtime Shutdown Deadline Does Not Invent Terminal State by comparing <c>probe.Disposed</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeShutdownDeadlineDoesNotInventTerminalState()
    {
        using var host = Build(services => services.AddDfuiTask<NonCooperativeTask>("wait"));
        await host.StartAsync();
        var probe = host.Services.GetRequiredService<Probe>();
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        var handle = tasks.Enqueue("wait");
        await Wait(probe.FirstEntered.Task);
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
            bool timedOut = false;
            try { await host.StopAsync(deadline.Token); }
            catch (OperationCanceledException) { timedOut = true; }
            Assert.IsTrue(timedOut);
            Assert.AreEqual(DfuiTaskState.Running, handle.Snapshot.State);
            Assert.IsTrue(handle.Snapshot.CancellationRequested);
            Assert.IsFalse(handle.Completion.IsCompleted);
        }
        finally { probe.Release.TrySetResult(); await Complete(handle); }
        Assert.AreEqual(DfuiTaskState.Canceled, handle.Snapshot.State);
        Assert.AreEqual(1, probe.Disposed);
    }

    /// <summary>
    /// 检查 RuntimeTask 场景结束时 <c>timedOut</c> 为真。
    /// <para>Checks that Runtime Event Shutdown Cancels Cooperative Observers. The final condition <c>timedOut</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeEventShutdownCancelsCooperativeObservers()
    {
        using var host = Build(services => services.AddDfuiTask<ImmediateTask>("quick"));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = host.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
        scope.SubscribeAsync<DfuiTaskEvent>(async (_, token) =>
        {
            entered.TrySetResult();
            try { await Task.Delay(Timeout.Infinite, token); }
            finally { if (token.IsCancellationRequested) canceled.TrySetResult(); }
        });
        await host.StartAsync();
        var handle = host.Services.GetRequiredService<IDfuiTaskService>().Enqueue("quick");
        await Complete(handle);
        await Wait(entered.Task);
        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        bool timedOut = false;
        try { await host.StopAsync(deadline.Token); }
        catch (OperationCanceledException) { timedOut = true; }
        Assert.IsTrue(timedOut);
        await Wait(canceled.Task);
    }

    /// <summary>
    /// 验证 RuntimeTaskTests 拒绝不符合约束的输入，预期抛出 KeyNotFoundException。
    /// <para>Checks that Runtime History Eviction And Page Leave Preserve Execution Handles by requiring KeyNotFoundException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RuntimeHistoryEvictionAndPageLeavePreserveExecutionHandles()
    {
        using var host = Build(services => services.AddDfuiTask<NonCooperativeTask>("wait").AddDfuiTask<ImmediateTask>("quick"),
            options => options.HistoryCapacity = 1);
        var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
        using var page = host.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
        page.Subscribe<DfuiTaskEvent>(_ => { });
        await host.StartAsync();
        var probe = host.Services.GetRequiredService<Probe>();
        try
        {
            var active = tasks.Enqueue("wait");
            await Wait(probe.FirstEntered.Task);
            page.Dispose();
            Assert.AreEqual(DfuiTaskState.Running, tasks.GetSnapshot(active.ExecutionId)!.State);
            probe.Release.TrySetResult();
            await Complete(active);
            var quick = tasks.Enqueue("quick");
            await Complete(quick);
            Assert.IsNull(tasks.GetSnapshot(active.ExecutionId));
            Assert.AreEqual(DfuiTaskState.Succeeded, active.Snapshot.State);
            Assert.AreEqual(DfuiTaskState.Succeeded, (await active.Completion).State);
            Assert.AreEqual(1, tasks.GetSnapshots().Count);
            Assert.ThrowsExactly<KeyNotFoundException>(() => tasks.Retry(active.ExecutionId));
        }
        finally { probe.Release.TrySetResult(); await host.StopAsync(); }
    }

    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 Probe 的后台任务与进度。
    /// <para>Isolates background tasks and progress for Probe within RuntimeTaskTests.</para>
    /// </summary>
    public sealed class Probe
    {
        /// <summary>
        /// 供等待方观察 Probe 的 First Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the First Entered milestone in Probe without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource FirstEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Probe 的 Second Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Second Entered milestone in Probe without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource SecondEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供测试端解除等待，以便核对后续状态转换。
        /// <para>Lets the fixture release blocked work and observe subsequent transitions.</para>
        /// </summary>
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 用于 Probe 的 Maximum Per Definition 边界判断，应在分配或执行前核对。
        /// <para>Bounds maximum per definition in Probe. Check it before allocating or starting work.</para>
        /// </summary>
        public ConcurrentDictionary<string, int> MaximumPerDefinition { get; } = new();
        private readonly Dictionary<string, int> _activeByDefinition = [];
        private readonly object _gate = new();
        private int _entered, _active;
        /// <summary>
        /// 用于 Probe 的 Maximum Active 边界判断，应在分配或执行前核对。
        /// <para>Bounds maximum active in Probe. Check it before allocating or starting work.</para>
        /// </summary>
        public int MaximumActive, Disposed, Attempts;
        /// <summary>
        /// 记录 Probe 场景中的 Context，用于核对预期和实际行为。
        /// <para>Captures context for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public DfuiTaskContext? Context;
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 Probe 中核对 Enter 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the enter scenario in Probe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 GetValueOrDefault 的 string 输入。 / string input to GetValueOrDefault.</param>
        public void Enter(string id)
        {
            lock (_gate)
            {
                int active = _activeByDefinition.GetValueOrDefault(id) + 1;
                _activeByDefinition[id] = active;
                MaximumPerDefinition[id] = Math.Max(MaximumPerDefinition.GetValueOrDefault(id), active);
                MaximumActive = Math.Max(MaximumActive, ++_active);
                if (++_entered == 1) FirstEntered.TrySetResult();
                else SecondEntered.TrySetResult();
            }
        }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 Probe 中核对 Leave 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the leave scenario in Probe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 Leave 的 string 输入。 / string input to Leave.</param>
        public void Leave(string id) { lock (_gate) { _active--; _activeByDefinition[id]--; } }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 Lease 的后台任务与进度。
    /// <para>Isolates background tasks and progress for Lease within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class Lease(Probe probe) : IAsyncDisposable
    {
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public async ValueTask DisposeAsync() { await Task.Yield(); Interlocked.Increment(ref probe.Disposed); }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 ImmediateTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for ImmediateTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class ImmediateTask(Lease lease) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 ImmediateTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in ImmediateTask within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(DfuiTaskContext context) { GC.KeepAlive(lease); return Task.CompletedTask; }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 BlockingTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for BlockingTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class BlockingTask(Probe probe, Lease lease) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 BlockingTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in BlockingTask within the supplied test conditions.</para>
        /// </remarks>
        public async Task ExecuteAsync(DfuiTaskContext context)
        {
            GC.KeepAlive(lease);
            probe.Enter(context.DefinitionId);
            try { await probe.Release.Task.WaitAsync(context.CancellationToken); }
            finally { probe.Leave(context.DefinitionId); }
        }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 NonCooperativeTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for NonCooperativeTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class NonCooperativeTask(Probe probe, Lease lease) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 NonCooperativeTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in NonCooperativeTask within the supplied test conditions.</para>
        /// </remarks>
        public async Task ExecuteAsync(DfuiTaskContext context)
        { GC.KeepAlive(lease); probe.FirstEntered.TrySetResult(); await probe.Release.Task; }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 CancellableTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for CancellableTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class CancellableTask(Probe probe, Lease lease) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 CancellableTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in CancellableTask within the supplied test conditions.</para>
        /// </remarks>
        public async Task ExecuteAsync(DfuiTaskContext context)
        { GC.KeepAlive(lease); probe.FirstEntered.TrySetResult(); await Task.Delay(Timeout.Infinite, context.CancellationToken); }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 FailureTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for FailureTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class FailureTask(Probe probe, Lease lease) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 FailureTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in FailureTask within the supplied test conditions.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Increment(ref probe.Attempts) == 1</c>。 / Rejected when a guard holds, including <c>Interlocked.Increment(ref probe.Attempts) == 1</c>.</exception>
        public Task ExecuteAsync(DfuiTaskContext context)
        {
            GC.KeepAlive(lease);
            if (Interlocked.Increment(ref probe.Attempts) == 1) throw new InvalidOperationException("task failure fixture");
            return Task.CompletedTask;
        }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 UnexpectedCancellationTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for UnexpectedCancellationTask within RuntimeTaskTests.</para>
    /// </summary>
    public sealed class UnexpectedCancellationTask : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 UnexpectedCancellationTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in UnexpectedCancellationTask within the supplied test conditions.</para>
        /// </remarks>
        /// <exception cref="OperationCanceledException">操作在完成前被取消。 / The operation was cancelled before completion.</exception>
        public Task ExecuteAsync(DfuiTaskContext context) => throw new OperationCanceledException("unexpected cancellation fixture");
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 ProgressTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for ProgressTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class ProgressTask(Probe probe) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 ProgressTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in ProgressTask within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(DfuiTaskContext context)
        {
            probe.Context = context;
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => context.ReportProgress(double.NaN));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => context.ReportProgress(double.PositiveInfinity));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => context.ReportProgress(-0.1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => context.ReportProgress(1.1));
            context.ReportProgress(0.5, "half");
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => context.ReportProgress(0.4));
            context.ReportProgress(0.9, "almost");
            return Task.CompletedTask;
        }
    }
    /// <summary>
    /// 在 RuntimeTaskTests 中隔离 ProgressBurstTask 的后台任务与进度。
    /// <para>Isolates background tasks and progress for ProgressBurstTask within RuntimeTaskTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    public sealed class ProgressBurstTask(Probe probe) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 ProgressBurstTask 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in ProgressBurstTask within the supplied test conditions.</para>
        /// </remarks>
        public async Task ExecuteAsync(DfuiTaskContext context)
        {
            await probe.Release.Task;
            for (int index = 0; index <= 50; index++) context.ReportProgress(index / 50d);
        }
    }
}
