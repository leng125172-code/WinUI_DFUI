using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationSessionOwnerTests
{
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(10);
    private static CommunicationDeviceDefinition Definition() => new("sim-device", "模拟设备", "test:lifetime");
    private static CommunicationSessionOwner Owner(ICommunicationSessionFactory factory,
        CommunicationSessionOwnerOptions? options = null, TimeProvider? clock = null,
        ILogger<CommunicationSessionOwner>? logger = null) => new(factory, Definition(),
            new("sim-device", 1, Guid.NewGuid()), options ?? new(TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(1)), clock, logger);
    private static ControlledSessionFactory Factory(ControlledSessionLifetime session) => new((_, _) => session);

    private static async Task Cleanup(CommunicationSessionOwner owner, ControlledSessionLifetime session)
    {
        session.OpenGate.Release(); session.StopGate.Release(); session.AbortGate.Release(); session.DisposeGate.Release(); session.CancellationGate.Release();
        session.ConfirmStopped();
        try { await owner.DisposeAsync().AsTask().WaitAsync(Budget); }
        catch (CommunicationSessionLifecycleException) { /* Expected adversarial fixture failure, no real handles. */ }
    }

    [TestMethod]
    public async Task ConstructionDoesNotCreateASessionAndExplicitStartDoesNotWaitForHandshake()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var factory = Factory(session);
        var owner = Owner(factory);
        try
        {
            Assert.AreEqual(0, factory.CreateCalls);
            await owner.StartAsync().WaitAsync(Budget);
            await session.OpenGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(owner.Ready.IsCompleted);
            Assert.AreEqual(1, factory.CreateCalls);
            Assert.AreEqual(CommunicationSessionState.Opening, owner.GetSnapshot().State);
            Assert.AreEqual(1, owner.GetSnapshot().ActiveLifecycleCalls);
            await owner.StartAsync();
            Assert.AreEqual(1, factory.CreateCalls);
            session.OpenGate.Release();
            await owner.Ready.WaitAsync(Budget);
            Assert.AreEqual(CommunicationSessionState.Online, owner.GetSnapshot().State);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task TransportAlreadyStoppedDuringOpenCannotBecomeReadyOrDisposeBeforeOpenReturns()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            session.ConfirmStopped();
            Assert.IsFalse(owner.Ready.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.IsFalse(owner.Ready.IsCompletedSuccessfully); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.TransportStoppedUnexpectedly));
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task StopWaitsForTheActualStopMethodEvenIfStoppedWasSignalledEarly()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
            session.ConfirmStopped(); // Deliberately inconsistent fixture: method itself is still in flight.
            Assert.IsFalse(stop.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(1, session.ActiveStopCalls);
            session.StopGate.Release(); await stop.WaitAsync(Budget);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsFalse(owner.GetSnapshot().HasOwnedSession);
            CollectionAssert.AreEqual(new[] { "open-enter", "open-exit", "stop-enter", "stop-exit", "dispose-enter", "dispose-exit" }, session.Events.ToArray());
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task StopMethodReturningWithoutStoppedDoesNotReleaseOrDispose()
    {
        var session = new ControlledSessionLifetime(new() { HoldStoppedSignal = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopFinished.WaitAsync(Budget);
            Assert.IsFalse(stop.IsCompleted); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.AreEqual(0, session.DisposeCalls);
            session.ConfirmStopped(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task CancellingOneStopWaitKeepsTheSameUnderlyingTeardownAndDoesNotDisposeAnOpenCall()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true });
        var factory = Factory(session); var owner = Owner(factory, new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            using var cancel = new CancellationTokenSource(); var first = owner.StopAsync(cancel.Token);
            await session.AbortGate.Reached.WaitAsync(Budget);
            cancel.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await first);
            session.ConfirmStopped(); // Cannot override the unfinished Open call.
            Assert.IsFalse(owner.Completion.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.IsTrue(owner.Ready.IsCanceled);
            Assert.AreEqual(0, session.StopCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.AreEqual(1, session.ActiveOpenCalls); Assert.IsTrue(owner.GetSnapshot().StopRequested);
            var second = owner.StopAsync();
            Assert.IsFalse(second.IsCompleted); Assert.AreEqual(1, factory.CreateCalls);
            session.OpenGate.Release(); await second.WaitAsync(Budget);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.AbortCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.AreEqual(0, owner.GetSnapshot().ActiveLifecycleCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task ACooperativeOpenUnwindsOnStartupCancellationAndRollsBackOnce()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true, HonorOpenCancellation = true });
        var owner = Owner(Factory(session)); using var startup = new CancellationTokenSource();
        try
        {
            await owner.StartAsync(startup.Token); await session.OpenGate.Reached.WaitAsync(Budget);
            startup.Cancel();
            await owner.Completion.WaitAsync(Budget);
            Assert.IsTrue(owner.Ready.IsCanceled);
            Assert.AreEqual(0, session.ActiveOpenCalls); Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task AStillRunningCancellationCallbackMustReturnBeforeSessionDisposal()
    {
        var session = new ControlledSessionLifetime(new() { HoldCancellationCallback = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stopping = owner.StopAsync();
            await session.CancellationGate.Reached.WaitAsync(Budget); await session.StopFinished.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.ActiveCancellationCallbacks); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(stopping.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            session.CancellationGate.Release(); await stopping.WaitAsync(Budget);
            Assert.AreEqual(0, session.ActiveCancellationCallbacks); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task CancellationCallbackFailureIsObservedWithoutSkippingRealResourceCleanup()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.CancellationCallback }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.CancellationCallbackFailed));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, session.ActiveCancellationCallbacks);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task CancellingTheStartupTokenAfterReadyDoesNotStopAnOnlineSession()
    {
        var session = new ControlledSessionLifetime(); var owner = Owner(Factory(session));
        using var startup = new CancellationTokenSource();
        try
        {
            await owner.StartAsync(startup.Token); await owner.Ready.WaitAsync(Budget);
            startup.Cancel();
            Assert.AreEqual(CommunicationSessionState.Online, owner.GetSnapshot().State);
            Assert.IsFalse(owner.GetSnapshot().StopRequested); Assert.AreEqual(0, session.StopCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task SlowColdCreationDoesNotUseTheOpeningDeadlineBeforeOpenWasCalled()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(10)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(10)).WaitAsync(Budget);
            clock.Advance(TimeSpan.FromSeconds(3));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
            Assert.IsFalse(owner.Ready.IsCompleted); Assert.IsFalse(owner.GetSnapshot().StopRequested);
            release.TrySetResult(); await session.OpenGate.Reached.WaitAsync(Budget);
            session.OpenGate.Release(); await owner.Ready.WaitAsync(Budget);
            Assert.AreEqual(0, owner.GetSnapshot().Failures.Count);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task ColdFactoryDeadlineIsSeparateAndCannotFabricateCompletionOfTheOriginalCreate()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(5)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(5)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(5));
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.FactoryTimedOut, error.Failure);
            Assert.IsFalse(owner.Completion.IsCompleted); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(1, owner.GetSnapshot().ActiveLifecycleCalls);
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(0, session.AbortCalls);
            release.TrySetResult();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task DelayedTimerDispatchCannotTurnAnExpiredOpenIntoOnlineSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(3), TimeSpan.Zero), clock);
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget);
            clock.ElapseWithoutRunningTimers(TimeSpan.FromSeconds(3)); // Exact deadline is not success.
            session.OpenGate.Release();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenTimedOut, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task DelayedTimerDispatchCannotStartOpeningAfterColdCreationExceededItsBudget()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var session = new ControlledSessionLifetime(); var clock = new ManualCommunicationTimeProvider();
        var factory = new ControlledSessionFactory((_, _) => { entered.TrySetResult(); release.Task.GetAwaiter().GetResult(); return session; });
        var owner = Owner(factory, new(TimeSpan.FromSeconds(3), TimeSpan.Zero, TimeSpan.FromSeconds(5)), clock);
        try
        {
            await owner.StartAsync(); await entered.Task.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(5)).WaitAsync(Budget);
            clock.ElapseWithoutRunningTimers(TimeSpan.FromSeconds(6)); release.TrySetResult();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.FactoryTimedOut, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(0, session.OpenCalls); Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { release.TrySetResult(); await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task AbortGraceAlsoAppliesToCancellationCallbacksAfterStopAndStoppedHaveReturned()
    {
        var session = new ControlledSessionLifetime(new() { HoldCancellationCallback = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(4)), clock);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopFinished.WaitAsync(Budget);
            await session.CancellationGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(4)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(4));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully); Assert.IsFalse(stop.IsCompleted);
            Assert.AreEqual(0, session.DisposeCalls); Assert.AreEqual(1, session.ActiveCancellationCallbacks);
            session.CancellationGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, session.AbortCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task OpeningFailureRollsBackAndNeverCopiesTheVendorExceptionIntoDiagnostics()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Open });
        var logger = new CapturingLogger(); var owner = Owner(Factory(session), logger: logger);
        try
        {
            await owner.StartAsync();
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenFailed, error.Failure);
            Assert.IsFalse(error.ToString().Contains("fixture-sensitive-driver-detail", StringComparison.Ordinal));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            await owner.ResourcesReleased.WaitAsync(Budget);
            Assert.AreEqual(1, session.StopCalls); Assert.AreEqual(1, session.DisposeCalls);
            Assert.AreEqual(CommunicationSessionState.Faulted, owner.GetSnapshot().State);
            Assert.IsFalse(logger.Messages.Any(message => message.Contains("fixture-sensitive-driver-detail", StringComparison.Ordinal)));
            Assert.IsTrue(logger.Messages.Any(message => message.Contains("OpenFailed", StringComparison.Ordinal)));
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task FactoryThrowAndNullResultAreObservableFailuresWithoutInventingAnOwnedSession()
    {
        foreach (var returnsNull in new[] { false, true })
        {
            var factory = new ControlledSessionFactory((_, _) => returnsNull ? null! : throw new InvalidOperationException("fixture-sensitive-driver-detail"));
            var owner = Owner(factory);
            try
            {
                await owner.StartAsync();
                var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
                Assert.AreEqual(CommunicationSessionFailure.FactoryFailed, error.Failure);
                Assert.IsFalse(owner.GetSnapshot().HasOwnedSession);
                Assert.AreEqual(0, owner.GetSnapshot().DisposeAttempts);
                Assert.AreEqual(1, factory.CreateCalls);
                Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            }
            finally
            {
                await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            }
        }
    }

    [TestMethod]
    public async Task VirtualOpenDeadlineRequestsAbortButKeepsTheOriginalCallAndOwnershipUntilItReallyEnds()
    {
        var session = new ControlledSessionLifetime(new() { HoldOpen = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(2)), clock);
        try
        {
            await owner.StartAsync(); await session.OpenGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(3)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(3));
            await session.AbortGate.Reached.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Ready.WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.OpenTimedOut, error.Failure);
            Assert.IsTrue(owner.GetSnapshot().HasOwnedSession); Assert.AreEqual(1, session.ActiveOpenCalls);
            Assert.AreEqual(0, session.StopCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted); Assert.IsFalse(owner.Completion.IsCompleted);
            session.OpenGate.Release();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(1, session.AbortCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(0, clock.PendingTimers);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task VirtualStopGraceRequestsAbortExactlyOnceWithoutReturningFalseShutdownSuccess()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true }); var clock = new ManualCommunicationTimeProvider();
        var owner = Owner(Factory(session), new(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(4)), clock);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
            await clock.WaitForTimerScheduledAsync(TimeSpan.FromSeconds(4)).WaitAsync(Budget); clock.Advance(TimeSpan.FromSeconds(4));
            await session.AbortGate.Reached.WaitAsync(Budget);
            Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(0, session.DisposeCalls);
            Assert.AreEqual(1, session.ActiveStopCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            session.StopGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.AbortCalls); Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, clock.PendingTimers);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task ABrokenBlockingAbortMustAlsoReturnBeforeDisposalCanBegin()
    {
        var session = new ControlledSessionLifetime(new() { HoldStop = true, HoldAbort = true });
        var owner = Owner(Factory(session), new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget); await session.AbortGate.Reached.WaitAsync(Budget);
            session.StopGate.Release(); await session.StopFinished.WaitAsync(Budget);
            Assert.IsTrue(session.Stopped.IsCompletedSuccessfully);
            Assert.AreEqual(1, session.ActiveAbortCalls); Assert.AreEqual(0, session.DisposeCalls);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted); Assert.IsFalse(stop.IsCompleted);
            session.AbortGate.Release(); await stop.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.AreEqual(0, owner.GetSnapshot().ActiveAbortCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task StopAndAbortFailuresRemainObservableEvenWhenResourcesCanFinallyBeReleased()
    {
        foreach (var fault in new[] { ControlledSessionFaults.Stop, ControlledSessionFaults.Abort })
        {
            var session = new ControlledSessionLifetime(new() { HoldStop = true, Faults = fault });
            var owner = Owner(Factory(session), new(TimeSpan.FromMinutes(1), TimeSpan.Zero));
            try
            {
                await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
                var stop = owner.StopAsync(); await session.StopGate.Reached.WaitAsync(Budget);
                await session.AbortGate.Reached.WaitAsync(Budget); session.StopGate.Release();
                await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await stop.WaitAsync(Budget));
                Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, session.DisposeCalls);
                Assert.IsTrue(owner.GetSnapshot().Failures.Contains(fault == ControlledSessionFaults.Stop
                    ? CommunicationSessionFailure.StopFailed : CommunicationSessionFailure.AbortFailed));
            }
            finally { await Cleanup(owner, session); }
        }
    }

    [TestMethod]
    public async Task FaultedStoppedSignalIsNotPermissionToDisposeUnknownBackgroundResources()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.StoppedSignal }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.StoppedSignalFailed, error.Failure);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.ResourcesReleased);
            Assert.AreEqual(0, session.DisposeCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.AreEqual(CommunicationSessionState.Faulted, owner.GetSnapshot().State);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task DisposalFailureIsNotRetriedAndDoesNotPretendThatOwnershipWasReleased()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Dispose }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.StopAsync().WaitAsync(Budget));
            Assert.AreEqual(CommunicationSessionFailure.DisposeFailed, error.Failure);
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.GetSnapshot().HasOwnedSession);
            Assert.IsTrue(owner.ResourcesReleased.IsFaulted);
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.DisposeAsync().AsTask().WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls);
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task DisposalWaitsForTheActualDisposeCallAndIsIdempotentAcrossConcurrentCallers()
    {
        var session = new ControlledSessionLifetime(new() { HoldDispose = true }); var owner = Owner(Factory(session));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Budget);
            var first = owner.DisposeAsync().AsTask(); var second = owner.DisposeAsync().AsTask();
            await session.DisposeGate.Reached.WaitAsync(Budget);
            Assert.AreSame(first, second); Assert.IsFalse(first.IsCompleted);
            Assert.AreEqual(1, session.ActiveDisposeCalls); Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            session.DisposeGate.Release(); await first.WaitAsync(Budget);
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.ThrowsExactly<InvalidOperationException>(() => owner.StartAsync());
        }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task StopBeforeStartAndPreCancelledStartNeverCreateASession()
    {
        var session = new ControlledSessionLifetime(); var factory = Factory(session); var owner = Owner(factory);
        using var cancel = new CancellationTokenSource(); cancel.Cancel();
        Assert.ThrowsExactly<OperationCanceledException>(() => owner.StartAsync(cancel.Token));
        Assert.AreEqual(0, factory.CreateCalls);
        await owner.StopAsync(); await owner.DisposeAsync();
        Assert.AreEqual(0, factory.CreateCalls); Assert.IsTrue(owner.Ready.IsCanceled);
        Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.ThrowsExactly<InvalidOperationException>(() => owner.StartAsync());
    }

    [TestMethod]
    public async Task IndependentOwnersHaveDifferentConnectionIdentitiesAndStoppingOneDoesNotAffectTheOther()
    {
        var sessions = new ConcurrentDictionary<Guid, ControlledSessionLifetime>();
        var factory = new ControlledSessionFactory((_, id) => { var s = new ControlledSessionLifetime(); sessions[id.ConnectionId] = s; return s; });
        var first = Owner(factory); var second = Owner(factory);
        try
        {
            await first.StartAsync(); await second.StartAsync(); await Task.WhenAll(first.Ready, second.Ready).WaitAsync(Budget);
            Assert.AreNotEqual(first.Session.ConnectionId, second.Session.ConnectionId);
            await first.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(1, sessions[first.Session.ConnectionId].DisposeCalls);
            Assert.AreEqual(0, sessions[second.Session.ConnectionId].StopCalls);
            Assert.AreEqual(CommunicationSessionState.Online, second.GetSnapshot().State);
            await second.StopAsync().WaitAsync(Budget);
            Assert.AreEqual(2, factory.CreateCalls);
        }
        finally
        {
            await first.DisposeAsync(); await second.DisposeAsync();
        }
    }

    [TestMethod]
    public async Task DriverFactoryCanQueryStateFromAnotherThreadWithoutTheOwnersStateLockBeingHeld()
    {
        var session = new ControlledSessionLifetime(); CommunicationSessionOwner? owner = null;
        var factory = new ControlledSessionFactory((_, _) =>
        {
            var snapshot = Task.Run(() => owner!.GetSnapshot()).WaitAsync(Budget).GetAwaiter().GetResult();
            Assert.AreEqual(1, snapshot.ActiveLifecycleCalls);
            return session;
        });
        owner = Owner(factory);
        try { await owner.StartAsync(); await owner.Ready.WaitAsync(Budget); }
        finally { await Cleanup(owner, session); }
    }

    [TestMethod]
    public async Task DiagnosticProviderFailureDoesNotSkipPhysicalRollback()
    {
        var session = new ControlledSessionLifetime(new() { Faults = ControlledSessionFaults.Open });
        var owner = Owner(Factory(session), logger: new CapturingLogger { Throw = true });
        try
        {
            await owner.StartAsync();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(async () => await owner.Completion.WaitAsync(Budget));
            Assert.AreEqual(1, session.DisposeCalls); Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.IsTrue(owner.GetSnapshot().DiagnosticFailures >= 1);
        }
        finally { await Cleanup(owner, session); }
    }

    private sealed class CapturingLogger : ILogger<CommunicationSessionOwner>
    {
        public ConcurrentQueue<string> Messages { get; } = new();
        public bool Throw { get; init; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        { if (Throw) throw new InvalidOperationException("fixture-logger-failure"); Messages.Enqueue(formatter(state, exception)); }
    }
}
