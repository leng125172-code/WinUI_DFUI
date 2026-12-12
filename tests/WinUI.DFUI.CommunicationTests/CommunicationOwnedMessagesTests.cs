using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationOwnedMessagesTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly DateTimeOffset Received = new(2026, 12, 12, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("message-device", 1, Guid.NewGuid());
    private static CommunicationDeviceDefinition Definition() => new("message-device", "Fixture", "fixture:message");
    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], Received);

    private static CommunicationSessionOwner Owner(ICommunicationSessionLifetime driver, CommunicationSessionId session,
        CommunicationMessageInboxOptions? inboxOptions = null, TimeSpan? grace = null)
        => CommunicationSessionOwner.CreateWithMessages(new ControlledSessionFactory((_, _) => driver),
            Definition(), session, new(stopGracePeriod: grace ?? TimeSpan.FromSeconds(2)), null, null,
            null, null, new(inboxOptions));

    [TestMethod]
    public async Task MessageReceiverIsColdUntilExplicitOpenCompletes()
    {
        var session = Session();
        var driver = new MessageDriver(new() { HoldOpen = true });
        var owner = Owner(driver, session);
        try
        {
            Assert.IsNull(owner.GetMessageSnapshot());
            await owner.StartAsync();
            await driver.Lifetime.OpenGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(driver.ReceiveStarted.IsCompleted);
            Assert.IsNull(owner.GetMessageSnapshot());
            driver.Lifetime.OpenGate.Release();
            await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            Assert.IsNotNull(owner.GetMessageSnapshot());
        }
        finally { driver.AllowReceive(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    [TestMethod]
    public async Task ExplicitMessageOptInRequiresAnActualReceiverAndReleasesTheSession()
    {
        var driver = new ControlledSessionLifetime();
        var owner = Owner(driver, Session());
        await owner.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Ready.WaitAsync(Deadline));
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
        Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageNotSupported));
        Assert.AreEqual(CommunicationFailureKind.UnsupportedOperation, owner.GetSnapshot().Faults[0].Kind);
        Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        Assert.AreEqual(1, driver.DisposeCalls);
        await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.DisposeAsync().AsTask());
    }

    [TestMethod]
    public async Task OwnedReceiverDeliversOneMessageAndRejectsAnotherGeneration()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.Send(Message(new(session.DeviceId, session.Generation + 1, Guid.NewGuid()), 0));
            driver.Send(Message(session, 0));
            var read = await owner.ReadMessagesAsync().WaitAsync(Deadline);
            Assert.AreEqual(session, read.Session);
            Assert.AreEqual(1, read.Messages.Count);
            Assert.AreEqual(0L, read.Messages[0].Sequence);
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.RejectedWrongSession);
            await owner.StopAsync().WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.AreEqual(0L, owner.GetMessageSnapshot()!.UndeliveredOnDispose);
        }
        finally { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    [TestMethod]
    public async Task StopWaitsForOriginalReceiveEnumeratorDespiteCancellationAndAbort()
    {
        var session = Session();
        var driver = new MessageDriver(holdReceive: true);
        var owner = Owner(driver, session, grace: TimeSpan.Zero);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            var stop = owner.StopAsync();
            await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.StopCalls);
            Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
            driver.AllowReceive();
            await stop.WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.IsTrue(owner.GetMessageSnapshot()!.Disposed);
        }
        finally { driver.AllowReceive(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    [TestMethod]
    public async Task FullInboxFailsSessionAndReportsUndeliveredMessageWithoutPretendingDelivery()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session, new(maximumMessages: 1));
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.Send(Message(session, 0));
            driver.Send(Message(session, 1));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageBufferRejected));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            var snapshot = owner.GetMessageSnapshot()!;
            Assert.AreEqual(1L, snapshot.Accepted);
            Assert.AreEqual(1L, snapshot.UndeliveredOnDispose);
            Assert.AreEqual(1L, snapshot.RejectedCapacity);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    [TestMethod]
    public async Task StopWaitsForReceiverCancellationCallbackBeforeSessionStop()
    {
        var session = Session();
        // Keep the enumerator alive after cancellation so the registered callback cannot
        // be removed before CancelAsync gets to run it on a busy Windows runner.
        var driver = new MessageDriver(holdReceive: true, holdCancellationCallback: true);
        var owner = Owner(driver, session, grace: TimeSpan.Zero);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            var stop = Task.Run(() => owner.StopAsync());
            await driver.CancellationCallbackEntered.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.StopCalls);
            driver.AllowReceive();
            driver.AllowCancellationCallback();
            await stop.WaitAsync(Deadline);
            Assert.AreEqual(1, driver.Lifetime.StopCalls);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally { driver.AllowReceive(); driver.AllowCancellationCallback(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    [TestMethod]
    public async Task UnexpectedMessageStreamEndFailsTheSessionInsteadOfClaimingHealthyStop()
    {
        var session = Session();
        var driver = new MessageDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync(); await owner.Ready.WaitAsync(Deadline);
            await driver.ReceiveStarted.WaitAsync(Deadline);
            driver.EndStream();
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageStreamEndedUnexpectedly));
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    private sealed class MessageDriver : ICommunicationSessionLifetime, ICommunicationMessageReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(8);
        private readonly TaskCompletionSource _receiveGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _receiveStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _cancellationCallbackEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _cancellationCallbackGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly bool _holdCancellationCallback;

        public MessageDriver(ControlledSessionSettings? settings = null, bool holdReceive = false,
            bool holdCancellationCallback = false)
        {
            Lifetime = new(settings);
            _holdCancellationCallback = holdCancellationCallback;
            if (!holdReceive) AllowReceive();
            if (!holdCancellationCallback) AllowCancellationCallback();
        }

        public ControlledSessionLifetime Lifetime { get; }
        public Task ReceiveStarted => _receiveStarted.Task;
        public Task CancellationCallbackEntered => _cancellationCallbackEntered.Task;
        public Task Stopped => Lifetime.Stopped;
        public void AllowReceive() => _receiveGate.TrySetResult();
        public void AllowCancellationCallback() => _cancellationCallbackGate.TrySetResult();
        public void EndStream() => _incoming.Writer.TryComplete();
        public void Send(CommunicationMessageEnvelope message)
            => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        public Task OpenAsync(CancellationToken cancellationToken) => Lifetime.OpenAsync(cancellationToken);
        public void RequestAbort() => Lifetime.RequestAbort();
        public Task StopAsync(CancellationToken cancellationToken) => Lifetime.StopAsync(cancellationToken);
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();

        public async IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
            [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            using var registration = _holdCancellationCallback
                ? cancellationToken.UnsafeRegister(_ =>
                {
                    _cancellationCallbackEntered.TrySetResult();
                    _cancellationCallbackGate.Task.GetAwaiter().GetResult();
                }, null)
                : default;
            _receiveStarted.TrySetResult();
            await _receiveGate.Task.ConfigureAwait(false); // Deliberately ignores cancellation in the held case.
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
                yield return message;
        }
    }
}
