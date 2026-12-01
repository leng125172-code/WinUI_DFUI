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

    [TestCleanup]
    public void CleanUp()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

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

    public sealed record Reading(int Value);
    public sealed class State
    {
        public ConcurrentBag<(Guid Lease, int Thread)> Readings { get; } = [];
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Disposals;
    }
    public sealed class Lease(State state) : IAsyncDisposable
    {
        public Guid Id { get; } = Guid.NewGuid();
        public ValueTask DisposeAsync()
        {
            Interlocked.Increment(ref state.Disposals);
            return ValueTask.CompletedTask;
        }
    }
    public sealed class RecordingHandler(State state, Lease lease) : IDfuiMessageHandler<Reading>
    {
        public Task HandleAsync(Reading message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            state.Readings.Add((lease.Id, Environment.CurrentManagedThreadId));
            return Task.CompletedTask;
        }
    }
    public sealed class BlockingHandler(State state, Lease lease) : IDfuiMessageHandler<Reading>
    {
        public async Task HandleAsync(Reading message, CancellationToken cancellationToken)
        {
            state.Readings.Add((lease.Id, Environment.CurrentManagedThreadId));
            state.Entered.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }
    }
    public sealed class FirstModule : IDfuiModule
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<State>();
            services.AddScoped<Lease>();
            services.AddDfuiMessageHandler<Reading, RecordingHandler>("line-a");
        }
    }
    public sealed class SecondModule : IDfuiModule
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDfuiModule<FirstModule>();
            services.AddDfuiMessageHandler<Reading, RecordingHandler>("line-a");
        }
    }
    public sealed class BrokenModule : IDfuiModule
    {
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton<State>();
            throw new InvalidOperationException("module fixture failure");
        }
    }
    public sealed class CircularModule : IDfuiModule
    {
        public void ConfigureServices(IServiceCollection services) => services.AddDfuiModule<CircularModule>();
    }
}
