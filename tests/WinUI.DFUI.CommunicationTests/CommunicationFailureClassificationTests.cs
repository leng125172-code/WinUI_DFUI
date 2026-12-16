using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationFailureClassificationTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);

    [TestMethod]
    [DataRow(CommunicationFailureKind.Unknown)]
    [DataRow(CommunicationFailureKind.TransientTransport)]
    [DataRow(CommunicationFailureKind.Timeout)]
    [DataRow(CommunicationFailureKind.AuthenticationDenied)]
    [DataRow(CommunicationFailureKind.AuthorizationDenied)]
    [DataRow(CommunicationFailureKind.LicenseDenied)]
    [DataRow(CommunicationFailureKind.InvalidConfiguration)]
    [DataRow(CommunicationFailureKind.UnsupportedOperation)]
    [DataRow(CommunicationFailureKind.ProtocolViolation)]
    [DataRow(CommunicationFailureKind.ResourceFailure)]
    public async Task ExplicitOpenMarkerPreservesKindWithoutCopyingSdkData(CommunicationFailureKind kind)
    {
        var marker = new CommunicationTransportException(kind); marker.Data["endpoint"] = "fixture-secret";
        await using var h = new Harness("open", marker); await h.Owner.StartAsync();
        var ready = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => h.Owner.Ready.WaitAsync(Deadline));
        await h.FinishFailure(); var snapshot = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationSessionFailure.OpenFailed, ready.Failure); Assert.AreEqual(kind, ready.Kind);
        Assert.AreEqual(kind, snapshot.Faults.Single().Kind); Assert.AreEqual(CommunicationSessionFailure.OpenFailed, await h.Owner.FailureObserved);
        Assert.IsNull(ready.InnerException); Assert.AreEqual(0, ready.Data.Count);
        Assert.IsFalse(ready.ToString().Contains("fixture-secret")); Assert.IsFalse(JsonSerializer.Serialize(snapshot).Contains("fixture-secret"));
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
    }

    [TestMethod]
    [DataRow("factory")]
    [DataRow("open")]
    [DataRow("read")]
    public async Task GenericErrorTextIsNeverUsedToGuessTransportOrLicenseCategory(string phase)
    {
        await using var h = new Harness(phase, new InvalidOperationException("fixture-secret transient network license denied", new Exception("fixture-secret")));
        await h.Owner.StartAsync();
        if (phase == "read") { await h.Owner.Ready.WaitAsync(Deadline); await h.Driver.ReadGate.Reached.WaitAsync(Deadline); h.Driver.ReadGate.Release(); }
        await h.FinishFailure(); var snapshot = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationFailureKind.Unknown, snapshot.Faults.Single().Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(snapshot.Faults, 0).Decision);
        Assert.IsFalse(JsonSerializer.Serialize(snapshot).Contains("fixture-secret"));
    }

    [TestMethod]
    public async Task ExplicitFactoryFailureIsPreservedButCannotStartAnotherFactoryByItself()
    {
        await using var h = new Harness("factory", new CommunicationTransportException(CommunicationFailureKind.TransientTransport));
        await h.Owner.StartAsync(); await h.FinishFailure();
        Assert.AreEqual(CommunicationSessionFailure.FactoryFailed, h.Owner.GetSnapshot().Faults.Single().Failure);
        Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
        h.Clock.Advance(TimeSpan.FromHours(1)); Assert.AreEqual(1, h.Factory.CreateCalls); Assert.AreEqual(0, h.Driver.Lifetime.OpenCalls);
    }

    [TestMethod]
    public async Task ExplicitReadMarkerReachesFinalSnapshotAndCompletionException()
    {
        await using var h = new Harness("read", new CommunicationTransportException(CommunicationFailureKind.AuthenticationDenied));
        await h.StartReading(); h.Driver.ReadGate.Release();
        var error = await h.FinishFailure(); Assert.AreEqual(CommunicationFailureKind.AuthenticationDenied, error.Kind);
        Assert.AreEqual(CommunicationSessionFailure.ReadFailed, error.Failure);
        Assert.AreEqual(CommunicationFailureKind.AuthenticationDenied, h.Owner.GetSnapshot().Faults.Single().Kind);
    }

    [TestMethod]
    public async Task LateLicenseFailureAfterTimeoutCannotBeHiddenAndMakeRetryEligible()
    {
        await using var h = new Harness("read", new CommunicationTransportException(CommunicationFailureKind.LicenseDenied)); await h.StartReading();
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        var before = h.Owner.GetSnapshot(); Assert.AreEqual(CommunicationFailureKind.Timeout, before.Faults.Single().Kind);
        Assert.IsFalse(h.Owner.ResourcesReleased.IsCompleted); Assert.AreEqual(1, h.Budget.GetSnapshot().Active);
        h.Driver.ReadGate.Release(); var error = await h.FinishFailure(); var after = h.Owner.GetSnapshot();
        Assert.AreEqual(CommunicationFailureKind.Timeout, error.Kind); // First error is historical, not the entire retry decision.
        Assert.AreEqual(1, before.Faults.Count); Assert.AreEqual(2, after.Faults.Count);
        Assert.AreEqual(CommunicationFailureKind.LicenseDenied, after.Faults[1].Kind);
        var plan = Policy().Evaluate(after.Faults, 0);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, plan.Decision); Assert.AreEqual(CommunicationFailureKind.LicenseDenied, plan.BlockingFault!.Kind);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<CommunicationSessionFault>)after.Faults).Clear());
        Assert.AreEqual(1, h.Factory.CreateCalls); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task UnexpectedLateReadExceptionDuringRequestedStopStillRemainsFailureEvidence(int errorKind)
    {
        Exception failure = errorKind == 0 ? new InvalidOperationException("fixture-secret") :
            errorKind == 1 ? new OperationCanceledException() : new OperationCanceledException(new CancellationToken(true));
        await using var h = new Harness("read", failure); await h.StartReading();
        var stop = h.Owner.StopAsync(); h.Driver.ReadGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationFailureKind.Unknown, error.Kind); Assert.AreEqual(CommunicationSessionFailure.ReadFailed, error.Failure);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnrelatedCancellationAfterReadTimeoutBlocksRetry(bool foreignToken)
    {
        await using var h = new Harness("read", foreignToken ? new OperationCanceledException(new CancellationToken(true)) : new OperationCanceledException());
        await h.StartReading(); await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout);
        Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, await h.Owner.FailureObserved.WaitAsync(Deadline));
        h.Driver.ReadGate.Release(); await h.FinishFailure();
        Assert.AreEqual(2, h.Owner.GetSnapshot().Faults.Count);
        Assert.AreEqual(CommunicationFailureKind.Unknown, h.Owner.GetSnapshot().Faults[1].Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task UnrelatedOpenCancellationDuringStopIsNotSilentlyDiscarded(bool foreignToken)
    {
        await using var h = new Harness("open", foreignToken ? new OperationCanceledException(new CancellationToken(true)) : new OperationCanceledException(), holdOpen: true);
        await h.Owner.StartAsync(); await h.Driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
        var stop = h.Owner.StopAsync(); h.Driver.Lifetime.OpenGate.Release();
        var error = await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => stop.WaitAsync(Deadline));
        Assert.AreEqual(CommunicationSessionFailure.OpenFailed, error.Failure); Assert.AreEqual(CommunicationFailureKind.Unknown, error.Kind);
        Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
    }

    [TestMethod]
    public async Task ExpectedOpenCancellationWithExactOwnerTokenDoesNotCreateAFault()
    {
        await using var h = new Harness("open", holdOpen: true, honorOpenCancellation: true);
        await h.Owner.StartAsync(); await h.Driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Owner.GetSnapshot().Faults.Count); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ReadTimeoutWithExactTokenCancellationPreservesOnlyItsTimeoutEvidence()
    {
        await using var h = new Harness("read", honorCancellation: true); await h.StartReading();
        await h.Clock.WaitForTimerScheduledAsync(ReadTimeout).WaitAsync(Deadline); h.Clock.Advance(ReadTimeout); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.ReadTimedOut, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.Timeout, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.RetryEligible, Policy().Evaluate([fault], 0).Decision);
        Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task ExpectedReadCancellationDuringStopDoesNotCreateAFault()
    {
        await using var h = new Harness("read", honorCancellation: true); await h.StartReading(); await h.Owner.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(0, h.Owner.GetSnapshot().Faults.Count); Assert.IsTrue(h.Owner.ResourcesReleased.IsCompletedSuccessfully);
    }

    [TestMethod]
    public async Task InvalidReadEvidenceHasExplicitProtocolViolationCategory()
    {
        await using var h = new Harness("read", invalidValue: true); await h.StartReading(); h.Driver.ReadGate.Release(); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.ReadEvidenceInvalid, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.ProtocolViolation, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([fault], 0).Decision);
    }

    [TestMethod]
    public async Task UnexplainedStoppedSignalRemainsUnknownInsteadOfGuessingNetworkFailure()
    {
        await using var h = new Harness("none"); await h.Owner.StartAsync(); await h.Owner.Ready.WaitAsync(Deadline);
        h.Driver.Lifetime.ConfirmStopped(); await h.FinishFailure();
        var fault = h.Owner.GetSnapshot().Faults.Single(); Assert.AreEqual(CommunicationSessionFailure.TransportStoppedUnexpectedly, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.Unknown, fault.Kind); Assert.AreEqual(CommunicationReconnectDecision.NotRetryable, Policy().Evaluate([fault], 0).Decision);
    }

    [TestMethod]
    public async Task TransientLabelCannotMakeFailedDisposalOrUnknownReleaseSafeForRetry()
    {
        await using var h = new Harness("open", new CommunicationTransportException(CommunicationFailureKind.TransientTransport), failDispose: true);
        await h.Owner.StartAsync(); await h.FinishFailure();
        Assert.IsFalse(h.Owner.ResourcesReleased.IsCompletedSuccessfully); Assert.IsTrue(h.Owner.GetSnapshot().HasOwnedSession);
        Assert.AreEqual(CommunicationReconnectDecision.UnsafeLifecycle, Policy().Evaluate(h.Owner.GetSnapshot().Faults, 0).Decision);
        Assert.AreEqual(1, h.Factory.CreateCalls); Assert.AreEqual(1, h.Driver.Lifetime.DisposeCalls);
    }

    [TestMethod]
    public void RuntimeKnownFaultKindsRemainCompatibleWithExistingLifecycleConstructor()
    {
        Assert.AreEqual(CommunicationFailureKind.Timeout, new CommunicationSessionLifecycleException(CommunicationSessionFailure.OpenTimedOut).Kind);
        Assert.AreEqual(CommunicationFailureKind.Timeout, new CommunicationSessionLifecycleException(CommunicationSessionFailure.FactoryTimedOut).Kind);
        Assert.AreEqual(CommunicationFailureKind.UnsupportedOperation, new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadNotSupported).Kind);
        Assert.AreEqual(CommunicationFailureKind.ResourceFailure, new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadBudgetUnavailable).Kind);
        Assert.AreEqual(CommunicationFailureKind.Unknown, new CommunicationSessionLifecycleException(CommunicationSessionFailure.OpenFailed).Kind);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSessionLifecycleException((CommunicationSessionFailure)99));
    }

    private static CommunicationReconnectPolicy Policy() => new(new(enabled: true));
    private sealed class Harness : IAsyncDisposable
    {
        public Harness(string phase, Exception? error = null, bool honorCancellation = false, bool invalidValue = false, bool failDispose = false,
            bool holdOpen = false, bool honorOpenCancellation = false)
        {
            Driver = new(phase == "open" ? error : null, phase == "read" ? error : null, honorCancellation, invalidValue, failDispose, holdOpen, honorOpenCancellation);
            Factory = new((_, _) => phase == "factory" ? throw error! : Driver);
            var identity = new CommunicationSessionId("D", 1, Guid.NewGuid());
            Owner = new(Factory, new("D", "Fixture", "fixture"), identity,
                new(TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1)), Clock, null, null,
                phase == "read" ? new(new([new CommunicationReadPoint("P", "A", CommunicationValueKind.Int64)]), Budget, Hub, new(readTimeout: ReadTimeout)) : null);
        }
        public ManualCommunicationTimeProvider Clock { get; } = new();
        public CommunicationSampleHub Hub { get; } = new();
        public CommunicationIoBudget Budget { get; } = new();
        public ControlledSessionFactory Factory { get; }
        public Driver Driver { get; }
        public CommunicationSessionOwner Owner { get; }
        public async Task StartReading() { await Owner.StartAsync(); await Owner.Ready.WaitAsync(Deadline); await Driver.ReadGate.Reached.WaitAsync(Deadline); }
        public Task<CommunicationSessionLifecycleException> FinishFailure() => Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => Owner.Completion.WaitAsync(Deadline));
        public async ValueTask DisposeAsync()
        {
            var stop = Owner.StopAsync(); Driver.ReadGate.Release(); Driver.Lifetime.OpenGate.Release();
            try { await stop.WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            try { await Owner.DisposeAsync().AsTask().WaitAsync(Deadline); } catch (CommunicationSessionLifecycleException) { }
            await Hub.DisposeAsync(); await Budget.DisposeAsync();
        }
    }
    private sealed class Driver(Exception? openError, Exception? readError, bool honorCancellation, bool invalidValue, bool failDispose, bool holdOpen, bool honorOpenCancellation)
        : ICommunicationSessionLifetime, ICommunicationReadExecutor
    {
        public ControlledSessionLifetime Lifetime { get; } = new(new() { HoldOpen = holdOpen, HonorOpenCancellation = honorOpenCancellation,
            Faults = failDispose ? ControlledSessionFaults.Dispose : ControlledSessionFaults.None });
        public Gate ReadGate { get; } = new();
        public Task Stopped => Lifetime.Stopped;
        public async Task OpenAsync(CancellationToken token)
        { await Lifetime.OpenAsync(token); if (openError is not null) throw openError; }
        public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken token)
        {
            await ReadGate.WaitAsync(honorCancellation ? token : CancellationToken.None); if (readError is not null) throw readError;
            return new(session, [new(session, "P", 0, CommunicationQuality.Good,
                invalidValue ? CommunicationValue.FromBoolean(true) : CommunicationValue.FromInt64(1), DateTimeOffset.UnixEpoch)]);
        }
        public Task StopAsync(CancellationToken token) => Lifetime.StopAsync(token);
        public void RequestAbort() => Lifetime.RequestAbort();
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();
    }
    private sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Reached => _reached.Task;
        public void Release() => _release.TrySetResult();
        public Task WaitAsync(CancellationToken token) { _reached.TrySetResult(); return _release.Task.WaitAsync(token); }
    }
}
