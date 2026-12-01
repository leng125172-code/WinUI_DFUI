using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class MessagingTests
{
    private sealed record Reading(int Value);
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"dfui-messaging-{Guid.NewGuid():N}");

    private HostApplicationBuilder CreateBuilder()
    {
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = Path.Combine(_directory, Guid.NewGuid().ToString("N")));
        return builder;
    }

    [TestCleanup]
    public void CleanUp()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    [TestMethod]
    public async Task HostMessagingIsIdempotentAndScopesStopReceiving()
    {
        var builder = CreateBuilder();
        builder.Services.AddDfuiMessaging().AddDfuiMessaging();
        using var host = builder.Build();
        using var other = CreateBuilder().Build();
        Assert.AreEqual(1, host.Services.GetServices<IDfuiMessageBus>().Count());
        Assert.AreEqual(1, host.Services.GetServices<IMessenger>().Count());
        Assert.AreNotSame(host.Services.GetRequiredService<IMessenger>(), other.Services.GetRequiredService<IMessenger>());
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        int named = 0, ordinary = 0, foreign = 0, activated = 0;
        using var first = bus.CreateScope();
        first.Subscribe<Reading>(_ => ordinary++);
        first.Subscribe<Reading>(_ => named++, "line-a");
        using var second = other.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
        second.Subscribe<Reading>(_ => foreign++);
        await bus.PublishAsync(new Reading(1), "line-a");
        for (int index = 0; index < 12; index++)
        {
            using var activation = bus.CreateScope();
            activation.Subscribe<Reading>(_ => activated++);
            await bus.PublishAsync(new Reading(index));
        }
        await bus.PublishAsync(new Reading(99));
        Assert.AreEqual(1, named);
        Assert.AreEqual(13, ordinary);
        Assert.AreEqual(12, activated);
        Assert.AreEqual(0, foreign);
    }

    [TestMethod]
    public async Task MessageFailuresReachPublisherAndOtherListenersStillRun()
    {
        using var host = CreateBuilder().Build();
        var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
        using var scope = bus.CreateScope();
        int delivered = 0;
        scope.Subscribe<Reading>(_ => throw new InvalidOperationException("message fixture failure"));
        scope.Subscribe<Reading>(_ => delivered++);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => bus.PublishAsync(new Reading(1)));
        Assert.AreEqual(1, delivered);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsExactlyAsync<OperationCanceledException>(() => bus.PublishAsync(new Reading(2), cancellationToken: cancellation.Token));
        Assert.AreEqual(1, delivered);
        host.Dispose();
        await Assert.ThrowsExactlyAsync<ObjectDisposedException>(() => bus.PublishAsync(new Reading(3)));
    }

    [TestMethod]
    public async Task UiMessagesUseDispatcherAndDisposedPagesSkipQueuedCallbacks()
    {
        using var host = CreateBuilder().Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        try
        {
            var bus = host.Services.GetRequiredService<IDfuiMessageBus>();
            int expectedThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            int actualThread = 0;
            using var active = bus.CreateScope();
            active.Subscribe<Reading>(_ => actualThread = Environment.CurrentManagedThreadId, delivery: DfuiMessageDelivery.UiThread);
            await Task.Run(() => bus.PublishAsync(new Reading(1))).WaitAsync(TimeSpan.FromSeconds(5));
            Assert.AreEqual(expectedThread, actualThread);

            using var release = new ManualResetEventSlim();
            var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Task blocked = dispatcher.EnqueueAsync(() =>
            {
                entered.SetResult();
                if (!release.Wait(TimeSpan.FromSeconds(5)))
                    throw new TimeoutException("Fixture release did not arrive.");
            });
            try
            {
                await entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
                int stale = 0;
                using var leaving = bus.CreateScope();
                leaving.Subscribe<Reading>(_ => stale++, delivery: DfuiMessageDelivery.UiThread);
                Task delivery = bus.PublishAsync(new Reading(2));
                Assert.IsFalse(delivery.IsCompleted);
                leaving.Dispose();
                release.Set();
                await delivery.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.AreEqual(0, stale);
            }
            finally
            {
                release.Set();
                await blocked;
            }
        }
        finally { await controller.ShutdownQueueAsync(); }
    }
}
