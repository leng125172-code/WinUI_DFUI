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
public sealed class CommunicationHostReconnectTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);
    private static async Task Until(Func<bool> predicate)
    { using var timeout = new CancellationTokenSource(Deadline); while (!predicate()) await Task.Delay(1, timeout.Token); }

    [TestMethod]
    public async Task RetryIsExplicitAndCannotEnableConnectionsByItself()
    {
        await using var h = new Harness([[new()]], connections: false);
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task DefaultDisabledStillStopsOnExplicitTransientNotificationWithoutAnotherAttempt()
    {
        var first = new Attempt(); await using var h = new Harness([[first, new()]], reconnect: false); await h.Start();
        first.Report(CommunicationFailureKind.TransientTransport); await h.Failed(); h.Clock.Advance(TimeSpan.FromHours(1));
        Assert.AreEqual(1, h.Probe.Created.Count); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task StartupReadyWaitsForRecoveryAndUsesNewScopeAndConnectionIdentity()
    {
        var first = new Attempt(CommunicationFailureKind.TransientTransport); var next = new Attempt();
        await using var h = new Harness([[first, next]]); await h.Host.StartAsync(); await h.Backoff();
        var before = h.Session(); Assert.IsFalse(h.Runtime.Ready.IsCompleted); Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(1, h.Probe.DisposedScopes); Assert.AreEqual(0, h.Runtime.GetSnapshot().ActiveStarts);
        h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(2L, h.Session().Generation); Assert.AreNotEqual(before.ConnectionId, h.Session().ConnectionId);
        Assert.AreNotEqual(first.ScopeId, next.ScopeId); Assert.IsFalse(h.Probe.UnsafeReplacement); Assert.AreEqual(1, h.Device().RetriesUsed);
    }

    [TestMethod]
    [DataRow("stop")]
    [DataRow("stopped")]
    [DataRow("dispose")]
    [DataRow("scope")]
    public async Task OnlineRecoveryCannotStartBeforeEveryActualReleaseStageEnds(string held)
    {
        var first = new Attempt(lifetime: new() { HoldStop = held == "stop", HoldStoppedSignal = held == "stopped", HoldDispose = held == "dispose" }, holdScope: held == "scope");
        await using var h = new Harness([[first, new()]]); await h.Start(); first.Report(CommunicationFailureKind.TransientTransport);
        if (held == "stop") await first.Lifetime.StopGate.Reached.WaitAsync(Deadline);
        if (held == "stopped") await first.Lifetime.StopFinished.WaitAsync(Deadline);
        if (held == "dispose") await first.Lifetime.DisposeGate.Reached.WaitAsync(Deadline);
        if (held == "scope") await first.ScopeGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Probe.Created.Count); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope);
        h.Clock.Advance(TimeSpan.FromSeconds(5)); Assert.AreEqual(1, h.Probe.Created.Count);
        first.Lifetime.StopGate.Release(); first.Lifetime.ConfirmStopped(); first.Lifetime.DisposeGate.Release(); first.ScopeGate.Release();
        await h.Backoff(); Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(1, h.Probe.DisposedScopes);
        h.Clock.Advance(Delay); await h.Recovered(); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    [TestMethod]
    public async Task ReadAndCancellationCallbackMustEndBeforeRetryAndOldSubscriptionCloses()
    {
        var first = new Attempt(holdReadCallback: true); await using var h = new Harness([[first, new()]], polling: true);
        await h.Start(); var old = h.Session(); var sub = h.Subscribe(); await first.ReadGate.Reached.WaitAsync(Deadline);
        first.Report(CommunicationFailureKind.TransientTransport); await first.CallbackGate.Reached.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(1, h.Leases.Count); Assert.AreEqual(1, h.Probe.Created.Count);
        first.ReadGate.Release(); await first.ReadReturned.Task.WaitAsync(Deadline);
        Assert.AreEqual(1, h.Budget.GetSnapshot().Active); Assert.AreEqual(0, h.Probe.DisposedScopes);
        first.CallbackGate.Release(); await h.Backoff(); Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        Assert.IsTrue((await sub.ReadAsync().WaitAsync(Deadline)).Completed); Assert.AreEqual(0, h.Hub.GetSnapshot().Streams);
        h.Clock.Advance(Delay); await h.Recovered();
        Assert.AreEqual(CommunicationSampleSubscriptionAdmission.WrongSession, h.Runtime.TrySubscribe(old).Admission);
        var fresh = h.Subscribe(); h.Attempts[0][1].ReadGate.Release();
        Assert.AreEqual(h.Session(), (await fresh.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session);
    }

    [TestMethod]
    public async Task SentAndQueuedCommandsNeverTransferAndRetargetedOperationIdsRemainRejected()
    {
        var first = new Attempt(); var next = new Attempt(); await using var h = new Harness([[first, next]], writes: true); await h.Start();
        var sentRequest = h.Write(); var sent = h.Runtime.TryEnqueue(sentRequest); await first.Writer.WriteGate.Reached.WaitAsync(Deadline);
        var queued = h.Runtime.TryEnqueue(h.Write()); first.Report(CommunicationFailureKind.TransientTransport);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(h.Write()).Admission); Assert.AreEqual(1, h.Probe.Created.Count);
        await Until(() => sent.Ticket.GetSnapshot()["P"].Stage == CommunicationWriteStage.Indeterminate);
        first.Writer.WriteGate.Release(); await h.Backoff();
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await sent.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, (await queued.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(0, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
        h.Clock.Advance(Delay); await h.Recovered(); Assert.AreEqual(0, next.Writer.Writes);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(sentRequest).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(h.Write(sentRequest.OperationId)).Admission);
        var fresh = h.Runtime.TryEnqueue(h.Write()); Assert.AreEqual(CommunicationCommandAdmission.Accepted, fresh.Admission);
        next.Writer.WriteGate.Release(); await fresh.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(1, next.Writer.Writes);
        Assert.AreEqual(3, h.Device().RememberedOperations);
    }

    [TestMethod]
    public async Task OperationHistoryCapacityIsBoundedAcrossGenerationsAndNeverEvicted()
    {
        var first = new Attempt(); await using var h = new Harness([[first, new()]], writes: true, commandHistory: 1); await h.Start();
        var sent = h.Runtime.TryEnqueue(h.Write()); first.Writer.WriteGate.Release(); await sent.Ticket.Completion.WaitAsync(Deadline);
        first.Report(CommunicationFailureKind.TransientTransport); await h.Backoff(); h.Clock.Advance(Delay); await h.Recovered();
        Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached, h.Runtime.TryEnqueue(h.Write()).Admission);
        Assert.AreEqual(1, h.Device().RememberedOperations); Assert.AreEqual(0, h.Attempts[0][1].Writer.Writes);
    }

    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown)]
    [DataRow(CommunicationFailureKind.AuthenticationDenied)]
    [DataRow(CommunicationFailureKind.LicenseDenied)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration)]
    public async Task PermanentOrUnknownOnlineFailureStopsSiblingsWithoutRetry(CommunicationFailureKind kind)
    {
        var first = new Attempt(); var sibling = new Attempt(); await using var h = new Harness([[first, new()], [sibling]]); await h.Start();
        first.Report(kind); await h.Failed(); Assert.AreEqual(2, h.Probe.Created.Count); Assert.AreEqual(1, sibling.Lifetime.StopCalls);
        Assert.AreEqual(0, h.Device().RetriesUsed); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task LateLicenseNotificationAfterReadFailurePreventsRetryDespiteFirstTransientEvidence()
    {
        var first = new Attempt(holdReadCallback: true) { ReadFailure = CommunicationFailureKind.TransientTransport };
        await using var h = new Harness([[first, new()]], polling: true); await h.Start();
        first.ReadGate.Release(); await first.CallbackGate.Reached.WaitAsync(Deadline); first.Report(CommunicationFailureKind.LicenseDenied);
        Assert.AreEqual(1, h.Probe.Created.Count); first.CallbackGate.Release(); await h.Failed();
        Assert.AreEqual(2, h.Device().LastFaults.Count); Assert.IsTrue(h.Device().LastFaults.Any(f => f.Kind == CommunicationFailureKind.LicenseDenied));
        Assert.AreEqual(0, h.Device().RetriesUsed); Assert.AreEqual(1, h.Probe.Created.Count);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task BrokenNotificationTaskOrInvalidKindIsUnknownNotRetryable(bool invalidKind)
    {
        var first = new Attempt(); await using var h = new Harness([[first, new()]]); await h.Start();
        if (invalidKind) first.Report((CommunicationFailureKind)99); else first.BrokenNotification();
        await h.Failed(); Assert.AreEqual(CommunicationFailureKind.Unknown, h.Device().LastFaults.Single().Kind);
        Assert.AreEqual(1, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task ExplicitNotificationBeforeReadyIsNotReplacedByAnUnexplainedStoppedSignal()
    {
        var first = new Attempt(); first.Report(CommunicationFailureKind.LicenseDenied); first.Lifetime.ConfirmStopped();
        await using var h = new Harness([[first, new()]]); await h.Host.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline)); await h.Failed();
        var fault = h.Device().LastFaults.Single(); Assert.AreEqual(CommunicationSessionFailure.TransportReportedFailure, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.LicenseDenied, fault.Kind); Assert.AreEqual(1, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task RetryExhaustionCountsInitialPlusConfiguredRetriesAndStopsRequiredBatch()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new(CommunicationFailureKind.TransientTransport), new(CommunicationFailureKind.TransientTransport)]], maximumRetries: 2);
        await h.Host.StartAsync(); await h.Backoff(1); h.Clock.Advance(Delay); await h.Backoff(2);
        Assert.AreEqual(2, h.Probe.Created.Count); h.Clock.Advance(Delay * 2); await h.Failed();
        Assert.AreEqual(3, h.Probe.Created.Count); Assert.AreEqual(2, h.Device().RetriesUsed);
        Assert.IsTrue(h.Runtime.GetSnapshot().Failures.Contains(CommunicationSupervisorFailure.ReconnectExhausted));
        Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Leases.Count);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task StopOrRootDisposeDuringBackoffCancelsTimerWithoutAnotherFactory(bool disposeRoot)
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()]]); await h.Host.StartAsync(); await h.Backoff();
        var runtime = h.Runtime;
        if (disposeRoot) { h.Disposal = ((IAsyncDisposable)h.Host).DisposeAsync().AsTask(); await h.Disposal.WaitAsync(Deadline); }
        else await h.Host.StopAsync().WaitAsync(Deadline);
        h.Clock.Advance(TimeSpan.FromHours(1)); Assert.AreEqual(1, h.Probe.Created.Count);
        Assert.IsTrue(runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, h.Clock.PendingTimers);
    }

    [TestMethod]
    public async Task StartupCancellationDuringRetryDelayDoesNotSurviveAsDetachedReconnect()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()]]); using var cancellation = new CancellationTokenSource();
        // Generic Host owns/disposes its linked Start token after Host.StartAsync returns.
        // Test the supervisor's explicit pending-start token contract directly.
        await h.Runtime.StartAsync(cancellation.Token); await h.Backoff(); cancellation.Cancel();
        await h.Runtime.Completion.WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromHours(1));
        Assert.AreEqual(1, h.Probe.Created.Count); Assert.AreEqual(0, h.Clock.PendingTimers); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task BackoffDoesNotMonopolizeStartupSlotAndRootReadyRequiresCurrentOwnersOnline()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()], [new()]], starts: 1);
        await h.Host.StartAsync(); await h.Backoff(); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted); Assert.AreEqual(0, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(2, h.Probe.Created.Count);
        var sibling = h.Session(1); h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(sibling, h.Session(1)); Assert.AreEqual(1, h.Runtime.GetSnapshot().PeakConcurrentStarts);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    public async Task ConcurrentDeviceRetriesRespectSharedHandshakeBound(int starts)
    {
        var secondA = new Attempt(lifetime: new() { HoldOpen = true }); var secondB = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), secondA], [new(CommunicationFailureKind.TransientTransport), secondB]], starts: starts);
        await h.Host.StartAsync(); await h.Backoff(index: 0); await h.Backoff(index: 1); h.Clock.Advance(Delay);
        await Until(() => secondA.Lifetime.OpenCalls + secondB.Lifetime.OpenCalls == starts);
        Assert.AreEqual(starts, h.Runtime.GetSnapshot().ActiveStarts);
        if (starts == 1)
        {
            var active = secondA.Lifetime.OpenCalls == 1 ? secondA : secondB; active.Lifetime.OpenGate.Release();
            await Until(() => secondA.Lifetime.OpenCalls + secondB.Lifetime.OpenCalls == 2);
        }
        secondA.Lifetime.OpenGate.Release(); secondB.Lifetime.OpenGate.Release(); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(starts, h.Runtime.GetSnapshot().PeakConcurrentStarts); Assert.AreEqual(2L, h.Session().Generation); Assert.AreEqual(2L, h.Session(1).Generation);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnknownSessionReleaseOrFailedScopeDisposalQuarantinesAndNeverRetries(bool scopeFailure)
    {
        var first = new Attempt(CommunicationFailureKind.TransientTransport,
            lifetime: new() { Faults = scopeFailure ? ControlledSessionFaults.None : ControlledSessionFaults.Dispose }, failScope: scopeFailure);
        await using var h = new Harness([[first, new()]]); await h.Host.StartAsync(); await h.Failed();
        Assert.IsFalse(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Leases.Count); Assert.IsTrue(h.Device().HasScope);
        Assert.AreEqual(1, h.Probe.Created.Count); Assert.AreEqual(scopeFailure ? 1 : 0, first.ScopeAttempts); Assert.AreEqual(1, first.Lifetime.DisposeCalls);
    }

    [TestMethod]
    public async Task CancelledStopWaitCannotLoseOwnershipOrEnableReplacement()
    {
        var first = new Attempt(holdScope: true); await using var h = new Harness([[first, new()]]); await h.Start();
        first.Report(CommunicationFailureKind.TransientTransport); await first.ScopeGate.Reached.WaitAsync(Deadline);
        using var cancelled = new CancellationTokenSource(); var stopping = h.Runtime.StopAsync(cancelled.Token); cancelled.Cancel();
        try { await stopping; Assert.Fail("Expected cancelled wait."); } catch (OperationCanceledException) { }
        Assert.AreEqual(1, h.Leases.Count); Assert.IsFalse(h.Runtime.Completion.IsCompleted); Assert.AreEqual(1, h.Probe.Created.Count);
        first.ScopeGate.Release(); await h.Runtime.Completion.WaitAsync(Deadline); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReconnectConfigurationIsFrozenAndOptionsCacheCannotReconfigureLiveRuntime()
    {
        var retries = 1; CommunicationOptions? configured = null;
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new(CommunicationFailureKind.TransientTransport), new()]], extra: o => { configured = o; o.Reconnect = new(true, retries, jitterFraction: 0); });
        await h.Host.StartAsync(); await h.Backoff(); Assert.ThrowsExactly<InvalidOperationException>(() => configured!.Reconnect = new());
        retries = 2; Assert.IsTrue(h.Host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName));
        Assert.AreEqual(2, h.Host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue.Reconnect.MaximumRetries);
        Assert.AreEqual(1, h.Host.Services.GetRequiredService<CommunicationConfiguration>().Reconnect.MaximumRetries);
        h.Clock.Advance(Delay); await h.Failed(); Assert.AreEqual(2, h.Probe.Created.Count);
    }

    [TestMethod]
    public async Task RootReadyCannotUseAnOwnersHistoricalSuccessWhileThatDeviceIsReconnecting()
    {
        var first = new Attempt(); var peer = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[first, new()], [peer]]); await h.Host.StartAsync();
        await Until(() => h.Device().State == CommunicationManagedSessionState.Online);
        first.Report(CommunicationFailureKind.TransientTransport); await h.Backoff();
        peer.Lifetime.OpenGate.Release(); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted); h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(2L, h.Session().Generation); Assert.IsTrue(h.Runtime.GetSnapshot().Devices.All(d => d.State == CommunicationManagedSessionState.Online));
    }

    [TestMethod]
    public async Task StopRacingRetryTimerCannotLeaveAnotherAttemptOrTimerAfterCompletion()
    {
        for (var i = 0; i < 8; i++)
        {
            await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()]]);
            await h.Host.StartAsync(); await h.Backoff(); var firing = Task.Run(() => h.Clock.Advance(Delay));
            await Task.WhenAll(firing, h.Runtime.StopAsync()).WaitAsync(Deadline);
            var creates = h.Probe.Created.Count; h.Clock.Advance(TimeSpan.FromHours(1));
            Assert.IsTrue(creates is 1 or 2); Assert.AreEqual(creates, h.Probe.Created.Count);
            Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.IsFalse(h.Probe.UnsafeReplacement);
            Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(0, h.Clock.PendingTimers); Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        }
    }

    [TestMethod]
    public async Task EligibleOpenTimeoutStillRetainsStartupSlotUntilOriginalOpenAndScopeEnd()
    {
        var first = new Attempt(lifetime: new() { HoldOpen = true });
        await using var h = new Harness([[first, new()], [new()]], starts: 1); await h.Host.StartAsync();
        await first.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        await h.Clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(10)).WaitAsync(Deadline); h.Clock.Advance(TimeSpan.FromSeconds(10));
        await Until(() => h.Device().Owner!.Failures.Contains(CommunicationSessionFailure.OpenTimedOut));
        Assert.IsFalse(h.Runtime.Ready.IsCompleted); Assert.AreEqual(1, h.Runtime.GetSnapshot().ActiveStarts);
        Assert.AreEqual(1, h.Probe.Constructions); Assert.AreEqual(1, h.Leases.Count); Assert.AreEqual(0, h.Probe.DisposedScopes);
        first.Lifetime.OpenGate.Release(); await h.Backoff(); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online);
        Assert.AreEqual(1, h.Probe.DisposedScopes); h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(2L, h.Session().Generation); Assert.AreEqual(1, h.Runtime.GetSnapshot().PeakConcurrentStarts); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    [TestMethod]
    public async Task FailedCreateWithNoReturnedSessionStillDisposesFactoryScopeBeforeRetry()
    {
        var first = new Attempt() { FactoryFailure = CommunicationFailureKind.TransientTransport };
        await using var h = new Harness([[first, new()]]); await h.Host.StartAsync(); await h.Backoff();
        Assert.AreEqual(0, first.Lifetime.OpenCalls); Assert.AreEqual(0, first.Lifetime.DisposeCalls);
        Assert.IsTrue(first.ScopeDisposed); Assert.AreEqual(0, h.Leases.Count);
        Assert.AreEqual(CommunicationSessionFailure.FactoryFailed, h.Device().LastFaults.Single().Failure);
        h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline); Assert.IsFalse(h.Probe.UnsafeReplacement);
    }

    internal sealed class Harness : IAsyncDisposable
    {
        public Harness(Attempt[][] attempts, bool reconnect = true, bool connections = true, bool polling = false, bool writes = false,
            int maximumRetries = 3, int starts = 4, int commandHistory = 4096, Action<CommunicationOptions>? extra = null)
        {
            Attempts = attempts; Probe = new(attempts); var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Logging.ClearProviders(); builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Probe); builder.Services.AddSingleton<TimeProvider>(Clock); builder.Services.AddScoped<Sentinel>();
            for (var i = 0; i < attempts.Length; i++) builder.Services.AddDfuiCommunicationSessionFactory<Factory>("fixture:" + i, "Client", "Memory");
            builder.Services.AddDfuiCommunication(o =>
            {
                o.EnableConnections = connections; o.EnablePolling = polling; o.EnableWrites = writes; o.MaximumConcurrentStarts = starts;
                o.Reconnect = new(reconnect, maximumRetries, jitterFraction: 0); o.SessionOptions = new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1));
                o.CommandQueue = new(maximumRememberedOperations: commandHistory);
                for (var i = 0; i < attempts.Length; i++)
                {
                    o.AddDevice(new("D" + i, "模拟" + i, "fixture:" + i, null, CommunicationResourceIdentity.Named("memory", "D" + i)));
                    if (polling) o.AddPolling(new("D" + i, new([new CommunicationReadPoint("P", "fixture-address", CommunicationValueKind.Int64)])));
                }
                extra?.Invoke(o);
            }); Host = builder.Build();
        }
        public IHost Host { get; }
        public Attempt[][] Attempts { get; }
        public Probe Probe { get; }
        public ManualCommunicationTimeProvider Clock { get; } = new();
        public Task? Disposal { get; set; }
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        public CommunicationManagedSessionSnapshot Device(int index = 0) => Runtime.GetSnapshot().Devices[index];
        public CommunicationSessionId Session(int index = 0) => Device(index).Session;
        public async Task Start() { await Host.StartAsync(); await Runtime.Ready.WaitAsync(Deadline); }
        public async Task Backoff(int retry = 1, int index = 0)
        {
            await Until(() => Device(index).State == CommunicationManagedSessionState.Backoff && Device(index).RetriesUsed == retry);
            await Clock.WaitForTimerScheduledAsync(TimeSpan.FromTicks(Delay.Ticks * (1L << (retry - 1)))).WaitAsync(Deadline);
        }
        public Task Recovered() => Until(() => Device().State == CommunicationManagedSessionState.Online && Session().Generation == 2);
        public Task<CommunicationSupervisorException> Failed() => Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => Runtime.Completion.WaitAsync(Deadline));
        public CommunicationSampleSubscription Subscribe() { var result = Runtime.TrySubscribe(Session()); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        public CommunicationWriteRequest Write(Guid? id = null) => new(Session(), id ?? Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        public async ValueTask DisposeAsync()
        {
            Task? stopping = null;
            if (Disposal is null && Probe.Constructions != 0) stopping = Host.StopAsync();
            foreach (var a in Attempts.SelectMany(s => s)) { a.ReadGate.Release(); a.CallbackGate.Release(); a.ScopeGate.Release(); a.Writer.WriteGate.Release(); a.Lifetime.OpenGate.Release(); a.Lifetime.StopGate.Release(); a.Lifetime.DisposeGate.Release(); a.Lifetime.ConfirmStopped(); }
            if (Disposal is not null) { await Disposal.WaitAsync(Deadline); return; }
            if (stopping is not null) try { await stopping.WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
            try { await ((IAsyncDisposable)Host).DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSupervisorException) { }
        }
    }

    public sealed class Probe(Attempt[][] attempts)
    {
        private readonly object _gate = new();
        private readonly int[] _next = new int[attempts.Length];
        public ConcurrentQueue<Attempt> Created { get; } = new();
        public int Constructions, DisposedScopes;
        public bool UnsafeReplacement;
        public Attempt Create(string id, CommunicationSessionId identity, Guid scope)
        {
            var index = int.Parse(id.AsSpan(1), System.Globalization.CultureInfo.InvariantCulture);
            lock (_gate)
            {
                if (_next[index] != 0)
                {
                    var previous = attempts[index][_next[index] - 1];
                    if (!previous.ScopeDisposed || previous.Lifetime.DisposeCalls != (previous.FactoryFailure is null ? 1 : 0) || previous.ActiveReads != 0 || previous.Callbacks != 0 || previous.Writer.ActiveWrites != 0) UnsafeReplacement = true;
                }
                if (_next[index] >= attempts[index].Length) throw new InvalidOperationException("Unexpected extra attempt.");
                var current = attempts[index][_next[index]++]; current.Session = identity; current.ScopeId = scope; Created.Enqueue(current); return current;
            }
        }
    }
    public sealed class Sentinel { public Guid Id { get; } = Guid.NewGuid(); }
    public sealed class Factory(Probe probe, Sentinel sentinel) : ICommunicationSessionFactory, IAsyncDisposable
    {
        private readonly Probe _probe = Count(probe);
        private Attempt? _attempt;
        private static Probe Count(Probe probe) { Interlocked.Increment(ref probe.Constructions); return probe; }
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId identity)
        {
            _attempt = _probe.Create(definition.DeviceId, identity, sentinel.Id);
            if (_attempt.FactoryFailure is { } kind) throw new CommunicationTransportException(kind);
            return _attempt;
        }
        public async ValueTask DisposeAsync()
        {
            if (_attempt is { } a)
            {
                Interlocked.Increment(ref a.ScopeAttempts); await a.ScopeGate.WaitAsync();
                if (a.FailScope) throw new InvalidOperationException("fixture-sensitive-scope");
                a.ScopeDisposed = true;
            }
            Interlocked.Increment(ref _probe.DisposedScopes);
        }
    }
    public sealed class Attempt : ICommunicationSessionLifetime, ICommunicationSessionFaultSource, ICommunicationReadExecutor, ICommunicationWriteExecutor
    {
        private readonly CommunicationFailureKind? _openFailure;
        private readonly bool _holdCallback;
        private readonly TaskCompletionSource<CommunicationFailureKind> _failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private long _sequence;
        private int _reads, _callbacks;
        public Attempt(CommunicationFailureKind? openFailure = null, ControlledSessionSettings? lifetime = null, bool holdScope = false, bool failScope = false, bool holdReadCallback = false)
        {
            _openFailure = openFailure; _holdCallback = holdReadCallback; FailScope = failScope;
            Writer = new(new() { HoldWrite = true, Lifetime = lifetime }); if (!holdScope) ScopeGate.Release(); if (!holdReadCallback) CallbackGate.Release();
        }
        public ControlledWriteSession Writer { get; }
        public ControlledSessionLifetime Lifetime => Writer.Lifetime;
        public Task<CommunicationFailureKind> Failure => _failure.Task;
        public Task Stopped => Lifetime.Stopped;
        public Gate ReadGate { get; } = new();
        public Gate CallbackGate { get; } = new();
        public Gate ScopeGate { get; } = new();
        public TaskCompletionSource ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int ActiveReads => Volatile.Read(ref _reads);
        public int Callbacks => Volatile.Read(ref _callbacks);
        public int ScopeAttempts;
        public bool ScopeDisposed;
        public bool FailScope { get; }
        public CommunicationFailureKind? ReadFailure { get; init; }
        public CommunicationFailureKind? FactoryFailure { get; init; }
        public CommunicationSessionId? Session { get; set; }
        public Guid ScopeId { get; set; }
        public void Report(CommunicationFailureKind kind) => _failure.TrySetResult(kind);
        public void BrokenNotification() => _failure.TrySetException(new InvalidOperationException("fixture-sensitive-notification"));
        public async Task OpenAsync(CancellationToken token) { await Writer.OpenAsync(token); if (_openFailure is { } kind) throw new CommunicationTransportException(kind); }
        public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken token)
        {
            Interlocked.Increment(ref _reads);
            if (_holdCallback) token.UnsafeRegister(_ =>
            {
                Interlocked.Increment(ref _callbacks); try { CallbackGate.WaitAsync().GetAwaiter().GetResult(); } finally { Interlocked.Decrement(ref _callbacks); }
            }, null);
            try
            {
                await ReadGate.WaitAsync(); if (ReadFailure is { } kind) throw new CommunicationTransportException(kind);
                var number = Interlocked.Increment(ref _sequence) - 1;
                return new(session, [new(session, "P", number, CommunicationQuality.Good, CommunicationValue.FromInt64(42), DateTimeOffset.UnixEpoch)]);
            }
            finally { Interlocked.Decrement(ref _reads); ReadReturned.TrySetResult(); }
        }
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token) => Writer.ExecuteAsync(attempt, token);
        public Task StopAsync(CancellationToken token) => Writer.StopAsync(token);
        public void RequestAbort() => Writer.RequestAbort();
        public ValueTask DisposeAsync() => Writer.DisposeAsync();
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
