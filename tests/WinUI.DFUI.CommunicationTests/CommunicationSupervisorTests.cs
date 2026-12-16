using System.Collections.Concurrent;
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
public sealed class CommunicationSupervisorTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);
    private static readonly CommunicationSessionOwnerOptions LongBudgets = new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1));
    private static CommunicationDeviceDefinition Device(string id, string? resource = null) => new(id, "模拟 " + id, "sim:scope", null,
        CommunicationResourceIdentity.Named("memory", resource ?? id));

    private static IHost MakeHost(Probe probe, int devices = 1, int concurrent = 2, bool enabled = true,
        CommunicationSessionOwnerOptions? ownerOptions = null, TimeProvider? clock = null,
        CommunicationResourceLeases? leases = null, Action<CommunicationOptions>? extra = null,
        Action<IServiceCollection>? lateServices = null)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.ClearProviders();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }));
        builder.Services.AddSingleton(probe);
        builder.Services.AddScoped<ScopeSentinel>();
        if (clock is not null) builder.Services.AddSingleton(clock);
        if (leases is not null) builder.Services.AddSingleton(leases);
        builder.Services.AddDfuiCommunicationSessionFactory<ScopedFactory>("sim:scope", "RegisterClient", "Memory");
        builder.Services.AddDfuiCommunication(o =>
        {
            o.EnableConnections = enabled; o.MaximumConcurrentStarts = concurrent; o.SessionOptions = ownerOptions ?? LongBudgets;
            for (var i = 0; i < devices; i++) o.AddDevice(Device("D" + i));
            extra?.Invoke(o);
        });
        lateServices?.Invoke(builder.Services);
        return builder.Build();
    }

    private static async Task Cleanup(IHost host, Probe probe)
    {
        foreach (var session in probe.Sessions.Values)
        { session.OpenGate.Release(); session.StopGate.Release(); session.AbortGate.Release(); session.DisposeGate.Release(); session.CancellationGate.Release(); session.ConfirmStopped(); }
        try { await host.StopAsync().WaitAsync(Budget); } catch (CommunicationSupervisorException) { }
        try
        {
            if (host is IAsyncDisposable disposable) await disposable.DisposeAsync().AsTask().WaitAsync(Budget);
            else host.Dispose();
        }
        catch (CommunicationSupervisorException) { /* Quarantined in-memory failure fixture has no OS resources. */ }
    }

    [TestMethod]
    public async Task DisabledHostDoesNotCreateFactoriesScopesSessionsOrBackgroundStartupWorkers()
    {
        var probe = new Probe(); var host = MakeHost(probe, enabled: false);
        try
        {
            Assert.AreEqual(0, probe.FactoryConstructions);
            await host.StartAsync();
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreEqual(CommunicationSupervisorState.Disabled, runtime.GetSnapshot().State);
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
            Assert.AreEqual(0, runtime.GetSnapshot().PeakConcurrentStarts);
            await host.StopAsync(); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task HostStartReturnsWhileHandshakeIsBlockedAndScopeRemainsUntilActualShutdown()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var probe = new Probe { Create = _ => session };
        var host = MakeHost(probe);
        try
        {
            await host.StartAsync().WaitAsync(Budget); await session.OpenGate.Reached.WaitAsync(Budget);
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            Assert.IsFalse(runtime.Ready.IsCompleted); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(0, probe.ScopeDisposals);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            session.OpenGate.Release(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(CommunicationSupervisorState.Running, runtime.GetSnapshot().State);
            await host.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.AreEqual(0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(probe.DisposedFactorySawOnlyReleasedSessions);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task FixedStartupWorkersBoundActualOpeningAndEachDeviceGetsAnIndependentScope()
    {
        var probe = new Probe { Create = _ => new(new() { HoldOpen = true }) }; var host = MakeHost(probe, devices: 4, concurrent: 2);
        try
        {
            await host.StartAsync(); await probe.WaitForCreations(2).WaitAsync(Budget);
            await Task.WhenAll(probe.Sessions.Values.Select(s => s.OpenGate.Reached)).WaitAsync(Budget);
            Assert.AreEqual(2, probe.Sessions.Count);
            Assert.AreEqual(2, probe.Sessions.Values.Sum(s => s.ActiveOpenCalls));
            probe.Sessions["D0"].OpenGate.Release();
            await probe.WaitForCreations(3).WaitAsync(Budget);
            Assert.AreEqual(3, probe.Sessions.Count); Assert.AreEqual(3, probe.ScopeIdentities.Distinct().Count());
            Assert.AreEqual(0, probe.FactoryDisposals);
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            Assert.AreEqual(2, runtime.GetSnapshot().PeakConcurrentStarts);
        }
        finally { await Cleanup(host, probe); }
        Assert.AreEqual(probe.FactoryConstructions, probe.FactoryDisposals);
        Assert.AreEqual(probe.FactoryConstructions, probe.ScopeDisposals);
    }

    [TestMethod]
    public async Task TimedOutReadyDoesNotReleaseAStartupSlotOrItsScopeWhileOriginalOpenIsStillInFlight()
    {
        var clock = new ManualCommunicationTimeProvider(); var session = new ControlledSessionLifetime(new() { HoldOpen = true });
        var probe = new Probe { Create = _ => session }; var host = MakeHost(probe, devices: 3, concurrent: 1,
            ownerOptions: new(TimeSpan.FromSeconds(3), TimeSpan.Zero), clock: clock);
        try
        {
            await host.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(3));
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Ready.WaitAsync(Budget));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.AreEqual(1, probe.Sessions.Count); Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            Assert.AreEqual(1, runtime.GetSnapshot().ActiveStarts);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, probe.Sessions.Count); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task OneStartupFailureRollsBackTheOtherRequiredDevicesAndRetainsTheFailure()
    {
        var probe = new Probe { Create = id => new(new() { Faults = id == "D1" ? ControlledSessionFaults.Open : ControlledSessionFaults.None }) };
        var host = MakeHost(probe, devices: 3, concurrent: 1);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Ready.WaitAsync(Budget));
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(2, probe.Sessions.Count);
            Assert.IsTrue(probe.Sessions.Values.All(s => s.StopCalls == 1 && s.DisposeCalls == 1));
            Assert.AreEqual(2, probe.ScopeDisposals); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(CommunicationSupervisorState.Faulted, runtime.GetSnapshot().State);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task CancellingHostStopWaitDoesNotDisposeTheDeviceScopeOrReturnFalseReleaseSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            using var caller = new CancellationTokenSource(); var first = runtime.StopAsync(caller.Token);
            await session.StopGate.Reached.WaitAsync(Budget); caller.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await first);
            Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, probe.FactoryDisposals);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            var second = runtime.StopAsync(); session.StopGate.Release(); await second.WaitAsync(Budget);
            Assert.AreEqual(1, probe.ScopeDisposals); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task RootHostAsyncDisposalDrainsScopedDeviceDependenciesAfterACancelledStopWait()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            using var caller = new CancellationTokenSource(); var stop = runtime.StopAsync(caller.Token);
            await session.StopGate.Reached.WaitAsync(Budget); caller.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
            var disposal = ((IAsyncDisposable)host).DisposeAsync().AsTask();
            Assert.IsFalse(disposal.IsCompleted); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(0, probe.ScopeDisposals);
            session.StopGate.Release(); await disposal.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
        }
        finally { session.StopGate.Release(); }
    }

    [TestMethod]
    public async Task UnknownSessionReleaseRetainsItsScopeAndLeaseAndIsNotRetried()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.StoppedSignal });
        var probe = new Probe { Create = _ => session }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.IsTrue(runtime.ResourcesReleased.IsFaulted); Assert.AreEqual(0, probe.ScopeDisposals); Assert.AreEqual(0, probe.FactoryDisposals);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            var state = runtime.GetSnapshot().Devices.Single(); Assert.IsTrue(state.HasLease); Assert.IsTrue(state.HasScope);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(0, probe.ScopeDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task ScopeDisposalFailureKeepsTheLeaseAndDoesNotRepeatPartialScopeDisposal()
    {
        var probe = new Probe { FailFactoryDispose = true }; var host = MakeHost(probe);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(1, probe.Sessions["D0"].DisposeCalls); Assert.AreEqual(1, probe.FactoryDisposals);
            Assert.IsTrue(runtime.ResourcesReleased.IsFaulted); Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(runtime.GetSnapshot().Devices.Single().ScopeDisposalAttempted);
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(1, probe.FactoryDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AForeignLeaseConflictDoesNotReleaseTheOtherOwnersLeaseOrConstructAFactory(bool optional)
    {
        var leases = new CommunicationResourceLeases(); var key = CommunicationResourceIdentity.Named("memory", "D0");
        Assert.IsTrue(leases.TryAcquire(key, new("other", 1, Guid.NewGuid()), out var lease));
        var probe = new Probe(); var host = MakeHost(probe, leases: leases,
            extra: o => { if (optional) o.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional)); });
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(1, leases.Count);
            Assert.IsFalse(lease!.IsReleased); Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { lease!.Dispose(); await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task DistinctHostsHaveIndependentScopesLeasesAndConnectionIdentities()
    {
        var firstProbe = new Probe(); var secondProbe = new Probe(); var first = MakeHost(firstProbe); var second = MakeHost(secondProbe);
        try
        {
            await first.StartAsync(); await second.StartAsync();
            var a = first.Services.GetRequiredService<CommunicationSupervisor>(); var b = second.Services.GetRequiredService<CommunicationSupervisor>();
            await Task.WhenAll(a.Ready, b.Ready).WaitAsync(Budget);
            Assert.AreNotEqual(a.GetSnapshot().Devices[0].Session.ConnectionId, b.GetSnapshot().Devices[0].Session.ConnectionId);
            await first.StopAsync(); Assert.AreEqual(0, secondProbe.FactoryDisposals); Assert.AreEqual(0, secondProbe.Sessions["D0"].StopCalls);
            Assert.AreEqual(1, second.Services.GetRequiredService<CommunicationResourceLeases>().Count);
        }
        finally { await Cleanup(first, firstProbe); await Cleanup(second, secondProbe); }
    }

    [TestMethod]
    public async Task NormalizedDuplicateResourcesFailBeforeAnyFactoryOrSessionIsCreated()
    {
        var probe = new Probe(); var host = MakeHost(probe, devices: 0, extra: o =>
        {
            o.AddDevice(new("A", "A", "sim:scope", null, CommunicationResourceIdentity.TcpClient("EXAMPLE.COM.", 502)));
            o.AddDevice(new("B", "B", "sim:scope", null, CommunicationResourceIdentity.TcpClient("example.com", 502)));
        });
        try
        {
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
        }
        // Host rejected configuration before constructing its hosted-service list; only dispose.
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    [TestMethod]
    public async Task ZeroDeviceActivationAndRepeatedCoreRegistrationAreValidAndHaveOneSupervisor()
    {
        var probe = new Probe(); var host = MakeHost(probe, devices: 0);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            Assert.AreSame(runtime, host.Services.GetRequiredService<CommunicationSupervisor>());
            Assert.AreEqual(0, probe.FactoryConstructions); await host.StopAsync();
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public void RootSingletonFactoriesAreRejectedInsteadOfPretendingChildScopesCanKeepThemAlive()
    {
        var services = new ServiceCollection(); services.AddSingleton<ScopedFactory>();
        Assert.ThrowsExactly<ArgumentException>(() => services.AddDfuiCommunicationSessionFactory<ScopedFactory>("sim", "Client", "Memory"));
    }

    [TestMethod]
    public async Task LaterModuleCannotReplaceAScopedFactoryWithARootSingletonAndBypassStartupValidation()
    {
        // Factory delegates are opaque to ValidateOnBuild; the communication guard must catch it.
        var probe = new Probe(); var host = MakeHost(probe, lateServices: services => services.AddSingleton<ScopedFactory>(
            provider => new(provider.GetRequiredService<Probe>(), provider.GetRequiredService<ScopeSentinel>())));
        try
        {
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => host.StartAsync());
            Assert.AreEqual(0, probe.FactoryConstructions); Assert.AreEqual(0, probe.Sessions.Count);
        }
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task FactoryResolutionFailureReleasesPartiallyConstructedScopeAndDoesNotCopyItsException(bool optional)
    {
        var probe = new Probe { FailFactoryConstruction = true }; var host = MakeHost(probe,
            extra: o => { if (optional) o.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional)); });
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
            var failure = await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSupervisorFailure.FactoryResolutionFailed, failure.Failure);
            Assert.IsNull(failure.InnerException); Assert.IsFalse(failure.ToString().Contains("fixture-sensitive", StringComparison.Ordinal));
            Assert.AreEqual(1, probe.FactoryConstructions); Assert.AreEqual(0, probe.FactoryDisposals); Assert.AreEqual(1, probe.ScopeDisposals);
            Assert.AreEqual(0, probe.Sessions.Count); Assert.AreEqual(0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnexpectedTransportTerminationAfterReadyStopsSiblingsAndDrainsTheirActualCalls(bool faultedSignal)
    {
        var probe = new Probe { Create = id => new(new() { HoldStop = id == "D1" }) }; var host = MakeHost(probe, devices: 2);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Budget);
            if (faultedSignal) probe.Sessions["D0"].FailStopped(); else probe.Sessions["D0"].ConfirmStopped();
            await probe.Sessions["D1"].StopGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.IsFalse(runtime.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, probe.Sessions["D1"].DisposeCalls);
            probe.Sessions["D1"].StopGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(async () => await runtime.Completion.WaitAsync(Budget));
            Assert.IsTrue(runtime.GetSnapshot().Devices[0].Owner!.Failures.Contains(CommunicationSessionFailure.TransportStoppedUnexpectedly));
            Assert.AreEqual(1, probe.Sessions["D1"].DisposeCalls);
            Assert.AreEqual(!faultedSignal, runtime.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(faultedSignal ? 1 : 0, host.Services.GetRequiredService<CommunicationResourceLeases>().Count);
            Assert.AreEqual(faultedSignal ? 1 : 2, probe.ScopeDisposals);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public void CanonicalResourceIdentityNormalizesKnownAliasesWithoutResolvingDnsOrOpeningPorts()
    {
        Assert.AreEqual(CommunicationResourceIdentity.TcpClient("EXAMPLE.COM.", 502), CommunicationResourceIdentity.TcpClient("example.com", 502));
        Assert.AreEqual(CommunicationResourceIdentity.TcpClient("::ffff:127.0.0.1", 502), CommunicationResourceIdentity.TcpClient("127.0.0.1", 502));
        Assert.AreEqual(CommunicationResourceIdentity.UdpClient("[::1]", 9600), CommunicationResourceIdentity.UdpClient("0:0:0:0:0:0:0:1", 9600));
        Assert.AreEqual(CommunicationResourceIdentity.SerialPort(@"\\.\com001"), CommunicationResourceIdentity.SerialPort("COM1"));
        Assert.AreNotEqual(CommunicationResourceIdentity.TcpClient("127.0.0.1", 502), CommunicationResourceIdentity.TcpListener("127.0.0.1", 502));
        Assert.AreEqual("/dev/ttyUSB0", CommunicationResourceIdentity.SerialPort("/dev/ttyUSB0").Address);
        Assert.ThrowsExactly<ArgumentException>(() => CommunicationResourceIdentity.TcpClient("user:password@example.com", 502));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommunicationResourceIdentity.TcpClient("example.com", 0));
    }

    [TestMethod]
    public void ResourceGroupsAreAcquiredAtomicallyAndOldReleaseCannotRemoveANewOwnersLease()
    {
        var table = new CommunicationResourceLeases(); var a = CommunicationResourceIdentity.Named("memory", "A"); var b = CommunicationResourceIdentity.Named("memory", "B");
        var owner = new CommunicationSessionId("one", 1, Guid.NewGuid());
        Assert.IsTrue(table.TryAcquire(b, owner, out var existing));
        Assert.IsFalse(table.TryAcquireAll([a, b], new("two", 1, Guid.NewGuid()), out var failed));
        Assert.AreEqual(0, failed.Count); Assert.AreEqual(1, table.Count);
        Assert.IsTrue(table.TryAcquire(a, owner, out var first)); first!.Dispose();
        Assert.IsTrue(table.TryAcquire(a, new("three", 1, Guid.NewGuid()), out var newer)); first.Dispose();
        Assert.AreEqual(2, table.Count); Assert.IsFalse(newer!.IsReleased);
        existing!.Dispose(); newer.Dispose(); Assert.AreEqual(0, table.Count);
        var definition = CommunicationDeviceDefinition.ForResources("dev", "dev", "cap", [a, b]);
        Assert.AreEqual(2, definition.Resources.Count);
    }

    public sealed class Probe
    {
        public Func<string, ControlledSessionLifetime> Create { get; init; } = _ => new();
        public ConcurrentDictionary<string, ControlledSessionLifetime> Sessions { get; } = new(StringComparer.Ordinal);
        public ConcurrentBag<Guid> ScopeIdentities { get; } = [];
        public int FactoryConstructions, FactoryDisposals, ScopeDisposals;
        public bool FailFactoryDispose { get; init; }
        public bool FailFactoryConstruction { get; init; }
        public bool DisposedFactorySawOnlyReleasedSessions = true;
        private readonly object _gate = new();
        private readonly List<(int Count, TaskCompletionSource Signal)> _waiters = [];
        public Task WaitForCreations(int count)
        {
            lock (_gate) { if (Sessions.Count >= count) return Task.CompletedTask; var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); _waiters.Add((count, signal)); return signal.Task; }
        }
        public void Created()
        {
            lock (_gate) foreach (var waiter in _waiters.Where(w => Sessions.Count >= w.Count).ToArray()) { _waiters.Remove(waiter); waiter.Signal.TrySetResult(); }
        }
    }
    public sealed class ScopeSentinel(Probe probe) : IDisposable
    {
        public Guid Id { get; } = Guid.NewGuid();
        public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals);
    }
    public sealed class ScopedFactory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe; private ControlledSessionLifetime? _session;
        public ScopedFactory(Probe probe, ScopeSentinel sentinel)
        {
            _probe = probe; Interlocked.Increment(ref probe.FactoryConstructions); probe.ScopeIdentities.Add(sentinel.Id);
            if (probe.FailFactoryConstruction) throw new InvalidOperationException("fixture-sensitive-factory-construction");
        }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        { _session = _probe.Create(definition.DeviceId); _probe.Sessions[definition.DeviceId] = _session; _probe.Created(); return _session; }
        public void Dispose()
        {
            if (_session is not null && (_session.DisposeCalls != 1 || _session.ActiveOpenCalls != 0 || _session.ActiveStopCalls != 0)) _probe.DisposedFactorySawOnlyReleasedSessions = false;
            Interlocked.Increment(ref _probe.FactoryDisposals);
            if (_probe.FailFactoryDispose) throw new InvalidOperationException("fixture-sensitive-factory-message");
        }
    }
}
