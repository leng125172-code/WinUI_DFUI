using System.Threading.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationAdmissionReceiverTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    private static CommunicationSessionOwner Owner(AdmissionDriver driver, CommunicationSessionId session)
        => CommunicationSessionOwner.CreateWithMessages(new ControlledSessionFactory((_, _) => driver),
            new(session.DeviceId, "Fixture", "fixture:admission"), session,
            new(stopGracePeriod: TimeSpan.Zero), null, null, null, null,
            new(new(maximumMessages: 1)));

    private static CommunicationMessageEnvelope Message(CommunicationSessionId session, long sequence)
        => new(session, "events", sequence, [42], DateTimeOffset.UnixEpoch);

    [TestMethod]
    public async Task DriverAcknowledgesOnlyMessagesAdmittedByBoundedHostInbox()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(session, 1));
            await driver.FirstAdmitted.WaitAsync(Deadline);
            Assert.AreEqual(1, driver.Acknowledgements);
            driver.Send(Message(session, 2));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(1, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Rejections);
            Assert.IsTrue(owner.GetSnapshot().Failures.Contains(CommunicationSessionFailure.MessageBufferRejected));
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.UndeliveredOnDispose);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    [TestMethod]
    public async Task OldGenerationIsNeverAcknowledged()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver();
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(new(session.DeviceId, 2, Guid.NewGuid()), 1));
            await Assert.ThrowsExactlyAsync<CommunicationSessionLifecycleException>(() => owner.Completion.WaitAsync(Deadline));
            Assert.AreEqual(0, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Rejections);
            Assert.AreEqual(1L, owner.GetMessageSnapshot()!.RejectedWrongSession);
        }
        finally
        {
            try { await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (CommunicationSessionLifecycleException) { }
        }
    }

    [TestMethod]
    public async Task StopWaitsForOriginalAdmissionCallbackWork()
    {
        var session = new CommunicationSessionId("mqtt-device", 1, Guid.NewGuid());
        var driver = new AdmissionDriver(holdAfterAdmission: true);
        var owner = Owner(driver, session);
        try
        {
            await owner.StartAsync();
            await owner.Ready.WaitAsync(Deadline);
            await driver.Started.WaitAsync(Deadline);
            driver.Send(Message(session, 1));
            await driver.FirstAdmitted.WaitAsync(Deadline);
            var stop = owner.StopAsync();
            await driver.Lifetime.AbortGate.Reached.WaitAsync(Deadline);
            Assert.IsFalse(stop.IsCompleted);
            Assert.IsFalse(owner.ResourcesReleased.IsCompleted);
            Assert.AreEqual(0, driver.Lifetime.DisposeCalls);
            driver.AllowCompletion();
            await stop.WaitAsync(Deadline);
            Assert.IsTrue(owner.ResourcesReleased.IsCompletedSuccessfully);
            Assert.AreEqual(0, driver.Acknowledgements);
            Assert.AreEqual(1, driver.Lifetime.DisposeCalls);
        }
        finally { driver.AllowCompletion(); await owner.DisposeAsync().AsTask().WaitAsync(Deadline); }
    }

    private sealed class AdmissionDriver : ICommunicationSessionLifetime, ICommunicationMessageAdmissionReceiver
    {
        private readonly Channel<CommunicationMessageEnvelope> _incoming = Channel.CreateBounded<CommunicationMessageEnvelope>(2);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _firstAdmitted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly bool _holdAfterAdmission;
        private int _acknowledgements, _rejections;

        public AdmissionDriver(bool holdAfterAdmission = false)
        {
            _holdAfterAdmission = holdAfterAdmission;
            Lifetime = new();
            if (!holdAfterAdmission) AllowCompletion();
        }

        public ControlledSessionLifetime Lifetime { get; }
        public Task Started => _started.Task;
        public Task FirstAdmitted => _firstAdmitted.Task;
        public int Acknowledgements => Volatile.Read(ref _acknowledgements);
        public int Rejections => Volatile.Read(ref _rejections);
        public Task Stopped => Lifetime.Stopped;
        public void AllowCompletion() => _completion.TrySetResult();
        public void Send(CommunicationMessageEnvelope message) => Assert.IsTrue(_incoming.Writer.TryWrite(message));
        public Task OpenAsync(CancellationToken cancellationToken) => Lifetime.OpenAsync(cancellationToken);
        public void RequestAbort() => Lifetime.RequestAbort();
        public Task StopAsync(CancellationToken cancellationToken) => Lifetime.StopAsync(cancellationToken);
        public ValueTask DisposeAsync() => Lifetime.DisposeAsync();

        public async Task ReceiveWithAdmissionAsync(CommunicationSessionId session,
            Func<CommunicationMessageEnvelope, bool> tryAdmit, CancellationToken cancellationToken)
        {
            _started.TrySetResult();
            await foreach (var message in _incoming.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!tryAdmit(message))
                {
                    Interlocked.Increment(ref _rejections);
                    return;
                }
                _firstAdmitted.TrySetResult();
                await _completion.Task.ConfigureAwait(false);
                if (!cancellationToken.IsCancellationRequested)
                    Interlocked.Increment(ref _acknowledgements);
            }
        }
    }
}
