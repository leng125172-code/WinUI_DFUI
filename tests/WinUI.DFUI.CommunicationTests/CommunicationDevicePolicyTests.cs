using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;
using Attempt = WinUI.DFUI.CommunicationTests.CommunicationHostReconnectTests.Attempt;
using Harness = WinUI.DFUI.CommunicationTests.CommunicationHostReconnectTests.Harness;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationDevicePolicyTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static void OptionalFirst(CommunicationOptions options) => options.AddDevicePolicy(new("D0", CommunicationDeviceRequirement.Optional));
    private static async Task Until(Func<bool> predicate)
    { using var timeout = new CancellationTokenSource(Deadline); while (!predicate()) await Task.Delay(1, timeout.Token); }
    private static CommunicationWriteRequest Write(Harness h, int index = 1) => new(h.Session(index), Guid.NewGuid(), "fixture-actor", null,
        [KeyValuePair.Create("P", CommunicationValue.FromInt64(7))]);
    private static async Task AssertHealthyWrite(Harness h, int index = 1)
    {
        h.Attempts[index][0].Writer.WriteGate.Release(); var submission = h.Runtime.TryEnqueue(Write(h, index));
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, submission.Admission);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, (await submission.Ticket.Completion.WaitAsync(Deadline)).Progress["P"].Stage);
    }
    private static void AssertDegraded(Harness h)
    {
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(0, h.Runtime.GetSnapshot().Failures.Count); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
        Assert.AreEqual(0, h.Attempts[1][0].Lifetime.StopCalls);
    }

    [TestMethod]
    public void PolicyInputAndMetadataCapacityAreBoundedAndNoIoIsEnabled()
    {
        Assert.AreEqual(CommunicationDeviceRequirement.Required, new CommunicationDevicePolicy("D").Requirement);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy(" D"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy("\ud800"));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationDevicePolicy("D\n"));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationDevicePolicy("D", (CommunicationDeviceRequirement)99));
        var options = new CommunicationOptions(); for (var i = 0; i < 4096; i++) options.AddDevicePolicy(new("D" + i));
        Assert.ThrowsExactly<ArgumentException>(() => options.AddDevicePolicy(new("overflow")));
        Assert.IsFalse(options.EnableConnections); Assert.IsFalse(options.EnablePolling); Assert.IsFalse(options.EnableWrites);
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("duplicate")]
    [DataRow("conflicting")]
    public async Task InvalidPolicyConfigurationFailsBeforeFactoryConstruction(string kind)
    {
        await using var h = new Harness([[new()]], reconnect: false, extra: o =>
        {
            o.AddDevicePolicy(new(kind == "unknown" ? "missing" : "D0", CommunicationDeviceRequirement.Optional));
            if (kind != "unknown") o.AddDevicePolicy(new("D0", kind == "conflicting" ? CommunicationDeviceRequirement.Required : CommunicationDeviceRequirement.Optional));
        });
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task FirstPolicySnapshotSurvivesMonitorEviction()
    {
        var runs = 0;
        await using var h = new Harness([[new()], [new()]], reconnect: false, connections: false, extra: o =>
        { runs++; o.AddDevicePolicy(new("D0", runs == 1 ? CommunicationDeviceRequirement.Optional : CommunicationDeviceRequirement.Required)); });
        h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>();
        await h.Host.StartAsync(); var config = h.Host.Services.GetRequiredService<CommunicationConfiguration>();
        var original = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, config.DevicePolicies["D0"].Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Required, h.Device(1).Requirement);
        Assert.ThrowsExactly<InvalidOperationException>(() => original.AddDevicePolicy(new("D1")));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<CommunicationDevicePolicy>)original.DevicePolicies).Clear());
        h.Host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName);
        var recreated = h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
        Assert.AreEqual(CommunicationDeviceRequirement.Required, recreated.DevicePolicies.Single().Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, config.DevicePolicies["D0"].Requirement);
        Assert.AreEqual(CommunicationDeviceRequirement.Optional, h.Device().Requirement); Assert.AreEqual(0, h.Probe.Constructions);
    }

    [TestMethod]
    public async Task MissingPolicyKeepsRequiredFailureRollbackBehavior()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.LicenseDenied)], [new()]], reconnect: false);
        await h.Host.StartAsync(); await h.Failed(); Assert.AreEqual(CommunicationDeviceRequirement.Required, h.Device().Requirement);
        Assert.AreEqual(CommunicationSupervisorState.Faulted, h.Runtime.GetSnapshot().State); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown, false)]
    [DataRow(CommunicationFailureKind.LicenseDenied, false)]
    [DataRow(CommunicationFailureKind.AuthorizationDenied, false)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration, false)]
    [DataRow(CommunicationFailureKind.TransientTransport, false)]
    [DataRow(CommunicationFailureKind.TransientTransport, true)]
    public async Task SafeOptionalStartupFailureDoesNotStopRequiredDeviceAndRemainsVisible(CommunicationFailureKind kind, bool factoryFailure)
    {
        var failed = factoryFailure ? new Attempt { FactoryFailure = kind } : new Attempt(kind);
        await using var h = new Harness([[failed], [new()]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.IsFalse(h.Device().HasLease); Assert.IsFalse(h.Device().HasScope); Assert.AreEqual(1, failed.ScopeAttempts);
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == kind)); Assert.AreEqual(0, h.Device().RetriesUsed);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        await AssertHealthyWrite(h); await h.Host.StopAsync().WaitAsync(Deadline);
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Leases.Count);
    }

    [TestMethod]
    public async Task RequiredDevicesStartFirstEvenWhenHeldOptionalIsConfiguredFirstAndOnlyOneSlotExists()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [new()]], reconnect: false, starts: 1, writes: true, extra: OptionalFirst);
        await h.Start(); await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual("D1", h.Probe.Created.First().Session!.DeviceId); Assert.AreEqual(CommunicationManagedSessionState.Online, h.Device(1).State);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().ActiveStarts); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
    }

    [TestMethod]
    public async Task NoRequiredDevicesMeansImmediateReadyButOptionalAdmissionStillRequiresItsOwnOnlineSession()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); var ready = h.Runtime.Ready;
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        await AssertHealthyWrite(h, 0); Assert.AreSame(ready, h.Runtime.Ready);
    }

    [TestMethod]
    public async Task OptionalOnlinePermanentFailureIsolatedAndRequiredSubscriptionsRemainAvailable()
    {
        var optional = new Attempt(); var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[optional], [required]], reconnect: true, polling: true, writes: true, extra: OptionalFirst);
        await h.Start(); await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        await optional.ReadGate.Reached.WaitAsync(Deadline); optional.Report(CommunicationFailureKind.AuthenticationDenied);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining); AssertDegraded(h);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        var healthy = h.Runtime.TrySubscribe(h.Session(1)); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, healthy.Admission);
        optional.ReadGate.Release(); await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromMilliseconds(100)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromMilliseconds(100)); Assert.AreEqual(h.Session(1), (await healthy.Subscription!.ReadAsync().WaitAsync(Deadline)).Samples[0].Session);
        await AssertHealthyWrite(h); Assert.AreEqual(0, h.Device().RetriesUsed); AssertDegraded(h);
    }

    [TestMethod]
    public async Task OptionalRetryChangesOnlyItsIdentityAndKeepsRequiredWritesOpen()
    {
        var first = new Attempt(); var next = new Attempt();
        await using var h = new Harness([[first, next], [new()]], reconnect: true, writes: true, extra: OptionalFirst);
        await h.Start(); await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        var before = h.Session(); var requiredIdentity = h.Session(1); first.Report(CommunicationFailureKind.TransientTransport); await h.Backoff();
        AssertDegraded(h); await AssertHealthyWrite(h);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered();
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        Assert.AreEqual(requiredIdentity, h.Session(1)); Assert.AreNotEqual(before.ConnectionId, h.Session().ConnectionId);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(new(before, Guid.NewGuid(), "fixture", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))])).Admission);
        next.Writer.WriteGate.Release(); var fresh = h.Runtime.TryEnqueue(Write(h, 0)); await fresh.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(1, next.Writer.Writes); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    [TestMethod]
    public async Task OptionalRetryExhaustionStopsOnlyThatDeviceAndDoesNotResetItsBudget()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new(CommunicationFailureKind.TransientTransport)], [new()]],
            maximumRetries: 1, writes: true, extra: OptionalFirst);
        await h.Start(); await h.Backoff(); h.Clock.Advance(TimeSpan.FromMilliseconds(500));
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.AreEqual(CommunicationReconnectDecision.RetryLimitReached, h.Device().LastReconnectPlan!.Decision);
        Assert.AreEqual(1, h.Device().RetriesUsed); h.Clock.Advance(TimeSpan.FromHours(1)); Assert.AreEqual(3, h.Probe.Created.Count);
        await AssertHealthyWrite(h); await h.Host.StopAsync().WaitAsync(Deadline); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    [DataRow("stop")]
    [DataRow("stopped")]
    [DataRow("dispose")]
    [DataRow("scope")]
    public async Task OptionalDrainRetainsOwnershipAndDoesNotBlockHealthyDeviceAdmissions(string held)
    {
        var optional = new Attempt(lifetime: new() { HoldStop = held == "stop", HoldStoppedSignal = held == "stopped", HoldDispose = held == "dispose" }, holdScope: held == "scope");
        await using var h = new Harness([[optional], [new()]], reconnect: false, writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); optional.Report(CommunicationFailureKind.TransientTransport);
        if (held == "stop") await optional.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        if (held == "stopped") await optional.Lifetime.StopFinished.WaitAsync(Deadline);
        if (held == "dispose") await optional.Lifetime.DisposeGate.Reached.WaitAsync(Deadline);
        if (held == "scope") await optional.ScopeGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Degraded);
        Assert.AreEqual(2, h.Leases.Count); Assert.IsTrue(h.Device().HasScope); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.StopGate.Release(); optional.Lifetime.ConfirmStopped(); optional.Lifetime.DisposeGate.Release(); optional.ScopeGate.Release();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); Assert.AreEqual(1, h.Leases.Count); Assert.IsFalse(h.Device().HasScope);
    }

    [TestMethod]
    [DataRow(ControlledSessionFaults.Stop, false)]
    [DataRow(ControlledSessionFaults.Dispose, false)]
    [DataRow(ControlledSessionFaults.StoppedSignal, false)]
    [DataRow(ControlledSessionFaults.CancellationCallback, false)]
    [DataRow(ControlledSessionFaults.Stop, true)]
    public async Task OptionalUnsafeLifecycleStillFailsWholeHostEvenWhenReconnectIsDisabled(ControlledSessionFaults fault, bool normalStop)
    {
        var optional = new Attempt(lifetime: new() { Faults = fault });
        await using var h = new Harness([[optional], [new()]], reconnect: false, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        if (normalStop) await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Host.StopAsync().WaitAsync(Deadline));
        else optional.Report(CommunicationFailureKind.TransientTransport);
        await h.Failed();
        Assert.AreEqual(CommunicationSupervisorState.Faulted, h.Runtime.GetSnapshot().State); Assert.AreEqual(1, h.Attempts[1][0].Lifetime.StopCalls);
        Assert.AreEqual(0, h.Device().RetriesUsed);
        if (fault is ControlledSessionFaults.Stop or ControlledSessionFaults.CancellationCallback) Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        else { Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope); }
    }

    [TestMethod]
    public async Task OptionalScopeFailureIsGlobalAndNeverRepeatedOrRetried()
    {
        var optional = new Attempt(failScope: true);
        await using var h = new Harness([[optional, new()], [new()]], extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); optional.Report(CommunicationFailureKind.TransientTransport); await h.Failed();
        Assert.AreEqual(1, optional.ScopeAttempts); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope);
        Assert.IsTrue(h.Runtime.GetSnapshot().Failures.Contains(CommunicationSupervisorFailure.ScopeDisposeFailed)); Assert.AreEqual(2, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task OptionalReadAndCallbackMustActuallyFinishBeforeHostStopCanComplete()
    {
        var optional = new Attempt(holdReadCallback: true); var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[optional, new()], [required]], polling: true, writes: true, extra: OptionalFirst); await h.Start();
        await optional.ReadGate.Reached.WaitAsync(Deadline); optional.Report(CommunicationFailureKind.TransientTransport);
        await optional.CallbackGate.Reached.WaitAsync(Deadline);
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Degraded);
        AssertDegraded(h); await AssertHealthyWrite(h);
        var stopping = h.Host.StopAsync();
        await Until(() => required.Lifetime.DisposeCalls == 1 && h.Leases.Count == 1);
        Assert.IsFalse(stopping.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Leases.Count);
        optional.ReadGate.Release(); await optional.ReadReturned.Task.WaitAsync(Deadline); Assert.IsFalse(stopping.IsCompleted);
        Assert.AreEqual(0, optional.Lifetime.StopCalls); optional.CallbackGate.Release(); await stopping.WaitAsync(Deadline);
        Assert.AreEqual(0, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Leases.Count); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(2, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task OptionalOpenTimeoutRetainsStartupSlotUntilTheOriginalCallReturnsWhileRequiredStaysUsable()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [new()]], starts: 1, reconnect: false, writes: true,
            extra: o => { OptionalFirst(o); o.SessionOptions = new(TimeSpan.FromSeconds(1), TimeSpan.Zero); }); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromSeconds(1)); await optional.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(2, h.Leases.Count); AssertDegraded(h); await AssertHealthyWrite(h);
        optional.Lifetime.OpenGate.Release(); await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        Assert.AreEqual(0, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.Timeout));
    }

    [TestMethod]
    public async Task RequiredReconnectingClosesOptionalAdmissionsUntilRequiredIsCurrentlyOnlineAgain()
    {
        var optional = new Attempt(); var required = new Attempt();
        await using var h = new Harness([[optional], [required, new()]], writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); required.Report(CommunicationFailureKind.TransientTransport); await h.Backoff(index: 1);
        Assert.AreEqual(CommunicationSupervisorState.Reconnecting, h.Runtime.GetSnapshot().State);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online && h.Session(1).Generation == 2);
        await AssertHealthyWrite(h, 0); Assert.AreEqual(1, optional.Lifetime.OpenCalls);
    }

    [TestMethod]
    public async Task OnlyOptionalDeviceMayStayFaultedWhileReadyAndSuccessfulStopRemainWellDefined()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.LicenseDenied)]], reconnect: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted);
        Assert.AreEqual(CommunicationSupervisorState.Degraded, h.Runtime.GetSnapshot().State); Assert.AreEqual(0, h.Runtime.GetSnapshot().Failures.Count);
        Assert.IsTrue(h.Runtime.Ready.IsCompletedSuccessfully); Assert.IsFalse(h.Runtime.Completion.IsCompleted);
        Assert.AreEqual(0, h.Leases.Count); await h.Host.StopAsync().WaitAsync(Deadline); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task OnlineOptionalCannotAcceptNewWorkBeforeRequiredHandshakeCompletes()
    {
        var optional = new Attempt(); var required = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[optional], [required]], polling: true, writes: true, extra: OptionalFirst); await h.Host.StartAsync();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online); Assert.IsFalse(h.Runtime.Ready.IsCompleted);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(Write(h, 0)).Admission);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.NotReady, h.Runtime.TrySubscribe(h.Session()).Admission);
        required.Lifetime.OpenGate.Release(); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, h.Runtime.TrySubscribe(h.Session()).Admission);
        optional.ReadGate.Release(); await AssertHealthyWrite(h, 0);
    }

    [TestMethod]
    public async Task OptionalUnknownWriteIsNotTransferredOrRetargetedWhileRequiredWritesContinue()
    {
        var first = new Attempt(); var next = new Attempt();
        await using var h = new Harness([[first, next], [new()]], writes: true, extra: OptionalFirst); await h.Start();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        var request = Write(h, 0); var sent = h.Runtime.TryEnqueue(request); await first.Writer.WriteGate.Reached.WaitAsync(Deadline);
        var queued = h.Runtime.TryEnqueue(Write(h, 0)); first.Report(CommunicationFailureKind.TransientTransport);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining); await AssertHealthyWrite(h);
        Assert.AreEqual(2, h.Probe.Created.Count); Assert.AreEqual(2, h.Leases.Count);
        await Until(() => sent.Ticket.GetSnapshot()["P"].Stage == CommunicationWriteStage.Indeterminate);
        first.Writer.WriteGate.Release(); await h.Backoff();
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await sent.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, (await queued.Ticket.Completion).Progress["P"].Stage);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered(); Assert.AreEqual(0, next.Writer.Writes);
        var retargeted = new CommunicationWriteRequest(h.Session(), request.OperationId, request.Actor, null, request.Changes);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(retargeted).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(request).Admission);
    }

    [TestMethod]
    public async Task LateOptionalLicenseFailureBlocksRetryButDoesNotStopSafelyReleasedRequiredSibling()
    {
        var first = new Attempt(holdReadCallback: true) { ReadFailure = CommunicationFailureKind.TransientTransport };
        var required = new Attempt(); required.ReadGate.Release();
        await using var h = new Harness([[first, new()], [required]], polling: true, extra: OptionalFirst); await h.Start();
        await first.ReadGate.Reached.WaitAsync(Deadline); first.ReadGate.Release(); await first.CallbackGate.Reached.WaitAsync(Deadline);
        first.Report(CommunicationFailureKind.LicenseDenied); first.CallbackGate.Release();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Faulted); AssertDegraded(h);
        Assert.AreEqual(0, h.Device().RetriesUsed); Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.LicenseDenied));
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.TransientTransport));
        Assert.IsFalse(h.Device().HasLease); Assert.AreEqual(2, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task OptionalOpenFailureCanRetryAfterRequiredReadyWithoutClosingHealthyWrites()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()], [new()]], writes: true, extra: OptionalFirst);
        await h.Start(); await h.Backoff(); var old = h.Session(); AssertDegraded(h); await AssertHealthyWrite(h);
        h.Clock.Advance(TimeSpan.FromMilliseconds(500)); await h.Recovered();
        await Until(() => h.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running);
        Assert.AreEqual(2L, h.Session().Generation); Assert.AreNotEqual(old.ConnectionId, h.Session().ConnectionId);
        Assert.AreEqual(1, h.Attempts[1][0].Lifetime.OpenCalls); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    [TestMethod]
    public async Task OptionalAbortFailureStillFailsWholeHostAfterOriginalOpenActuallyReturns()
    {
        var optional = new Attempt(lifetime: new() { HoldOpen = true, Faults = ControlledSessionFaults.Abort });
        // AbortFailed may be observed before or after preliminary classification. Keep the
        // sibling's real Stop held so that both legal schedules retain its lease here.
        var required = new Attempt(lifetime: new() { HoldStop = true });
        await using var h = new Harness([[optional], [required]], reconnect: false, extra: o =>
        { OptionalFirst(o); o.SessionOptions = new(TimeSpan.FromSeconds(1), TimeSpan.Zero); }); await h.Start();
        await optional.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(1)).WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromSeconds(1)); await optional.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompleted); Assert.AreEqual(2, h.Leases.Count);
        Assert.IsTrue(h.Device().HasScope); Assert.IsTrue(h.Device().HasLease);
        optional.Lifetime.OpenGate.Release(); await required.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        required.Lifetime.StopGate.Release(); await h.Failed();
        Assert.IsTrue(h.Device().LastFaults.Any(f => f.Failure == CommunicationSessionFailure.AbortFailed));
        Assert.AreEqual(1, h.Attempts[1][0].Lifetime.StopCalls); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }
}
