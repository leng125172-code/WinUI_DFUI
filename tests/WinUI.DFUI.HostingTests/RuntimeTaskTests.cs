#pragma warning disable CA2007 // Test assertions intentionally run on their calling test context.
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.HostingTests;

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

    public sealed class Probe
    {
        public TaskCompletionSource FirstEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource SecondEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ConcurrentDictionary<string, int> MaximumPerDefinition { get; } = new();
        private readonly Dictionary<string, int> _activeByDefinition = [];
        private readonly object _gate = new();
        private int _entered, _active;
        public int MaximumActive, Disposed, Attempts;
        public DfuiTaskContext? Context;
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
        public void Leave(string id) { lock (_gate) { _active--; _activeByDefinition[id]--; } }
    }
    public sealed class Lease(Probe probe) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() { await Task.Yield(); Interlocked.Increment(ref probe.Disposed); }
    }
    public sealed class ImmediateTask(Lease lease) : IDfuiTask
    {
        public Task ExecuteAsync(DfuiTaskContext context) { GC.KeepAlive(lease); return Task.CompletedTask; }
    }
    public sealed class BlockingTask(Probe probe, Lease lease) : IDfuiTask
    {
        public async Task ExecuteAsync(DfuiTaskContext context)
        {
            GC.KeepAlive(lease);
            probe.Enter(context.DefinitionId);
            try { await probe.Release.Task.WaitAsync(context.CancellationToken); }
            finally { probe.Leave(context.DefinitionId); }
        }
    }
    public sealed class NonCooperativeTask(Probe probe, Lease lease) : IDfuiTask
    {
        public async Task ExecuteAsync(DfuiTaskContext context)
        { GC.KeepAlive(lease); probe.FirstEntered.TrySetResult(); await probe.Release.Task; }
    }
    public sealed class CancellableTask(Probe probe, Lease lease) : IDfuiTask
    {
        public async Task ExecuteAsync(DfuiTaskContext context)
        { GC.KeepAlive(lease); probe.FirstEntered.TrySetResult(); await Task.Delay(Timeout.Infinite, context.CancellationToken); }
    }
    public sealed class FailureTask(Probe probe, Lease lease) : IDfuiTask
    {
        public Task ExecuteAsync(DfuiTaskContext context)
        {
            GC.KeepAlive(lease);
            if (Interlocked.Increment(ref probe.Attempts) == 1) throw new InvalidOperationException("task failure fixture");
            return Task.CompletedTask;
        }
    }
    public sealed class UnexpectedCancellationTask : IDfuiTask
    {
        public Task ExecuteAsync(DfuiTaskContext context) => throw new OperationCanceledException("unexpected cancellation fixture");
    }
    public sealed class ProgressTask(Probe probe) : IDfuiTask
    {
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
    public sealed class ProgressBurstTask(Probe probe) : IDfuiTask
    {
        public async Task ExecuteAsync(DfuiTaskContext context)
        {
            await probe.Release.Task;
            for (int index = 0; index <= 50; index++) context.ReportProgress(index / 50d);
        }
    }
}
