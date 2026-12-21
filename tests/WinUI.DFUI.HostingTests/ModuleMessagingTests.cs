// ============================================================================
// 文件名称 / File Name   : ModuleMessagingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ModuleMessaging 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ModuleMessaging.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将 HostingTests 的实际输出与场景预期比对。
//                          Compare the observed HostingTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Modules;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ModuleMessaging 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ModuleMessaging.</para>
/// </summary>
[TestClass]
public sealed class ModuleMessagingTests
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"dfui-modules-{Guid.NewGuid():N}");

    private HostApplicationBuilder CreateBuilder()
    {
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = _directory);
        return builder;
    }

    /// <summary>
    /// 在 ModuleMessagingTests 中核对 Clean Up 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the clean up scenario in ModuleMessagingTests within the supplied test conditions.</para>
    /// </summary>
    [TestCleanup]
    public void CleanUp()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    /// <summary>
    /// 在 ModuleMessaging 场景下核对 <c>state.Readings.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Modules Share Idempotent Handlers And Dispose Each Delivery Scope by comparing <c>state.Readings.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ModulesShareIdempotentHandlersAndDisposeEachDeliveryScope()
    {
        var builder = CreateBuilder();
        builder.Services.AddDfuiModule<FirstModule>().AddDfuiModule<SecondModule>().AddDfuiModule<FirstModule>();
        using var host = builder.Build();
        var state = host.Services.GetRequiredService<State>();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        await bus.PublishAsync(new Reading(0), "line-a");
        Assert.AreEqual(0, state.Readings.Count);
        await host.StartAsync();
        try
        {
            await bus.PublishAsync(new Reading(1), "line-a");
            await bus.PublishAsync(new Reading(2), "line-a");
            await bus.PublishAsync(new Reading(3), "other");
            Assert.AreEqual(2, state.Readings.Count);
            Assert.AreEqual(2, state.Readings.Select(row => row.Lease).Distinct().Count());
            Assert.AreEqual(2, state.Disposals);
        }
        finally { await host.StopAsync(); }
        await bus.PublishAsync(new Reading(4), "line-a");
        Assert.AreEqual(2, state.Readings.Count);
    }

    /// <summary>
    /// 在 ModuleMessaging 场景下核对 <c>services.ToArray()</c>，期望结果为 <c>original</c>。
    /// <para>Checks that Failed And Circular Module Configuration Preserves Original Services by comparing <c>services.ToArray()</c> with <c>original</c>.</para>
    /// </summary>
    [TestMethod]
    public void FailedAndCircularModuleConfigurationPreservesOriginalServices()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddSingleton(new State());
        var original = services.ToArray();
        Assert.ThrowsExactly<InvalidOperationException>(() => services.AddDfuiModule<BrokenModule>());
        CollectionAssert.AreEqual(original, services.ToArray());
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => services.AddDfuiModule<CircularModule>());
        Assert.Contains("Circular", error.Message);
        CollectionAssert.AreEqual(original, services.ToArray());
    }

    /// <summary>
    /// 在 ModuleMessaging 场景下核对 <c>services.ToArray()</c>，期望结果为 <c>original</c>。
    /// <para>Checks that Conflicting Handler Modes Fail Before Changing Registrations by comparing <c>services.ToArray()</c> with <c>original</c>.</para>
    /// </summary>
    [TestMethod]
    public void ConflictingHandlerModesFailBeforeChangingRegistrations()
    {
        IServiceCollection services = new ServiceCollection();
        services.AddDfuiMessageHandler<Reading, RecordingHandler>("line-a");
        var original = services.ToArray();
        Assert.ThrowsExactly<InvalidOperationException>(() => services.AddDfuiMessageHandler<Reading, RecordingHandler>(
            "line-a", DfuiMessageDelivery.UiThread));
        CollectionAssert.AreEqual(original, services.ToArray());
    }

    /// <summary>
    /// 在 ModuleMessaging 场景下核对 <c>state.Disposals</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Host Stop Cancels Handlers And Waits For Their Dependency Scope Disposal by comparing <c>state.Disposals</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostStopCancelsHandlersAndWaitsForTheirDependencyScopeDisposal()
    {
        var builder = CreateBuilder();
        builder.Services.AddSingleton<State>();
        builder.Services.AddScoped<Lease>();
        builder.Services.AddDfuiMessageHandler<Reading, BlockingHandler>();
        using var host = builder.Build();
        await host.StartAsync();
        var state = host.Services.GetRequiredService<State>();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        var delivery = bus.PublishAsync(new Reading(1));
        await state.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.IsFalse(delivery.IsCompleted);
        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(5));
        bool canceled = false;
        try { await delivery; }
        catch (OperationCanceledException) { canceled = true; }
        Assert.IsTrue(canceled);
        Assert.AreEqual(1, state.Disposals);
        await bus.PublishAsync(new Reading(2));
        Assert.AreEqual(1, state.Disposals);
    }

    /// <summary>
    /// 验证 ModuleMessagingTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Async Message Scopes Await Completion And Propagate Async Failure by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 AsyncMessageScopesAwaitCompletionAndPropagateAsyncFailure 所要求的操作。 / The current state prevents completion of async message scopes await completion and propagate async failure.</exception>
    [TestMethod]
    public async Task AsyncMessageScopesAwaitCompletionAndPropagateAsyncFailure()
    {
        using var host = CreateBuilder().Build();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        using var scope = bus.CreateScope();
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        scope.SubscribeAsync<Reading>(async (_, _) =>
        {
            await released.Task;
            throw new InvalidOperationException("async handler fixture");
        });
        Task publication = bus.PublishAsync(new Reading(1));
        Assert.IsFalse(publication.IsCompleted);
        released.SetResult();
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => publication);
    }

    /// <summary>
    /// 在 ModuleMessaging 场景下核对 <c>state.Readings.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Di Handlers Begin On Configured Ui Dispatcher And Remain Host Local by comparing <c>state.Readings.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DiHandlersBeginOnConfiguredUiDispatcherAndRemainHostLocal()
    {
        var builder = CreateBuilder();
        builder.Services.AddSingleton<State>();
        builder.Services.AddScoped<Lease>();
        builder.Services.AddDfuiMessageHandler<Reading, RecordingHandler>(delivery: DfuiMessageDelivery.UiThread);
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        await host.StartAsync();
        try
        {
            int thread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
            await Task.Run(() => bus.PublishAsync(new Reading(1))).WaitAsync(TimeSpan.FromSeconds(5));
            var state = host.Services.GetRequiredService<State>();
            Assert.AreEqual(thread, state.Readings.Single().Thread);
            using var other = CreateBuilder().Build();
            await other.Services.GetRequiredService<IDfuiMessageBus>().PublishAsync(new Reading(2));
            Assert.AreEqual(1, state.Readings.Count);
        }
        finally
        {
            await host.StopAsync();
            await controller.ShutdownQueueAsync();
        }
    }

    /// <summary>
    /// 将 ModuleMessagingTests 的相关字段作为一组传递，保留同一次调用的上下文。
    /// <para>Carries related ModuleMessagingTests fields together for a single invocation.</para>
    /// </summary>
    /// <param name="Value">本次调用的 Value 输入，按 int 约定处理。 / int input for value in this operation.</param>
    public sealed record Reading(int Value);
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 State 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for State within ModuleMessagingTests.</para>
    /// </summary>
    public sealed class State
    {
        /// <summary>
        /// 记录 State 场景中的 Readings，用于核对预期和实际行为。
        /// <para>Captures readings for comparing expected and observed behavior in State.</para>
        /// </summary>
        public ConcurrentBag<(Guid Lease, int Thread)> Readings { get; } = [];
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 记录 State 场景中的 Disposals，用于核对预期和实际行为。
        /// <para>Captures disposals for comparing expected and observed behavior in State.</para>
        /// </summary>
        public int Disposals;
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 Lease 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for Lease within ModuleMessagingTests.</para>
    /// </summary>
    /// <param name="state">本次调用的 state 输入，按 State 约定处理。 / State input for state in this operation.</param>
    public sealed class Lease(State state) : IAsyncDisposable
    {
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref state.Disposals);
            return ValueTask.CompletedTask;
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 RecordingHandler 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for RecordingHandler within ModuleMessagingTests.</para>
    /// </summary>
    /// <param name="state">本次调用的 state 输入，按 State 约定处理。 / State input for state in this operation.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class RecordingHandler(State state, Lease lease) : IDfuiMessageHandler<Reading>
    {
        /// <summary>
        /// 在 RecordingHandler 中核对 Handle 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the handle scenario in RecordingHandler within the supplied test conditions.</para>
        /// </summary>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task HandleAsync(Reading message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            state.Readings.Add((lease.Id, Environment.CurrentManagedThreadId));
            return Task.CompletedTask;
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 BlockingHandler 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for BlockingHandler within ModuleMessagingTests.</para>
    /// </summary>
    /// <param name="state">本次调用的 state 输入，按 State 约定处理。 / State input for state in this operation.</param>
    /// <param name="lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
    public sealed class BlockingHandler(State state, Lease lease) : IDfuiMessageHandler<Reading>
    {
        /// <summary>
        /// 在 BlockingHandler 中核对 Handle 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the handle scenario in BlockingHandler within the supplied test conditions.</para>
        /// </summary>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task HandleAsync(Reading message, CancellationToken cancellationToken)
        {
            state.Readings.Add((lease.Id, Environment.CurrentManagedThreadId));
            state.Entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 FirstModule 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for FirstModule within ModuleMessagingTests.</para>
    /// </summary>
    public sealed class FirstModule : IDfuiModule
    {
        /// <summary>
        /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
        /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
        /// </summary>
        /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<State>();
            services.AddScoped<Lease>();
            services.AddDfuiMessageHandler<Reading, RecordingHandler>("line-a");
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 SecondModule 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for SecondModule within ModuleMessagingTests.</para>
    /// </summary>
    public sealed class SecondModule : IDfuiModule
    {
        /// <summary>
        /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
        /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
        /// </summary>
        /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDfuiModule<FirstModule>();
            services.AddDfuiMessageHandler<Reading, RecordingHandler>("line-a");
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 BrokenModule 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for BrokenModule within ModuleMessagingTests.</para>
    /// </summary>
    public sealed class BrokenModule : IDfuiModule
    {
        /// <summary>
        /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
        /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
        /// </summary>
        /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
        /// <exception cref="InvalidOperationException">当前状态无法完成 ConfigureServices 所要求的操作。 / The current state prevents completion of configure services.</exception>
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<State>();
            throw new InvalidOperationException("module fixture failure");
        }
    }
    /// <summary>
    /// 在 ModuleMessagingTests 中隔离 CircularModule 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for CircularModule within ModuleMessagingTests.</para>
    /// </summary>
    public sealed class CircularModule : IDfuiModule
    {
        /// <summary>
        /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
        /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
        /// </summary>
        /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
        public void ConfigureServices(IServiceCollection services) => services.AddDfuiModule<CircularModule>();
    }
}
