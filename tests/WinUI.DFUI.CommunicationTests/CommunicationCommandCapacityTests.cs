using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationCommandCapacityTests
{
    [TestMethod]
    public void CountAndByteLimitsAreInclusiveAndLeaseReturnCannotBeRepeated()
    {
        var capacity = new CommunicationCommandCapacity(new(2, 10));
        using var first = capacity.TryReserve(4).Lease!; using var second = capacity.TryReserve(6).Lease!;
        Assert.AreEqual(10L, capacity.GetSnapshot().OutstandingBytes);
        Assert.AreEqual(CommunicationCommandCapacityAdmission.CountLimit, capacity.TryReserve(1).Admission);
        first.Dispose(); Assert.AreEqual(CommunicationCommandCapacityAdmission.ByteLimit, capacity.TryReserve(5).Admission);
        using var newer = capacity.TryReserve(4).Lease!; first.Dispose();
        Assert.AreEqual(2, capacity.GetSnapshot().Outstanding); Assert.AreEqual(10L, capacity.GetSnapshot().OutstandingBytes);
        newer.Dispose(); second.Dispose(); var snapshot = capacity.GetSnapshot();
        Assert.AreEqual(0, snapshot.Outstanding); Assert.AreEqual(0L, snapshot.OutstandingBytes);
        Assert.AreEqual(1L, snapshot.CountLimitRejections); Assert.AreEqual(1L, snapshot.ByteLimitRejections); Assert.AreEqual(2L, snapshot.Rejected);
    }

    [TestMethod]
    public async Task ConcurrentReservationsCannotOverrunSharedBytesEvenWhenCountLimitHasRoom()
    {
        var capacity = new CommunicationCommandCapacity(new(64, 80));
        var reservations = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() => capacity.TryReserve(5))));
        try
        {
            Assert.AreEqual(16, reservations.Count(r => r.Admission == CommunicationCommandCapacityAdmission.Granted));
            Assert.AreEqual(48, reservations.Count(r => r.Admission == CommunicationCommandCapacityAdmission.ByteLimit));
            Assert.AreEqual(16, capacity.GetSnapshot().PeakOutstanding); Assert.AreEqual(80L, capacity.GetSnapshot().PeakOutstandingBytes);
        }
        finally { Parallel.ForEach(reservations, r => { r.Lease?.Dispose(); r.Lease?.Dispose(); }); }
        Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0L, capacity.GetSnapshot().OutstandingBytes);
    }

    [TestMethod]
    public async Task CapacityUsesFirstValidatedHostConfigurationEvenIfMonitorCacheChangesBeforeResolution()
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); var calls = 0;
        builder.Services.AddDfuiCommunication(o => { calls++; o.CommandCapacity = new(calls, calls * 10); });
        var host = builder.Build();
        try
        {
            _ = host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
            host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName);
            Assert.AreEqual(2, host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue.CommandCapacity.MaximumOutstanding);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
            using var first = capacity.TryReserve(5).Lease!;
            Assert.AreEqual(CommunicationCommandCapacityAdmission.CountLimit, capacity.TryReserve(1).Admission);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationConfiguration>().CommandCapacity.MaximumOutstanding);
        }
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    [TestMethod]
    public async Task QueuedCancellationKeepsCapacityUntilTheColdQueueActuallyDrains()
    {
        var capacity = new CommunicationCommandCapacity(new(1)); await using var io = new CommunicationIoBudget(); var executor = new AckExecutor();
        var a = new CommunicationSessionId("A", 1, Guid.NewGuid()); var b = new CommunicationSessionId("B", 1, Guid.NewGuid());
        static CommunicationWriteRequest Request(CommunicationSessionId id) => new(id, Guid.NewGuid(), "fixture", null, [KeyValuePair.Create("P", CommunicationValue.FromBoolean(true))]);
        await using var first = new CommunicationCommandQueue(a, executor, io, null, CommunicationIoKind.Asynchronous, capacity);
        await using var second = new CommunicationCommandQueue(b, executor, io, null, CommunicationIoKind.Asynchronous, capacity);
        using var cancel = new CancellationTokenSource(); var one = first.TryEnqueue(Request(a), cancel.Token); cancel.Cancel(); var retry = Request(b);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, one.Ticket.GetSnapshot()["P"].Stage);
        Assert.IsFalse(one.Ticket.Completion.IsCompleted); Assert.AreEqual(1, capacity.GetSnapshot().Outstanding);
        Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, second.TryEnqueue(retry).Admission);
        await first.StopAsync(); Assert.AreEqual(0, capacity.GetSnapshot().Outstanding);
        var two = second.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, two.Admission);
        second.Start(); await two.Ticket.Completion.WaitAsync(TimeSpan.FromSeconds(10)); Assert.AreEqual(1, executor.Calls);
    }

    private sealed class AckExecutor : ICommunicationWriteExecutor
    {
        public int Calls;
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            if (attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys))
                foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
            return Task.CompletedTask;
        }
    }
}

public sealed partial class CommunicationOwnedCommandTests
{
    private static CommunicationWriteRequest SizedRequest(CommunicationSessionId session, int bytes, Guid? operation = null) =>
        new(session, operation ?? Guid.NewGuid(), "fixture-operator", null, [KeyValuePair.Create("P", CommunicationValue.FromBytes(new byte[bytes]))]);

    [TestMethod]
    public async Task HostCountBudgetIncludesOtherDevicesIoWaitersAndRejectedIdsRemainRetryable()
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true }); var second = new ControlledWriteSession(); var third = new ControlledWriteSession();
        var (host, probe) = Build([first, second, third], capacity: new(2), budget: new(1, 1));
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>(); var io = host.Services.GetRequiredService<CommunicationIoBudget>();
            var one = runtime.TryEnqueue(Request(Identity(runtime))); await first.WriteGate.Reached.WaitAsync(Deadline);
            using var cancel = new CancellationTokenSource(); var two = runtime.TryEnqueue(Request(Identity(runtime, 1)), cancel.Token);
            using var timeout = new CancellationTokenSource(Deadline); while (io.GetSnapshot().Waiting == 0) await Task.Delay(1, timeout.Token);
            var retry = Request(Identity(runtime, 2)); Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, runtime.TryEnqueue(retry).Admission);
            Assert.AreEqual(2, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0, third.Writes); Assert.AreEqual(0, runtime.GetSnapshot().Devices[2].Commands!.RememberedOperations);
            cancel.Cancel(); await two.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(1, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0, second.Writes);
            var three = runtime.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, three.Admission);
            first.WriteGate.Release(); await Task.WhenAll(one.Ticket.Completion, three.Ticket.Completion).WaitAsync(Deadline);
            Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(3L, capacity.GetSnapshot().Accepted); Assert.AreEqual(2, capacity.GetSnapshot().PeakOutstanding);
            Assert.AreEqual(1L, capacity.GetSnapshot().CountLimitRejections); Assert.AreSame(capacity, host.Services.GetRequiredService<CommunicationCommandCapacity>());
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task HostByteBudgetSpansDifferentSizedActiveCommandsAndAcceptsTheExactBoundary()
    {
        var bytes = SizedRequest(new("D0", 1, Guid.NewGuid()), 17).PayloadSizeBytes + SizedRequest(new("D1", 1, Guid.NewGuid()), 29).PayloadSizeBytes;
        var first = new ControlledWriteSession(new() { HoldWrite = true }); var second = new ControlledWriteSession(new() { HoldWrite = true }); var third = new ControlledWriteSession();
        var (host, probe) = Build([first, second, third], capacity: new(10, bytes));
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
            var one = runtime.TryEnqueue(SizedRequest(Identity(runtime), 17)); var two = runtime.TryEnqueue(SizedRequest(Identity(runtime, 1), 29));
            await Task.WhenAll(first.WriteGate.Reached, second.WriteGate.Reached).WaitAsync(Deadline);
            Assert.AreEqual((long)bytes, capacity.GetSnapshot().OutstandingBytes); var retry = SizedRequest(Identity(runtime, 2), 1);
            Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, runtime.TryEnqueue(retry).Admission);
            first.WriteGate.Release(); await one.Ticket.Completion.WaitAsync(Deadline);
            var three = runtime.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, three.Admission); await three.Ticket.Completion.WaitAsync(Deadline);
            second.WriteGate.Release(); await two.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(0L, capacity.GetSnapshot().OutstandingBytes); Assert.AreEqual((long)bytes, capacity.GetSnapshot().PeakOutstandingBytes);
            Assert.AreEqual(1L, capacity.GetSnapshot().ByteLimitRejections); Assert.AreEqual(0L, capacity.GetSnapshot().CountLimitRejections);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task CancelledWriteRetainsHostCapacityAfterExecutorReturnsUntilItsSdkCallbackActuallyEnds()
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true, HoldWriteCancellationCallback = true }); var second = new ControlledWriteSession();
        var (host, probe) = Build([first, second], capacity: new(1));
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>(); using var cancel = new CancellationTokenSource();
            var one = runtime.TryEnqueue(Request(Identity(runtime)), cancel.Token); await first.WriteGate.Reached.WaitAsync(Deadline); cancel.Cancel();
            await first.WriteCancellationGate.Reached.WaitAsync(Deadline); var retry = Request(Identity(runtime, 1));
            Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, runtime.TryEnqueue(retry).Admission);
            first.WriteGate.Release(); await first.WriteFinished.WaitAsync(Deadline);
            Assert.AreEqual(1, first.ActiveWriteCallbacks); Assert.AreEqual(1, capacity.GetSnapshot().Outstanding); Assert.IsFalse(one.Ticket.Completion.IsCompleted);
            Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, runtime.TryEnqueue(retry).Admission);
            first.WriteCancellationGate.Release(); await one.Ticket.Completion.WaitAsync(Deadline);
            var two = runtime.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, two.Admission); await two.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(CommunicationSupervisorState.Running, runtime.GetSnapshot().State);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CancelledStopWaitAndAbortCannotReturnHostCapacityWhileTheWriteIsStillInFlight(bool abort)
    {
        var first = new ControlledWriteSession(new() { HoldWrite = true });
        var (host, probe) = Build([first], capacity: new(1), ownerOptions: abort ? new(TimeSpan.FromMinutes(1), TimeSpan.Zero) : null);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>(); var request = Request(Identity(runtime));
            var one = runtime.TryEnqueue(request); await first.WriteGate.Reached.WaitAsync(Deadline); using var caller = new CancellationTokenSource();
            var stop = runtime.StopAsync(caller.Token); caller.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
            if (abort) await first.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(runtime.Completion.IsCompleted); Assert.AreEqual(1, capacity.GetSnapshot().Outstanding); Assert.AreEqual((long)request.PayloadSizeBytes, capacity.GetSnapshot().OutstandingBytes);
            Assert.AreEqual(CommunicationCommandAdmission.Stopping, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            first.WriteGate.Release(); await runtime.StopAsync().WaitAsync(Deadline); Assert.IsTrue(one.Ticket.Completion.IsCompletedSuccessfully);
            Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0L, runtime.GetSnapshot().CommandCapacity!.OutstandingBytes);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task UpstreamAndLocalRejectionsDoNotReserveHostCapacityOrIncreaseItsRejectionCounters()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true }); var (host, probe) = Build([session], capacity: new(10), queue: new(1, maximumRememberedOperations: 2));
        try
        {
            var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); var identity = Identity(runtime); var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
            Assert.AreEqual(CommunicationCommandAdmission.NotReady, runtime.TryEnqueue(Request(identity)).Admission);
            await host.StartAsync(); await runtime.Ready.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.WrongSession, runtime.TryEnqueue(Request(new(identity.DeviceId, 2, Guid.NewGuid()))).Admission);
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
            Assert.AreEqual(CommunicationCommandAdmission.Cancelled, runtime.TryEnqueue(Request(identity), cancelled.Token).Admission);
            var request = Request(identity); var one = runtime.TryEnqueue(request); await session.WriteGate.Reached.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, runtime.TryEnqueue(request).Admission);
            var retry = Request(identity); Assert.AreEqual(CommunicationCommandAdmission.QueueFull, runtime.TryEnqueue(retry).Admission);
            Assert.AreEqual(1L, capacity.GetSnapshot().Accepted); Assert.AreEqual(0L, capacity.GetSnapshot().Rejected);
            session.WriteGate.Release(); await one.Ticket.Completion.WaitAsync(Deadline);
            await runtime.TryEnqueue(retry).Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached, runtime.TryEnqueue(Request(identity)).Admission);
            Assert.AreEqual(2L, capacity.GetSnapshot().Accepted); Assert.AreEqual(0L, capacity.GetSnapshot().Rejected); Assert.AreEqual(0, capacity.GetSnapshot().Outstanding);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task DisabledOrReadOnlySessionsNeverReserveCapacity(bool disabled)
    {
        ICommunicationSessionLifetime session = disabled ? new ControlledWriteSession() : new ControlledSessionLifetime(); var (host, probe) = Build([session], writes: !disabled);
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            Assert.AreEqual(disabled ? CommunicationCommandAdmission.WritesDisabled : CommunicationCommandAdmission.NotSupported, runtime.TryEnqueue(Request(Identity(runtime))).Admission);
            Assert.AreEqual(0L, runtime.GetSnapshot().CommandCapacity!.Accepted); Assert.AreEqual(0, runtime.GetSnapshot().CommandCapacity!.Outstanding);
        }
        finally { await Cleanup(host, probe); }
    }

    [TestMethod]
    public async Task HostsOwnIndependentCapacityAndStoppingOneCannotReleaseTheOthersReservation()
    {
        var a = new ControlledWriteSession(new() { HoldWrite = true }); var b = new ControlledWriteSession(new() { HoldWrite = true });
        var first = Build([a], capacity: new(1)); var second = Build([b], capacity: new(1));
        try
        {
            await first.Host.StartAsync(); await second.Host.StartAsync();
            var ra = first.Host.Services.GetRequiredService<CommunicationSupervisor>(); var rb = second.Host.Services.GetRequiredService<CommunicationSupervisor>();
            await Task.WhenAll(ra.Ready, rb.Ready).WaitAsync(Deadline);
            var ca = first.Host.Services.GetRequiredService<CommunicationCommandCapacity>(); var cb = second.Host.Services.GetRequiredService<CommunicationCommandCapacity>(); Assert.AreNotSame(ca, cb);
            var one = ra.TryEnqueue(Request(Identity(ra))); var two = rb.TryEnqueue(Request(Identity(rb)));
            await Task.WhenAll(a.WriteGate.Reached, b.WriteGate.Reached).WaitAsync(Deadline); Assert.AreEqual(1, ca.GetSnapshot().Outstanding); Assert.AreEqual(1, cb.GetSnapshot().Outstanding);
            a.WriteGate.Release(); await one.Ticket.Completion.WaitAsync(Deadline); await first.Host.StopAsync().WaitAsync(Deadline);
            Assert.AreEqual(0, ca.GetSnapshot().Outstanding); Assert.AreEqual(1, cb.GetSnapshot().Outstanding); Assert.AreEqual(0, second.Probe.FactoryDisposals);
            Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, rb.TryEnqueue(Request(Identity(rb))).Admission);
            b.WriteGate.Release(); await two.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(0, cb.GetSnapshot().Outstanding);
        }
        finally { Release(first.Probe); Release(second.Probe); await Cleanup(first.Host, first.Probe); await Cleanup(second.Host, second.Probe); }
    }

    [TestMethod]
    public async Task CrossDeviceBurstAndStopNeverExceedHostCapacityOrLeaveReservationsBehind()
    {
        var sessions = Enumerable.Range(0, 4).Select(_ => new ControlledWriteSession(new() { HoldWrite = true })).ToArray();
        var (host, probe) = Build(sessions, capacity: new(5), budget: new(4, 1), kinds: Enumerable.Repeat(CommunicationIoKind.Asynchronous, 4).ToArray());
        try
        {
            await host.StartAsync(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(Deadline);
            var initial = Enumerable.Range(0, 4).Select(i => runtime.TryEnqueue(Request(Identity(runtime, i)))).ToArray();
            await Task.WhenAll(sessions.Select(s => s.WriteGate.Reached)).WaitAsync(Deadline);
            var racing = Enumerable.Range(0, 64).Select(i => Task.Run(() => runtime.TryEnqueue(Request(Identity(runtime, i % 4))))).ToArray();
            var stop = runtime.StopAsync(); var submissions = await Task.WhenAll(racing).WaitAsync(Deadline); var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
            Assert.IsTrue(capacity.GetSnapshot().PeakOutstanding <= 5); Assert.IsTrue(capacity.GetSnapshot().Accepted is >= 4 and <= 5);
            Assert.IsTrue(submissions.All(s => s.Admission is CommunicationCommandAdmission.Accepted or CommunicationCommandAdmission.HostCapacityFull or CommunicationCommandAdmission.Stopping));
            Release(probe); await stop.WaitAsync(Deadline);
            await Task.WhenAll(initial.Concat(submissions).Select(s => s.Ticket.Completion)).WaitAsync(Deadline);
            Assert.AreEqual(4, sessions.Sum(s => s.Writes)); Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0L, capacity.GetSnapshot().OutstandingBytes);
        }
        finally { await Cleanup(host, probe); }
    }
}
