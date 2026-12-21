// ============================================================================
// 文件名称 / File Name   : CommunicationPublishQueueTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationPublishQueue 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationPublishQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 通过独立用例核对消息发布与应答。
//                          Checks publication and acknowledgement using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationPublishQueue 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationPublishQueue.</para>
/// </summary>
[TestClass]
public sealed class CommunicationPublishQueueTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static CommunicationSessionId Session() => new("publisher", 1, Guid.NewGuid());
    private static CommunicationPublishRequest Request(CommunicationSessionId session, Guid? operation = null)
        => new(session, operation ?? Guid.NewGuid(), "fixture-actor", "events", [42]);

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Constructing And Enqueueing Publish Queue Does Not Contact Publisher Until Start by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>publisher.Calls</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Wrong Session Duplicate And Full Queue Are Explicit Rejections Without Sending by comparing <c>publisher.Calls</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>progress.Failure</c>，期望结果为 <c>CommunicationPublishFailure.IncompleteEvidence</c>。
    /// <para>Checks that Publisher Return Without Protocol Evidence Is Indeterminate by comparing <c>progress.Failure</c> with <c>CommunicationPublishFailure.IncompleteEvidence</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationPublishQueue 场景结束时 <c>ticket.Attempt.TryAcknowledgeProtocol(session)</c> 为假。
    /// <para>Checks that Confirmed Local Send Without Publish Ack Keeps Transport Accepted Stage. The final condition <c>ticket.Attempt.TryAcknowledgeProtocol(session)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>(await ticket.Completion).Stage</c>，期望结果为 <c>CommunicationPublishStage.Indeterminate</c>。
    /// <para>Checks that Stop Waits For Original Publisher And Keeps Io Lease After Sent Is Indeterminate by comparing <c>(await ticket.Completion).Stage</c> with <c>CommunicationPublishStage.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>publisher.Calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Pending Cancellation Rejects Before Send And Does Not Invoke Publisher by comparing <c>publisher.Calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop Waits For Cancellation Callback Even After Publisher Returns by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancelled Stop Wait Does Not Release Underlying Publisher Or Its Permit by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationPublishQueue 场景下核对 <c>(await ticket.Completion).Stage</c>，期望结果为 <c>CommunicationPublishStage.Indeterminate</c>。
    /// <para>Checks that Throwing Cancellation Callback Is Counted After The Original Send Drains by comparing <c>(await ticket.Completion).Stage</c> with <c>CommunicationPublishStage.Indeterminate</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <summary>
        /// 供 Publisher 核对 Calls 的当前观测值，并发更新后应重新读取。
        /// <para>Observed calls in Publisher. Read again after concurrent updates.</para>
        /// </summary>
        public int Calls => Volatile.Read(ref _calls);
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public Task Entered => _entered.Task;
        /// <summary>
        /// 供等待方观察 Publisher 的 Returned 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Returned milestone in Publisher without relying on fixed delays.</para>
        /// </summary>
        public Task Returned => _returned.Task;
        /// <summary>
        /// 供等待方观察 Publisher 的 Callback Entered 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Callback Entered milestone in Publisher without relying on fixed delays.</para>
        /// </summary>
        public Task CallbackEntered => _callbackEntered.Task;
        /// <summary>
        /// 在 Publisher 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in Publisher within the supplied test conditions.</para>
        /// </summary>
        public void Release() => _gate.TrySetResult();
        /// <summary>
        /// 在 Publisher 中核对 Release Callback 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release callback scenario in Publisher within the supplied test conditions.</para>
        /// </summary>
        public void ReleaseCallback() => _callbackGate.TrySetResult();
        /// <summary>
        /// 异步提交消息，按协议区分本地接纳和对端应答。
        /// <para>Submits a message asynchronously while distinguishing local admission from remote acknowledgement.</para>
        /// </summary>
        /// <param name="attempt">用于登记本次发送进度的对象。 / Tracks progress for this submission.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>throwCancellationCallback</c>。 / Rejected when a guard holds, including <c>throwCancellationCallback</c>.</exception>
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
