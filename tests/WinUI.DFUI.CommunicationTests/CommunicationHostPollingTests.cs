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
public sealed class CommunicationHostPollingTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    private static CommunicationReadPlan Plan(string point = "P") => new([new CommunicationReadPoint(point, "fixture-private-address", CommunicationValueKind.Int64, 8)]);
    private static CommunicationPollingDefinition Polling(int index = 0, CommunicationReadPlan? plan = null) => new("D" + index, plan ?? Plan(), new(Interval, ReadTimeout));
    private static async Task Until(Func<bool> condition)
    { using var limit = new CancellationTokenSource(Deadline); while (!condition()) await Task.Delay(1, limit.Token); }

    [TestMethod]
    public async Task DisabledDefaultsRemainColdEvenWhenPollingPlanExists()
    {
        await using var h = new Harness([new()], polling: false, connections: false);
        Assert.AreEqual(0, h.Probe.Constructions); await h.Start();
        Assert.AreEqual(CommunicationSupervisorState.Disabled, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.PollingDisabled, h.Runtime.TrySubscribe(h.Session()).Admission);
    }

    [TestMethod]
    public async Task ConnectionsDoNotImplicitlyActivateConfiguredPolling()
    {
        await using var h = new Harness([new()], polling: false); await h.Start();
        Assert.AreEqual(1, h.Drivers[0].Lifetime.OpenCalls); Assert.AreEqual(0, h.Drivers[0].Reads);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Polling); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    [TestMethod]
    public async Task PollingWithoutConnectionsFailsBeforeFactoryConstruction()
    {
        await using var h = new Harness([new()], connections: false);
        var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        StringAssert.Contains(error.Message, "EnablePolling requires EnableConnections"); Assert.AreEqual(0, h.Probe.Constructions);
    }

    [TestMethod]
    public async Task EnabledPollingRequiresExplicitPlanAndUnknownOrDuplicatePlansFailCold()
    {
        foreach (var mode in new[] { "empty", "unknown", "duplicate" })
        {
            await using var h = new Harness([new()], addPlans: false, extra: o =>
            {
                if (mode == "unknown") o.AddPolling(new("missing", Plan()));
                if (mode == "duplicate") { o.AddPolling(Polling()); o.AddPolling(Polling()); }
            });
            var error = await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
            Assert.IsFalse(error.Message.Contains("fixture-private-address")); Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    [TestMethod]
    public async Task PollingConfigurationRespectsFixedDeviceCapacityAndIdentityValidation()
    {
        var options = new CommunicationOptions(); for (var i = 0; i < 4096; i++) options.AddPolling(Polling(i));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddPolling(Polling(4096)));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition(" D", Plan()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition("D\n0", Plan()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationPollingDefinition("\ud800", Plan()));
        await using var h = new Harness([new(), new()], extra: o => o.MaximumDevices = 1);
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    [TestMethod]
    public async Task WholePollingCatalogueMustFitSharedStreamPointAndIdentityBudgetsBeforeOpening()
    {
        foreach (var limits in new[] { new CommunicationSampleHubOptions(maximumStreams: 1), new(maximumPoints: 1), new(maximumPointIdentityBytes: 5) })
        {
            await using var h = new Harness([new(), new()], extra: o => o.SampleHub = limits);
            await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
        }
    }

    [TestMethod]
    public async Task ImpossibleSampleBatchIdentityBudgetFailsBeforeConnection()
    {
        await using var h = new Harness([new()], addPlans: false, extra: o => o.AddPolling(Polling(plan: new([new CommunicationReadPoint("P", "A", CommunicationValueKind.Int64)], new(maximumPayloadBytes: 1)))));
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    [TestMethod]
    public async Task DistinctModulesAccumulatePollingPlansAndFreezeTheFirstSnapshot()
    {
        CommunicationOptions? original = null; var point = "P";
        await using var h = new Harness([new(), new()], addPlans: false, extra: o => { original = o; o.AddPolling(Polling(plan: Plan(point))); },
            laterModule: o => o.AddPolling(Polling(1)));
        await h.Start(); var configuration = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        Assert.AreEqual(2, configuration.Polling.Count); Assert.AreEqual(2, h.Hub.GetSnapshot().Streams);
        Assert.ThrowsExactly<InvalidOperationException>(() => original!.EnablePolling = false);
        Assert.ThrowsExactly<InvalidOperationException>(() => original!.AddPolling(Polling(2)));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IDictionary<string, CommunicationPollingDefinition>)configuration.Polling).Clear());
        point = "changed";
        Assert.IsTrue(h.Host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName));
        var replacement = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.IsTrue(replacement.Polling[0].Plan.Points.ContainsKey("changed"));
        Assert.IsTrue(configuration.Polling["D0"].Plan.Points.ContainsKey("P"));
        Assert.AreSame(configuration, h.Host.Services.GetRequiredService<CommunicationConfiguration>());
        var sub = h.Subscribe(); h.Drivers[0].ReadGate.Release();
        Assert.AreEqual("P", (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().PointId);
        Assert.AreEqual(2, h.Probe.Constructions); Assert.AreEqual(1, h.Drivers[0].Lifetime.OpenCalls);
    }

    [TestMethod]
    public async Task SupervisorSubscriptionRequiresAllRequiredOwnersReadyAndExactCurrentSession()
    {
        await using var h = new Harness([new(), new(holdOpen: true)]);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        await h.Host.StartAsync(); await h.Drivers[1].Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline); Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        h.Drivers[1].Lifetime.OpenGate.Release(); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession, h.Runtime.TrySubscribe(new("missing", 1, Guid.NewGuid())).Admission);
        var current = h.Session(); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession,
            h.Runtime.TrySubscribe(new(current.DeviceId, current.Generation + 1, Guid.NewGuid())).Admission);
        var sub = h.Subscribe(); h.Drivers[0].ReadGate.Release();
        Assert.AreEqual(current, (await sub.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session);
    }

    [TestMethod]
    public async Task DeviceWithoutPlanRemainsUnpolledAndCannotSubscribe()
    {
        await using var h = new Harness([new(), new()], addPlans: false, extra: o => o.AddPolling(Polling())); await h.Start();
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotSupported, h.Runtime.TrySubscribe(h.Session(1)).Admission);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[1].Polling); Assert.AreEqual(0, h.Drivers[1].Reads);
        Assert.AreEqual(1, h.Hub.GetSnapshot().Streams);
    }

    [TestMethod]
    public async Task HostStopKeepsScopeLeaseAndPermitUntilReadAndCancellationCallbackActuallyEnd()
    {
        var driver = new Fixture(holdCallback: true); await using var h = new Harness([driver]); await h.Start(); var sub = h.Subscribe();
        await driver.ReadGate.Reached.WaitAsync(Deadline); var stop = h.Host.StopAsync(); await driver.CallbackGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals); Assert.AreEqual(1, h.Leases.Count);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Closed, h.Runtime.TrySubscribe(h.Session()).Admission);
        driver.ReadGate.Release(); await driver.ReadReturned.Task.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, driver.Lifetime.StopCalls); Assert.AreEqual(0, h.Probe.FactoryDisposals);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Hub.GetSnapshot().Streams);
        driver.CallbackGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.AreEqual(0, h.Hub.GetSnapshot().Streams); Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions);
        Assert.IsTrue((await sub.ReadAsync().WaitAsync(Deadline)).Completed); Assert.IsTrue(h.Probe.FactoryDisposedSafely);
        Assert.IsFalse(driver.UnsafeStop); Assert.IsFalse(driver.UnsafeDispose);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task RootAsyncDisposeDrainsOwnersBeforeHubAndBudgetRegardlessOfFirstHubResolution(bool hubFirst)
    {
        var driver = new Fixture(holdCallback: true); await using var h = new Harness([driver]);
        if (hubFirst) _ = h.Hub; await h.Start(); var runtime = h.Runtime; var hub = h.Hub; var budget = h.Budget;
        await driver.ReadGate.Reached.WaitAsync(Deadline); h.Disposal = ((IAsyncDisposable)h.Host).DisposeAsync().AsTask();
        await driver.CallbackGate.Reached.WaitAsync(Deadline); driver.ReadGate.Release(); await driver.ReadReturned.Task.WaitAsync(Deadline);
        Assert.IsFalse(h.Disposal.IsCompleted); Assert.IsFalse(hub.GetSnapshot().Closed); Assert.IsFalse(budget.GetSnapshot().Stopping);
        Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals);
        driver.CallbackGate.Release(); await h.Disposal.WaitAsync(Deadline);
        Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.IsTrue(hub.GetSnapshot().Closed); Assert.IsTrue(budget.GetSnapshot().Stopping);
        Assert.AreEqual(0, hub.GetSnapshot().Streams); Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.IsTrue(h.Probe.FactoryDisposedSafely);
    }

    [TestMethod]
    public async Task CancellingSupervisorStopWaitDoesNotLoseAcquisitionOwnership()
    {
        await using var h = new Harness([new()]); await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        using var cancellation = new CancellationTokenSource(); var stop = h.Runtime.StopAsync(cancellation.Token); cancellation.Cancel();
        try { await stop; Assert.Fail("Expected cancelled wait."); } catch (OperationCanceledException) { }
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted); Assert.AreEqual(0, h.Probe.ScopeDisposals); Assert.AreEqual(1, h.Leases.Count);
        h.Drivers[0].ReadGate.Release(); await h.Runtime.Completion.WaitAsync(Deadline); Assert.AreEqual(0, h.Leases.Count);
    }

    [TestMethod]
    public async Task LegacyFactoryRegistrationChargesReadsToSynchronousSubBudget()
    {
        await using var h = new Harness([new(), new(), new()], budget: new(3, 1)); await h.Start();
        await Until(() => h.Budget.GetSnapshot().Waiting == 2);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive);
        Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads));
        var stop = h.Runtime.StopAsync(); h.Release(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads)); Assert.AreEqual(0, h.Budget.GetSnapshot().Waiting);
    }

    [TestMethod]
    public async Task ExplicitReadKindsShareTotalBudgetAndAllowAsyncAlongsideBlockedSync()
    {
        await using var h = new Harness([new(), new(), new()], budget: new(2, 1), readKinds:
            [CommunicationIoKind.SynchronousFallback, CommunicationIoKind.Asynchronous, CommunicationIoKind.SynchronousFallback]);
        await h.Start(); await Until(() => h.Budget.GetSnapshot().Active == 2 && h.Budget.GetSnapshot().Waiting == 1);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); Assert.AreEqual(1, h.Drivers[1].Reads); Assert.AreEqual(2, h.Drivers.Sum(d => d.Reads));
        var stop = h.Runtime.StopAsync(); h.Release(); await stop.WaitAsync(Deadline); Assert.AreEqual(2, h.Drivers.Sum(d => d.Reads));
    }

    [TestMethod]
    public async Task ReadKindMetadataIsIndependentOfCommandKindAndExactRegistrationsDeduplicate()
    {
        await using var h = new Harness([new()], services: services =>
        {
            services.AddDfuiCommunicationSessionFactory<Factory>("fixture:0", "Client", "Memory");
            services.AddDfuiCommunicationSessionFactory(typeof(Factory), "fixture:0", "Client", "Memory", CommunicationIoKind.SynchronousFallback, CommunicationIoKind.SynchronousFallback);
        });
        await h.Start(); Assert.AreEqual(1, h.Probe.Constructions); Assert.AreEqual(1, h.Runtime.GetSnapshot().Devices.Count);
        var services = new ServiceCollection();
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => services.AddDfuiCommunicationSessionFactory<Factory>("fixture", "Client", "Memory", CommunicationIoKind.Asynchronous, (CommunicationIoKind)99));
        Assert.AreEqual(0, services.Count);
    }

    [TestMethod]
    public async Task ConflictingReadKindFailsBeforeConstructingFactory()
    {
        await using var h = new Harness([new()], services: services => services.AddDfuiCommunicationSessionFactory<Factory>("fixture:0", "Client", "Memory", CommunicationIoKind.SynchronousFallback, CommunicationIoKind.Asynchronous));
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync()); Assert.AreEqual(0, h.Probe.Constructions);
    }

    [TestMethod]
    public async Task SupervisorReadWritePathSharesOneSerialGateAndHostCapacity()
    {
        await using var h = new Harness([new()], writes: true); await h.Start(); var driver = h.Drivers[0];
        await driver.ReadGate.Reached.WaitAsync(Deadline); var command = h.Runtime.TryEnqueue(h.Write());
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, command.Admission); Assert.AreEqual(0, driver.Writer.Writes);
        Assert.AreEqual(1, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
        driver.ReadGate.Release(); await driver.Writer.WriteGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(0, driver.ActiveReads); driver.Writer.WriteGate.Release(); await command.Ticket.Completion.WaitAsync(Deadline);
        Assert.IsFalse(driver.ReadWriteOverlap); Assert.AreEqual(0, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
    }

    [TestMethod]
    public async Task ReadFailureRollsBackSiblingsBeforeFailingReadersCallbackDrains()
    {
        var failed = new Fixture(holdCallback: true) { FailRead = true }; var sibling = new Fixture();
        await using var h = new Harness([failed, sibling]); await h.Start();
        await failed.ReadGate.Reached.WaitAsync(Deadline); failed.ReadGate.Release(); await failed.CallbackGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Stopping);
        Assert.IsFalse(h.Runtime.Completion.IsCompleted); Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].HasScope);
        sibling.ReadGate.Release(); await sibling.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Probe.ScopeDisposals == 1); Assert.AreEqual(0, failed.Lifetime.DisposeCalls);
        failed.CallbackGate.Release(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(2, h.Probe.ScopeDisposals);
    }

    [TestMethod]
    public async Task ReadTimeoutStopsTheBatchButDoesNotFreeBlockedDevicesScopeOnAbort()
    {
        await using var h = new Harness([new()]); await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Stopping);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromSeconds(1));
        await h.Drivers[0].Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Leases.Count); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.ScopeDisposals);
        Assert.IsFalse(h.Runtime.Completion.IsCompleted); h.Drivers[0].ReadGate.Release();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    [TestMethod]
    public async Task StopDuringHandshakeCannotPublishStreamOrReadAfterOpenReturns()
    {
        await using var h = new Harness([new(holdOpen: true)]); await h.Host.StartAsync();
        await h.Drivers[0].Lifetime.OpenGate.Reached.WaitAsync(Deadline); var stop = h.Runtime.StopAsync();
        h.Drivers[0].Lifetime.OpenGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsNull(h.Runtime.GetSnapshot().Devices[0].Polling); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    [TestMethod]
    public async Task PageSubscriptionDisposalLeavesHostAcquisitionRunningWithoutReplay()
    {
        await using var h = new Harness([new()]); await h.Start(); var sub = h.Subscribe(); await sub.DisposeAsync(); h.Drivers[0].ReadGate.Release();
        await Until(() => h.Hub.GetSnapshot().UnobservedSamples == 1);
        Assert.AreEqual(1L, h.Hub.GetSnapshot().UnobservedSamples); Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions);
        var next = h.Subscribe(); var pending = next.ReadAsync(); Assert.IsFalse(pending.IsCompleted); h.Clock.Advance(Interval);
        Assert.AreEqual(1L, (await pending.WaitAsync(Deadline)).Samples.Single().Sequence); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
    }

    [TestMethod]
    public async Task PollingWaitUsesRemainingIntervalAfterRead()
    {
        await using var h = new Harness([new()]);
        await h.Start();
        await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers[0].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(40));
        h.Drivers[0].ReadGate.Release();
        await Until(() => h.Drivers[0].ActiveReads == 0 &&
            h.Runtime.GetSnapshot().Devices[0].Polling?.PublishedBatches == 1);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(60)).WaitAsync(Deadline);
        Assert.AreEqual(1, h.Drivers[0].Reads);
        Assert.AreEqual(0, h.Drivers[0].ActiveReads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(59));
        Assert.AreEqual(1, h.Drivers[0].Reads);
        h.Clock.Advance(TimeSpan.FromMilliseconds(1));
        await Until(() => h.Drivers[0].Reads == 2);
    }

    [TestMethod]
    public async Task IndependentHostsHaveSeparateHubBudgetsAndExactSessionFences()
    {
        await using var a = new Harness([new()]); await using var b = new Harness([new()]); await a.Start(); await b.Start();
        Assert.AreNotSame(a.Hub, b.Hub); Assert.AreNotSame(a.Budget, b.Budget); Assert.AreNotEqual(a.Session(), b.Session());
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession, b.Runtime.TrySubscribe(a.Session()).Admission);
        var sub = a.Subscribe(); a.Drivers[0].ReadGate.Release(); await sub.ReadAsync().WaitAsync(Deadline);
        await a.Host.StopAsync().WaitAsync(Deadline); Assert.AreEqual(0, a.Hub.GetSnapshot().Streams); Assert.AreEqual(1, b.Hub.GetSnapshot().Streams);
        Assert.IsFalse(b.Runtime.Completion.IsCompleted);
    }

    [TestMethod]
    public async Task ConfiguredUnreadableSessionFailsHostStartupAndActuallyReleasesItsScope()
    {
        await using var h = new Harness([new() { SupportsRead = false }]); await h.Host.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.IsTrue(h.Runtime.GetSnapshot().Devices[0].Owner!.Failures.Contains(CommunicationSessionFailure.ReadNotSupported));
        Assert.AreEqual(0, h.Drivers[0].Reads); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(1, h.Probe.ScopeDisposals); Assert.AreEqual(0, h.Leases.Count);
    }

    [TestMethod]
    public async Task RuntimeHubCollisionRollsBackOwnerWithoutRemovingAnUnrelatedStream()
    {
        await using var h = new Harness([new()]); var manual = h.Hub.TryCreateStream(new("D0", 1, Guid.NewGuid()), ["P"]).Stream!;
        await h.Host.StartAsync(); await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Completion.WaitAsync(Deadline));
        Assert.AreEqual(1, h.Hub.GetSnapshot().Streams); Assert.AreEqual(0, h.Drivers[0].Reads); Assert.AreEqual(1, h.Probe.ScopeDisposals);
        Assert.IsFalse(manual.GetSnapshot().Completed); await manual.DisposeAsync(); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
    }

    [TestMethod]
    public async Task ConcurrentSubscriptionsAndStopLeaveNoReadersOrReservedBuffersBehind()
    {
        await using var h = new Harness([new()], extra: o => o.SampleHub = new(maximumSubscriptionsPerStream: 64));
        await h.Start(); await h.Drivers[0].ReadGate.Reached.WaitAsync(Deadline);
        var runtime = h.Runtime; var session = h.Session();
        var registrations = Enumerable.Range(0, 64).Select(_ => Task.Run(() => runtime.TrySubscribe(session, new(2, 64)))).ToArray();
        var stop = runtime.StopAsync(); var results = await Task.WhenAll(registrations).WaitAsync(Deadline);
        Assert.IsTrue(results.All(r => r.Admission is CommunicationSampleSubscriptionAdmission.Created or CommunicationSampleSubscriptionAdmission.Closed));
        var readers = results.Where(r => r.Subscription is not null).Select(r => r.Subscription!.ReadAsync()).ToArray();
        h.Drivers[0].ReadGate.Release(); await stop.WaitAsync(Deadline);
        Assert.IsTrue((await Task.WhenAll(readers).WaitAsync(Deadline)).All(r => r.Completed));
        Assert.AreEqual(0, h.Hub.GetSnapshot().Subscriptions); Assert.AreEqual(0L, h.Hub.GetSnapshot().ReservedBufferBytes);
    }

    [TestMethod]
    public async Task DeclaringAsyncCommandsThroughLegacyOverloadDoesNotMisclassifyReads()
    {
        await using var h = new Harness([new(), new()], budget: new(2, 1), legacyCommandAsync: true); await h.Start();
        await Until(() => h.Budget.GetSnapshot().Waiting == 1);
        Assert.AreEqual(1, h.Budget.GetSnapshot().SynchronousActive); Assert.AreEqual(1, h.Drivers.Sum(d => d.Reads));
    }

    private sealed class Harness : IAsyncDisposable
    {
        private bool _started;
        public Harness(Fixture[] drivers, bool polling = true, bool connections = true, bool writes = false,
            bool addPlans = true, CommunicationIoBudgetOptions? budget = null, CommunicationIoKind[]? readKinds = null,
            Action<CommunicationOptions>? extra = null, Action<CommunicationOptions>? laterModule = null, Action<IServiceCollection>? services = null,
            bool legacyCommandAsync = false)
        {
            Drivers = drivers; Probe = new(drivers);
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe); builder.Services.AddSingleton<TimeProvider>(Clock); builder.Services.AddScoped<Sentinel>();
            for (var i = 0; i < drivers.Length; i++)
                if (readKinds is null && legacyCommandAsync) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory", CommunicationIoKind.Asynchronous);
                else if (readKinds is null) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory");
                else builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory", CommunicationIoKind.SynchronousFallback, readKinds[i]);
            builder.Services.AddDfuiCommunication(o =>
            {
                o.EnableConnections = connections; o.EnableWrites = writes; o.EnablePolling = polling;
                o.SessionOptions = new(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(1)); o.IoBudget = budget ?? new();
                for (var i = 0; i < drivers.Length; i++)
                {
                    o.AddDevice(new("D" + i, "模拟" + i, "fixture:" + i, null, CommunicationResourceIdentity.Named("memory", "D" + i)));
                    if (addPlans) o.AddPolling(Polling(i));
                }
                extra?.Invoke(o);
            });
            if (laterModule is not null) builder.Services.AddDfuiCommunication(laterModule); services?.Invoke(builder.Services);
            Host = builder.Build();
        }
        public IHost Host { get; }
        public Probe Probe { get; }
        public Fixture[] Drivers { get; }
        public ManualCommunicationTimeProvider Clock { get; } = new();
        public Task? Disposal { get; set; }
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        public CommunicationSessionId Session(int index = 0) => Runtime.GetSnapshot().Devices[index].Session;
        public async Task Start() { await Host.StartAsync(); _started = true; await Runtime.Ready.WaitAsync(Deadline); }
        public CommunicationSampleSubscription Subscribe(int index = 0)
        { var result = Runtime.TrySubscribe(Session(index)); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        public CommunicationWriteRequest Write() => new(Session(), Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        public void Release()
        { foreach (var driver in Drivers) { driver.ReadGate.Release(); driver.CallbackGate.Release(); driver.Writer.WriteGate.Release(); driver.Lifetime.OpenGate.Release(); } }
        public async ValueTask DisposeAsync()
        {
            Release(); if (Disposal is not null) { await Disposal.WaitAsync(Deadline); return; }
            // Also covers tests that start via Host directly; don't re-run startup validation.
            if (_started || Probe.Constructions != 0)
                try { await Host.StopAsync().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        }
    }

    public sealed class Probe(Fixture[] drivers)
    {
        public Fixture[] Drivers { get; } = drivers;
        public int Constructions, FactoryDisposals, ScopeDisposals;
        public bool FactoryDisposedSafely = true;
    }
    public sealed class Sentinel(Probe probe) : IDisposable
    { public void Dispose() => Interlocked.Increment(ref probe.ScopeDisposals); }
    public sealed class Factory : ICommunicationSessionFactory, IDisposable
    {
        private readonly Probe _probe;
        private Fixture? _driver;
        public Factory(Probe probe, Sentinel sentinel) { _probe = probe; _ = sentinel; Interlocked.Increment(ref probe.Constructions); }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
        {
            _driver = _probe.Drivers[int.Parse(definition.DeviceId.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture)];
            return _driver.SupportsRead ? _driver : _driver.Writer;
        }
        public void Dispose()
        {
            if (_driver is { } d && (d.ActiveReads != 0 || d.Callbacks != 0 || d.Lifetime.DisposeCalls != 1)) _probe.FactoryDisposedSafely = false;
            Interlocked.Increment(ref _probe.FactoryDisposals);
        }
    }
    public sealed class Fixture : ICommunicationSessionLifetime, ICommunicationReadExecutor, ICommunicationWriteExecutor
    {
        private int _reads, _activeReads, _callbacks;
        private readonly bool _holdCallback;
        public Fixture(bool holdOpen = false, bool holdCallback = false)
        { _holdCallback = holdCallback; Writer = new(new() { HoldWrite = true, Lifetime = new() { HoldOpen = holdOpen } }); }
        public ControlledWriteSession Writer { get; }
        public ControlledSessionLifetime Lifetime => Writer.Lifetime;
        public Gate ReadGate { get; } = new();
        public Gate CallbackGate { get; } = new();
        public TaskCompletionSource ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Reads => Volatile.Read(ref _reads);
        public int ActiveReads => Volatile.Read(ref _activeReads);
        public int Callbacks => Volatile.Read(ref _callbacks);
        public bool FailRead { get; init; }
        public bool SupportsRead { get; init; } = true;
        public bool UnsafeStop { get; private set; }
        public bool UnsafeDispose { get; private set; }
        public bool ReadWriteOverlap { get; private set; }
        public Task Stopped => Writer.Stopped;
        public Task OpenAsync(CancellationToken token) => Writer.OpenAsync(token);
        public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken token)
        {
            var sequence = Interlocked.Increment(ref _reads) - 1; Interlocked.Increment(ref _activeReads);
            ReadWriteOverlap |= Writer.ActiveWrites != 0;
            if (_holdCallback) token.UnsafeRegister(_ =>
            {
                Interlocked.Increment(ref _callbacks);
                try { CallbackGate.WaitAsync().GetAwaiter().GetResult(); }
                finally { Interlocked.Decrement(ref _callbacks); }
            }, null);
            try
            {
                await ReadGate.WaitAsync(); if (FailRead) throw new InvalidOperationException("fixture-sensitive-read");
                return new(session, plan.Points.Keys.Select(p => new CommunicationSample(session, p, sequence,
                    CommunicationQuality.Good, CommunicationValue.FromInt64(42), DateTimeOffset.UnixEpoch)), plan.Limits);
            }
            finally { Interlocked.Decrement(ref _activeReads); ReadReturned.TrySetResult(); }
        }
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        { ReadWriteOverlap |= ActiveReads != 0; return Writer.ExecuteAsync(attempt, token); }
        public void RequestAbort() => Writer.RequestAbort();
        public Task StopAsync(CancellationToken token) { UnsafeStop |= ActiveReads != 0 || Callbacks != 0; return Writer.StopAsync(token); }
        public ValueTask DisposeAsync() { UnsafeDispose |= ActiveReads != 0 || Callbacks != 0; return Writer.DisposeAsync(); }
    }
    public sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Reached => _reached.Task;
        public void Release() => _release.TrySetResult();
        public Task WaitAsync() { _reached.TrySetResult(); return _release.Task; }
    }
}
