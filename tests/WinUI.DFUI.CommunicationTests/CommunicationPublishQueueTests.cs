using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationPublishQueueTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationSessionId Session() => new("publisher", 1, Guid.NewGuid());
    private static CommunicationPublishRequest Request(CommunicationSessionId session, Guid? operation = null)
        => new(session, operation ?? Guid.NewGuid(), "fixture-actor", "events", [42]);

    [TestMethod]
    public async Task ConstructingAndEnqueueingPublishQueueDoesNotContactPublisherUntilStart()
    {
        var session = Session(); var publisher = new Publisher(); var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationPublishQueue(session, publisher, budget);
        var submission = queue.TryEnqueue(Request(session));
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, submission.Admission);
        Assert.AreEqual(CommunicationPublishStage.PendingSend, submission.Ticket.Attempt.GetSnapshot().Stage);
        Assert.AreEqual(0, publisher.Calls); Assert.IsFalse(queue.GetSnapshot().Started);
        queue.Start(); await publisher.Entered.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.Sent, submission.Ticket.Attempt.GetSnapshot().Stage);
        publisher.Release();
        var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged, result.Stage);
        Assert.AreEqual(CommunicationPublishFailure.None, result.Failure);
        Assert.AreEqual(0, budget.GetSnapshot().Active);
    }

    [TestMethod]
    public async Task WrongSessionDuplicateAndFullQueueAreExplicitRejectionsWithoutSending()
    {
        var session = Session(); var publisher = new Publisher();
        await using var queue = new CommunicationPublishQueue(session, publisher, new(), new(maximumOutstanding: 1));
        var operation = Guid.NewGuid(); var first = queue.TryEnqueue(Request(session, operation));
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, first.Admission);
        var wrong = queue.TryEnqueue(Request(new("publisher", 2, Guid.NewGuid())));
        Assert.AreEqual(CommunicationPublishAdmission.WrongSession, wrong.Admission);
        Assert.AreEqual(CommunicationPublishStage.RejectedBeforeSend, (await wrong.Ticket.Completion).Stage);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation, queue.TryEnqueue(Request(session, operation)).Admission);
        var retriable = Request(session); var full = queue.TryEnqueue(retriable);
        Assert.AreEqual(CommunicationPublishAdmission.QueueFull, full.Admission);
        Assert.AreEqual(CommunicationPublishFailure.QueueFull, (await full.Ticket.Completion).Failure);
        Assert.AreEqual(1, queue.GetSnapshot().RememberedOperations);
        queue.Start(); await publisher.Entered.WaitAsync(Deadline); publisher.Release();
        await first.Ticket.Completion.WaitAsync(Deadline);
        var retry = queue.TryEnqueue(retriable);
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, retry.Admission);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await retry.Ticket.Completion.WaitAsync(Deadline)).Stage);
        await queue.StopAsync().WaitAsync(Deadline);
        Assert.AreEqual(2, publisher.Calls);
    }

    [TestMethod]
    public async Task PublisherReturnWithoutProtocolEvidenceIsIndeterminate()
    {
        var session = Session(); var publisher = new Publisher(acknowledge: false);
        await using var queue = new CommunicationPublishQueue(session, publisher, new());
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline); publisher.Release();
        var progress = await ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, progress.Stage);
        Assert.AreEqual(CommunicationPublishFailure.IncompleteEvidence, progress.Failure);
    }

    [TestMethod]
    public async Task ConfirmedLocalSendWithoutPublishAckKeepsTransportAcceptedStage()
    {
        var session = Session(); var publisher = new Publisher(acknowledge: false, acceptTransport: true);
        await using var queue = new CommunicationPublishQueue(session, publisher, new());
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline); publisher.Release();
        var progress = await ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.TransportAccepted, progress.Stage);
        Assert.AreEqual(CommunicationPublishFailure.None, progress.Failure);
        Assert.IsFalse(ticket.Attempt.TryAcknowledgeProtocol(session));
    }

    [TestMethod]
    public async Task StopWaitsForOriginalPublisherAndKeepsIoLeaseAfterSentIsIndeterminate()
    {
        var session = Session(); var publisher = new Publisher(); var budget = new CommunicationIoBudget(new(maximumConcurrent: 1, maximumSynchronous: 1));
        await using var queue = new CommunicationPublishQueue(session, publisher, budget);
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline);
        var stop = queue.StopAsync();
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, ticket.Attempt.GetSnapshot().Stage);
        Assert.AreEqual(CommunicationPublishFailure.Stopping, ticket.Attempt.GetSnapshot().Failure);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
        Assert.IsFalse(ticket.Completion.IsCompleted);
        publisher.Release(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(0, budget.GetSnapshot().Active);
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, (await ticket.Completion).Stage);
    }

    [TestMethod]
    public async Task PendingCancellationRejectsBeforeSendAndDoesNotInvokePublisher()
    {
        var session = Session(); var publisher = new Publisher();
        await using var queue = new CommunicationPublishQueue(session, publisher, new());
        queue.Start(); var first = queue.TryEnqueue(Request(session));
        await publisher.Entered.WaitAsync(Deadline);
        using var cancellation = new CancellationTokenSource();
        var pending = queue.TryEnqueue(Request(session), cancellation.Token);
        cancellation.Cancel(); publisher.Release();
        await first.Ticket.Completion.WaitAsync(Deadline);
        var result = await pending.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationPublishStage.RejectedBeforeSend, result.Stage);
        Assert.AreEqual(CommunicationPublishFailure.Cancelled, result.Failure);
        Assert.AreEqual(1, publisher.Calls);
    }

    [TestMethod]
    public async Task StopWaitsForCancellationCallbackEvenAfterPublisherReturns()
    {
        var session = Session(); var publisher = new Publisher(holdCancellationCallback: true);
        var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationPublishQueue(session, publisher, budget);
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline);
        var stop = queue.StopAsync();
        await publisher.CallbackEntered.WaitAsync(Deadline);
        publisher.Release(); await publisher.Returned.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted);
        Assert.IsFalse(ticket.Completion.IsCompleted);
        Assert.AreEqual(1, budget.GetSnapshot().Active);
        publisher.ReleaseCallback(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(0, budget.GetSnapshot().Active);
    }

    [TestMethod]
    public async Task CancelledStopWaitDoesNotReleaseUnderlyingPublisherOrItsPermit()
    {
        var session = Session(); var publisher = new Publisher(); var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationPublishQueue(session, publisher, budget);
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline);
        using var cancellation = new CancellationTokenSource();
        var stop = queue.StopAsync(cancellation.Token); cancellation.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(() => stop);
        Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.IsFalse(ticket.Completion.IsCompleted);
        publisher.Release(); await queue.Completion.WaitAsync(Deadline);
        Assert.AreEqual(0, budget.GetSnapshot().Active);
    }

    [TestMethod]
    public async Task ThrowingCancellationCallbackIsCountedAfterTheOriginalSendDrains()
    {
        var session = Session(); var publisher = new Publisher(throwCancellationCallback: true);
        var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationPublishQueue(session, publisher, budget);
        queue.Start(); var ticket = queue.TryEnqueue(Request(session)).Ticket;
        await publisher.Entered.WaitAsync(Deadline);
        var stop = queue.StopAsync();
        await publisher.CallbackEntered.WaitAsync(Deadline);
        Assert.IsFalse(stop.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
        publisher.Release(); await stop.WaitAsync(Deadline);
        Assert.AreEqual(1L, queue.GetSnapshot().CancellationCallbackFailures);
        Assert.AreEqual(0, budget.GetSnapshot().Active);
        Assert.AreEqual(CommunicationPublishStage.Indeterminate, (await ticket.Completion).Stage);
    }

    private sealed class Publisher(bool acknowledge = true, bool acceptTransport = false,
        bool holdCancellationCallback = false,
        bool throwCancellationCallback = false) : ICommunicationMessagePublisher
    {
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _returned = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _callbackEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _callbackGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public Task Entered => _entered.Task;
        public Task Returned => _returned.Task;
        public Task CallbackEntered => _callbackEntered.Task;
        public void Release() => _gate.TrySetResult();
        public void ReleaseCallback() => _callbackGate.TrySetResult();
        public async Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken)
        {
            using var registration = holdCancellationCallback || throwCancellationCallback ? cancellationToken.UnsafeRegister(_ =>
            {
                _callbackEntered.TrySetResult();
                if (throwCancellationCallback) throw new InvalidOperationException("fixture-callback-failure");
                _callbackGate.Task.GetAwaiter().GetResult();
            }, null) : default;
            Interlocked.Increment(ref _calls); _entered.TrySetResult();
            await _gate.Task.ConfigureAwait(false); // Deliberately ignores cancellation.
            if (acknowledge) attempt.TryAcknowledgeProtocol(attempt.Request.Session);
            if (acceptTransport) attempt.TryAcceptTransport(attempt.Request.Session);
            _returned.TrySetResult();
        }
    }
}
