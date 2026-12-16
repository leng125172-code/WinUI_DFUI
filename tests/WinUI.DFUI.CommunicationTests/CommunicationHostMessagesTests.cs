using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationHostMessagesTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], DateTimeOffset.UnixEpoch);

    [TestMethod]
    public async Task MessageConfigurationStaysColdUntilExplicitlyEnabled()
    {
        await using (var h = new Harness(new(), messages: false, connections: false))
        {
            await h.StartHost();
            Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
            Assert.AreEqual(0, h.Probe.Constructions);
            Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new("D0", 1, Guid.NewGuid())));
        }
        await using (var h = new Harness(new(), messages: false))
        {
            await h.Start();
            Assert.AreEqual(1, h.Probe.Constructions);
            Assert.IsFalse(h.Driver.ReceiveStarted.IsCompleted);
            Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Messages);
            Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(h.Session));
        }
    }

    [TestMethod]
    public async Task InvalidMessageCatalogueAndAggregateCapacityFailBeforeFactoryConstruction()
    {
        foreach (var mode in new[] { "connections", "empty", "unknown", "duplicate", "budget" })
        {
            await using var h = new Harness(new(), messages: true, connections: mode != "connections",
                addDefinition: mode != "empty", extra: options =>
                {
                    if (mode == "unknown") options.AddMessageReceiver(new("unknown"));
                    if (mode == "duplicate") options.AddMessageReceiver(new("D0"));
                    if (mode == "budget") options.MaximumMessageReservedBytes = 1;
                });
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    [TestMethod]
    public void MessageConfigurationEnforcesFixedCountValidIdentityAndBudgetBounds()
    {
        var options = new CommunicationOptions();
        for (var index = 0; index < 4096; index++) options.AddMessageReceiver(new("D" + index));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddMessageReceiver(new("overflow")));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition(" D0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition("D\n0"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationMessageDefinition("\ud800"));
    }

    [TestMethod]
    public async Task SupervisorReadsOnlyCurrentReadyMessageSessionAndPreservesSnapshot()
    {
        await using var h = new Harness(new());
        var before = h.Session;
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(before));
        await h.Start();
        var session = h.Session;
        Assert.AreEqual(1, h.Probe.Constructions);
        await h.Driver.ReceiveStarted.WaitAsync(Deadline);
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new(session.DeviceId, session.Generation + 1, Guid.NewGuid())));
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(new("unknown", 1, Guid.NewGuid())));
        h.Driver.Send(Message(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()), 0));
        h.Driver.Send(Message(session, 0));
        var read = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(session, read.Session);
        Assert.AreEqual(1, read.Messages.Count);
        Assert.AreEqual(0L, read.Messages[0].Sequence);
        Assert.AreEqual(1L, h.Runtime.GetSnapshot().Devices[0].Messages!.RejectedWrongSession);
        var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.IsTrue(configuration.EnableMessages);
        Assert.AreEqual(1, configuration.Messages.Count);
        Assert.AreEqual(67_108_864L, configuration.MaximumMessageReservedBytes);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationMessageDefinition>)configuration.Messages).Clear());
    }

    [TestMethod]
    public async Task HostStopRetainsScopeAndLeaseUntilOriginalMessageEnumeratorReturns()
    {
        var driver = new MessageDriver(holdReceive: true);
        await using var h = new Harness(driver);
        await h.Start();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        var session = h.Session;
        var stop = h.Host.StopAsync();
        await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted);
        Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(0, driver.Lifetime.StopCalls);
        Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
        Assert.ThrowsExactly<InvalidOperationException>(() => h.Runtime.ReadMessagesAsync(session));
        driver.AllowReceive();
        await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(1, driver.Lifetime.StopCalls);
        Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        Assert.IsTrue(h.Probe.FactoryDisposedSafely);
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].Messages!.Disposed);
    }

    [TestMethod]
    public async Task MessageStartupGateKeepsReadyPendingWhileEarlyDeliveryEntersBoundedInbox()
    {
        var driver = new GatedMessageDriver();
        await using var h = new Harness(driver);
        await h.StartHost();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        var session = h.Session;
        driver.Send(Message(session, 1));
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        driver.AllowStartup();
        await h.Runtime.Ready.WaitAsync(Deadline);
        var read = await h.Runtime.ReadMessagesAsync(session).WaitAsync(Deadline);
        Assert.AreEqual(1, read.Messages.Count);
        Assert.AreEqual(1L, read.Messages[0].Sequence);
    }

    [TestMethod]
    public async Task StopBeforeMessageStartupGateCompletesReleasesOriginalReceiveWorker()
    {
        var driver = new GatedMessageDriver();
        await using var h = new Harness(driver);
        await h.StartHost();
        await driver.ReceiveStarted.WaitAsync(Deadline);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        await h.Host.StopAsync().WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, driver.Lifetime.StopCalls);
        Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
    }

    [TestMethod]
    public async Task TransportFailureWhileMessageGateIsPendingCannotPublishReady()
    {
        var driver = new FaultingGatedMessageDriver();
        var session = new CommunicationSessionId("D0", 1, Guid.NewGuid());
        var definition = new CommunicationDeviceDefinition("D0", "message fixture", "fixture:message",
            null, CommunicationResourceIdentity.Named("memory", "gate-fault-D0"));
        var owner = CommunicationSessionOwner.CreateWithMessages(
            new DirectFactory(driver), definition, session, new(stopGracePeriod: TimeSpan.Zero),
            null, null, null, null, new(new(maximumMessages: 4)));
        try
        {
            await owner.StartAsync();
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.ReportFailure(CommunicationFailureKind.Unknown);
            driver.AllowStartup();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(
                () => owner.Ready.WaitAsync(Deadline));
            await owner.ResourcesReleased.WaitAsync(Deadline);
            Assert.IsFalse(owner.Ready.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().Faults.Any(fault =>
                fault.Failure == CommunicationSessionFailure.TransportReportedFailure &&
                fault.Kind == CommunicationFailureKind.Unknown));
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync(); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        public Harness(MessageDriver driver, bool messages = true, bool connections = true,
            bool addDefinition = true, Action<CommunicationOptions>? extra = null)
        {
            Driver = driver; Probe = new(driver);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe);
            builder.Services.AddScoped<Sentinel>();
            builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:message", "Client", "Memory");
            builder.Services.AddDfuiCommunication(options =>
            {
                options.EnableConnections = connections;
                options.EnableMessages = messages;
                options.SessionOptions = new(stopGracePeriod: TimeSpan.Zero);
                options.AddDevice(new("D0", "message fixture", "fixture:message", null, CommunicationResourceIdentity.Named("memory", "messages-D0")));
                if (addDefinition) options.AddMessageReceiver(new("D0"));
                extra?.Invoke(options);
            });
            Host = builder.Build();
        }
        public IHost Host { get; }
        public Probe Probe { get; }
        public MessageDriver Driver { get; }
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        public CommunicationSessionId Session => Runtime.GetSnapshot().Devices[0].Session;
        public async Task StartHost() { await Host.StartAsync(); _started = true; }
        public async Task Start() { await StartHost(); await Runtime.Ready.WaitAsync(Deadline); }
        public async ValueTask DisposeAsync()
        {
            Driver.AllowReceive();
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); }
                catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSupervisorException) { }
        }
    }

    public sealed class Probe(MessageDriver driver)
    {
        public MessageDriver Driver { get; } = driver;
        public int Constructions, ScopeDisposals;
        public bool FactoryDisposedSafely = true;
    }
    public sealed class Sentinel(Probe probe) : IDisposable
    { public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals); }
    public sealed class Factory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe;
        public Factory(Probe probe, Sentinel sentinel)
        { _probe = probe; _ = sentinel; Interlocked.Increment(ref probe.Constructions); }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
            => _probe.Driver;
        public void Dispose()
        {
            if (_probe.Driver.Lifetime.DisposeCalls != 1) _probe.FactoryDisposedSafely = false;
        }
    }

    private sealed class DirectFactory(MessageDriver driver) : ICommunicationSessionFactory
    {
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition,
            CommunicationSessionId session) => driver;
    }

    public class GatedMessageDriver : MessageDriver, ICommunicationMessageStartupGate
    {
        private readonly TaskCompletionSource _startup = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void AllowStartup() => _startup.TrySetResult();
        public Task WaitForMessageReadyAsync(CancellationToken cancellationToken) =>
            _startup.Task.WaitAsync(cancellationToken);
    }

    public sealed class FaultingGatedMessageDriver : GatedMessageDriver, ICommunicationSessionFaultSource
    {
        private readonly TaskCompletionSource<CommunicationFailureKind> _failure =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<CommunicationFailureKind> Failure => _failure.Task;
        public void ReportFailure(CommunicationFailureKind kind) => _failure.TrySetResult(kind);
    }

    public class MessageDriver : ICommunicationSessionLifetime, ICommunicationMessageReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private readonly TaskCompletionSource _receiveGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _receiveStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public MessageDriver(bool holdReceive = false)
        { if (!holdReceive) AllowReceive(); }
        public ControlledSessionLifetime Lifetime { get; } = new();
        public Task ReceiveStarted => _receiveStarted.Task;
        public Task Stopped => Lifetime.Stopped;
        public void AllowReceive() => _receiveGate.TrySetResult();
        public void Send(CommunicationMessageEnvelope message) => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        public Task OpenAsync(CancellationToken cancellationToken) => Lifetime.OpenAsync(cancellationToken);
        public void RequestAbort() => Lifetime.RequestAbort();
        public Task StopAsync(CancellationToken cancellationToken) => Lifetime.StopAsync(cancellationToken);
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();
        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            _receiveStarted.TrySetResult();
            await _receiveGate.Task.ConfigureAwait(false);
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
