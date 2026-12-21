// ============================================================================
// 文件名称 / File Name   : CommunicationCommandQueueTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationCommandQueue 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationCommandQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对命令执行与状态回报。
//                          Checks command execution and status using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationCommandQueue 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationCommandQueue.</para>
/// </summary>
[TestClass]
public sealed class CommunicationCommandQueueTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static CommunicationSessionId Session(string id = "D") => new(id, 1, Guid.NewGuid());
    private static CommunicationWriteRequest Request(CommunicationSessionId session, Guid? operation = null, int bytes = 1) =>
        new(session, operation ?? Guid.NewGuid(), "operator", 7, [KeyValuePair.Create("P", CommunicationValue.FromBytes(new byte[bytes]))]);
    private static void Ack(CommunicationWriteAttempt attempt)
    {
        if (attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys))
            foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
    }
    private sealed class Executor(Func<CommunicationWriteAttempt, CancellationToken, Task> execute) : ICommunicationWriteExecutor
    {
        private readonly TaskCompletionSource<Task> _published = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 由当前实例的 <c>_published.Task</c> 计算，读取时以 Executor 的状态为准。
        /// <para>Derived from <c>_published.Task</c> in the current Executor context.</para>
        /// </summary>
        public Task<Task> ExecutionPublished => _published.Task;
        /// <inheritdoc />
        /// <remarks>
        /// 在 Executor 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in Executor within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        { var execution = execute(attempt, token); _published.TrySetResult(execution); return execution; }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().PeakSynchronousActive</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Budget Bounds Total And Synchronous Io Without Blocking Eligible Async Work Behind Sync Waiters by comparing <c>budget.GetSnapshot().PeakSynchronousActive</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BudgetBoundsTotalAndSynchronousIoWithoutBlockingEligibleAsyncWorkBehindSyncWaiters()
    {
        await using var budget = new CommunicationIoBudget(new(2, 1, 4));
        var first = (await budget.AcquireAsync(CommunicationIoKind.SynchronousFallback)).Lease!;
        var blockedSync = budget.AcquireAsync(CommunicationIoKind.SynchronousFallback).AsTask();
        var second = (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
        var blockedAsync = budget.AcquireAsync(CommunicationIoKind.Asynchronous).AsTask();
        try
        {
            Assert.IsFalse(blockedSync.IsCompleted); Assert.IsFalse(blockedAsync.IsCompleted);
            second.Dispose(); var next = await blockedAsync.WaitAsync(Deadline); next.Lease!.Dispose();
            Assert.IsFalse(blockedSync.IsCompleted);
            first.Dispose(); var sync = await blockedSync.WaitAsync(Deadline); sync.Lease!.Dispose(); sync.Lease.Dispose();
            Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.AreEqual(2, budget.GetSnapshot().PeakActive);
            Assert.AreEqual(1, budget.GetSnapshot().PeakSynchronousActive);
        }
        finally { first.Dispose(); second.Dispose(); await budget.StopAsync(); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Budget Waiters Are Bounded And Cancelled Waiters Release Only Their Wait Slot by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BudgetWaitersAreBoundedAndCancelledWaitersReleaseOnlyTheirWaitSlot()
    {
        await using var budget = new CommunicationIoBudget(new(1, 1, 1));
        using var lease = (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
        using var cancel = new CancellationTokenSource(); var waiting = budget.AcquireAsync(CommunicationIoKind.Asynchronous, cancel.Token).AsTask();
        Assert.AreEqual(CommunicationIoAdmission.WaitQueueFull, (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Admission);
        cancel.Cancel(); await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await waiting);
        Assert.AreEqual(0, budget.GetSnapshot().Waiting); Assert.AreEqual(1, budget.GetSnapshot().Active);
        lease.Dispose(); Assert.AreEqual(0, budget.GetSnapshot().Active);
    }

    /// <summary>
    /// 检查 CommunicationCommandQueue 场景结束时 <c>budget.StopAsync().IsCompleted</c> 为假。
    /// <para>Checks that Budget Stop Cancels Admission But Cancelled Stop Wait Cannot Fabricate Permit Return. The final condition <c>budget.StopAsync().IsCompleted</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BudgetStopCancelsAdmissionButCancelledStopWaitCannotFabricatePermitReturn()
    {
        await using var budget = new CommunicationIoBudget(new(1, 1, 2));
        using var lease = (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
        var pending = budget.AcquireAsync(CommunicationIoKind.Asynchronous).AsTask(); using var cancel = new CancellationTokenSource();
        var stop = budget.StopAsync(cancel.Token); cancel.Cancel();
        await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
        Assert.AreEqual(CommunicationIoAdmission.Stopping, (await pending).Admission);
        Assert.AreEqual(CommunicationIoAdmission.Stopping, (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Admission);
        Assert.AreEqual(1, budget.GetSnapshot().Active); Assert.IsFalse(budget.StopAsync().IsCompleted);
        lease.Dispose(); await budget.StopAsync().WaitAsync(Deadline);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>b.GetSnapshot().Active</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Host Registrations Share One Configured Budget While Different Hosts Stay Independent by comparing <c>b.GetSnapshot().Active</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task HostRegistrationsShareOneConfiguredBudgetWhileDifferentHostsStayIndependent()
    {
        static IHost Host()
        {
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
            builder.Services.AddDfuiCommunication(o => o.IoBudget = new(1, 1, 0)); builder.Services.AddDfuiCommunication();
            return builder.Build();
        }
        var first = Host(); var second = Host();
        try
        {
            var a = first.Services.GetRequiredService<CommunicationIoBudget>(); var b = second.Services.GetRequiredService<CommunicationIoBudget>();
            Assert.AreSame(a, first.Services.GetRequiredService<CommunicationIoBudget>()); Assert.AreNotSame(a, b);
            using var one = (await a.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
            using var two = (await b.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
            Assert.AreEqual(CommunicationIoAdmission.WaitQueueFull, (await a.AcquireAsync(CommunicationIoKind.Asynchronous)).Admission);
            Assert.AreEqual(1, b.GetSnapshot().Active);
        }
        finally { await ((IAsyncDisposable)first).DisposeAsync(); await ((IAsyncDisposable)second).DisposeAsync(); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>queue.GetSnapshot().Completed</c>，期望结果为 <c>2L</c>。
    /// <para>Checks that Queue Is Cold Until Start And Executes Admitted Commands Serially In Fifo Order by comparing <c>queue.GetSnapshot().Completed</c> with <c>2L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task QueueIsColdUntilStartAndExecutesAdmittedCommandsSeriallyInFifoOrder()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var entered = Signal(); var release = Signal();
        var order = new ConcurrentQueue<Guid>(); var a = Request(session); var b = Request(session);
        var queue = new CommunicationCommandQueue(session, new Executor(async (attempt, _) =>
        { order.Enqueue(attempt.Request.OperationId); if (attempt.Request.OperationId == a.OperationId) { entered.TrySetResult(); await release.Task; } Ack(attempt); }), budget, new(2));
        try
        {
            var first = queue.TryEnqueue(a); var second = queue.TryEnqueue(b);
            Assert.AreEqual(0, order.Count); Assert.AreEqual(0, budget.GetSnapshot().Active);
            queue.Start(); queue.Start(); await entered.Task.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandAdmission.QueueFull, queue.TryEnqueue(Request(session)).Admission);
            Assert.AreEqual(1, order.Count); Assert.AreEqual(2, queue.GetSnapshot().Outstanding);
            release.TrySetResult(); await Task.WhenAll(first.Ticket.Completion, second.Ticket.Completion).WaitAsync(Deadline);
            CollectionAssert.AreEqual(new[] { a.OperationId, b.OperationId }, order.ToArray());
            Assert.AreEqual(0, queue.GetSnapshot().Outstanding); Assert.AreEqual(2L, queue.GetSnapshot().Completed);
        }
        finally { release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>calls</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Logical Byte Budget Includes In Flight And Accepts Exact Boundary Without Remembering Rejected Ids by comparing <c>calls</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LogicalByteBudgetIncludesInFlightAndAcceptsExactBoundaryWithoutRememberingRejectedIds()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var request = Request(session, bytes: 32); var calls = 0;
        var entered = Signal(); var release = Signal(); var queue = new CommunicationCommandQueue(session, new Executor(async (a, _) =>
        { Interlocked.Increment(ref calls); entered.TrySetResult(); await release.Task; Ack(a); }), budget, new(3, request.PayloadSizeBytes));
        try
        {
            var first = queue.TryEnqueue(request); queue.Start(); await entered.Task.WaitAsync(Deadline);
            var retry = Request(session); Assert.AreEqual(CommunicationCommandAdmission.QueueFull, queue.TryEnqueue(retry).Admission);
            Assert.AreEqual((long)request.PayloadSizeBytes, queue.GetSnapshot().OutstandingBytes);
            release.TrySetResult(); await first.Ticket.Completion.WaitAsync(Deadline);
            var accepted = queue.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, accepted.Admission);
            await accepted.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(2, calls);
        }
        finally { release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 验证 CommunicationCommandQueueTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Concurrent Burst Has Exact Admission Counts And Stop Before Start Does Not Silently Drop Commands by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConcurrentBurstHasExactAdmissionCountsAndStopBeforeStartDoesNotSilentlyDropCommands()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var calls = 0;
        await using var queue = new CommunicationCommandQueue(session, new Executor((a, _) => { Interlocked.Increment(ref calls); Ack(a); return Task.CompletedTask; }), budget, new(8));
        var submissions = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() => queue.TryEnqueue(Request(session)))));
        Assert.AreEqual(8, submissions.Count(s => s.Admission == CommunicationCommandAdmission.Accepted));
        Assert.AreEqual(56, submissions.Count(s => s.Admission == CommunicationCommandAdmission.QueueFull));
        Assert.AreEqual(8, queue.GetSnapshot().RememberedOperations);
        await queue.StopAsync().WaitAsync(Deadline);
        foreach (var submission in submissions.Where(s => s.Admission == CommunicationCommandAdmission.Accepted))
        { var result = await submission.Ticket.Completion; Assert.AreEqual(CommunicationWriteFailure.Stopping, result.Progress["P"].Failure); }
        Assert.AreEqual(0, calls); Assert.AreEqual(0, queue.GetSnapshot().Outstanding); Assert.AreEqual(0L, queue.GetSnapshot().OutstandingBytes);
        Assert.ThrowsExactly<InvalidOperationException>(queue.Start);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Old Connection Identity Is Rejected Without Calling Executor by comparing <c>calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OldConnectionIdentityIsRejectedWithoutCallingExecutor()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var calls = 0;
        await using var queue = new CommunicationCommandQueue(session, new Executor((_, _) => { calls++; return Task.CompletedTask; }), budget);
        var submission = queue.TryEnqueue(Request(new(session.DeviceId, session.Generation + 1, Guid.NewGuid())));
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, submission.Admission);
        Assert.AreEqual(CommunicationWriteFailure.WrongSession, (await submission.Ticket.Completion).Progress["P"].Failure); Assert.AreEqual(0, calls);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>queue.GetSnapshot().RememberedOperations</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Remembered Ids Cannot Be Replayed And Full History Rejects Instead Of Evicting Unknown Effects by comparing <c>queue.GetSnapshot().RememberedOperations</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RememberedIdsCannotBeReplayedAndFullHistoryRejectsInsteadOfEvictingUnknownEffects()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var request = Request(session); var calls = 0;
        await using var queue = new CommunicationCommandQueue(session, new Executor((a, _) => { calls++; Ack(a); return Task.CompletedTask; }), budget, new(maximumRememberedOperations: 1));
        var first = queue.TryEnqueue(request);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(request).Admission);
        queue.Start(); await first.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(Request(session, request.OperationId, 2)).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached, queue.TryEnqueue(Request(session)).Admission);
        Assert.AreEqual(1, calls); Assert.AreEqual(1, queue.GetSnapshot().RememberedOperations);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>calls</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancellation Before Admission And While Queued Never Crosses The Sending Fence by comparing <c>calls</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellationBeforeAdmissionAndWhileQueuedNeverCrossesTheSendingFence()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var calls = 0;
        await using var queue = new CommunicationCommandQueue(session, new Executor((a, _) => { calls++; Ack(a); return Task.CompletedTask; }), budget);
        using var cancel = new CancellationTokenSource(); var queued = queue.TryEnqueue(Request(session), cancel.Token); cancel.Cancel();
        Assert.AreEqual(CommunicationCommandAdmission.Cancelled, queue.TryEnqueue(Request(session), cancel.Token).Admission);
        queue.Start(); var result = await queued.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, result.Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteFailure.Cancelled, result.Progress["P"].Failure); Assert.AreEqual(0, calls);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Cancellation After Sending Does Not Complete Ticket Or Return Budget While Underlying Call Is Blocked by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancellationAfterSendingDoesNotCompleteTicketOrReturnBudgetWhileUnderlyingCallIsBlocked()
    {
        await using var budget = new CommunicationIoBudget(new(1, 1)); var session = Session(); var entered = Signal(); var release = Signal();
        var queue = new CommunicationCommandQueue(session, new Executor(async (a, _) =>
        { Assert.IsTrue(a.TryBeginSend(session, ["P"])); entered.TrySetResult(); await release.Task; }), budget);
        using var cancel = new CancellationTokenSource();
        try
        {
            queue.Start(); var submission = queue.TryEnqueue(Request(session), cancel.Token); await entered.Task.WaitAsync(Deadline); cancel.Cancel();
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, submission.Ticket.GetSnapshot()["P"].Stage);
            Assert.IsFalse(submission.Ticket.Completion.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
            release.TrySetResult(); var result = await submission.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandFailure.Cancelled, result.Failure); Assert.AreEqual(0, budget.GetSnapshot().Active);
        }
        finally { release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>queue.GetSnapshot().Outstanding</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop With Cancelled Wait Retains Actual Io And Rejects Queued And New Commands by comparing <c>queue.GetSnapshot().Outstanding</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopWithCancelledWaitRetainsActualIoAndRejectsQueuedAndNewCommands()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var entered = Signal(); var release = Signal();
        var queue = new CommunicationCommandQueue(session, new Executor(async (a, _) =>
        { a.TryBeginSend(session, ["P"]); entered.TrySetResult(); await release.Task; }), budget);
        try
        {
            queue.Start(); var first = queue.TryEnqueue(Request(session)); await entered.Task.WaitAsync(Deadline); var second = queue.TryEnqueue(Request(session));
            using var caller = new CancellationTokenSource(); var stop = queue.StopAsync(caller.Token); caller.Cancel();
            await Assert.ThrowsExactlyAsync<TaskCanceledException>(async () => await stop);
            Assert.IsFalse(queue.Completion.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
            Assert.AreEqual(CommunicationCommandAdmission.Stopping, queue.TryEnqueue(Request(session)).Admission);
            release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline);
            Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await first.Ticket.Completion).Progress["P"].Stage);
            Assert.AreEqual(CommunicationWriteFailure.Stopping, (await second.Ticket.Completion).Progress["P"].Failure);
            Assert.AreEqual(0, budget.GetSnapshot().Active); Assert.AreEqual(0, queue.GetSnapshot().Outstanding);
        }
        finally { release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Executor Failure Preserves Send Evidence And Never Copies Sensitive Exception Or Replays by comparing <c>calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <param name="sent">传给 AreEqual 的 bool 输入。 / bool input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ExecutorFailurePreservesSendEvidenceAndNeverCopiesSensitiveExceptionOrReplays 所要求的操作。 / The current state prevents completion of executor failure preserves send evidence and never copies sensitive exception or replays.</exception>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task ExecutorFailurePreservesSendEvidenceAndNeverCopiesSensitiveExceptionOrReplays(bool sent)
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var calls = 0;
        await using var queue = new CommunicationCommandQueue(session, new Executor((a, _) =>
        { calls++; if (sent) a.TryBeginSend(session, ["P"]); throw new InvalidOperationException("fixture-sensitive-device-secret"); }), budget);
        queue.Start(); var request = Request(session); var submission = queue.TryEnqueue(request); var result = await submission.Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationCommandFailure.ExecutorFailed, result.Failure);
        Assert.AreEqual(sent ? CommunicationWriteStage.Indeterminate : CommunicationWriteStage.RejectedBeforeSend, result.Progress["P"].Stage);
        Assert.IsFalse(result.ToString().Contains("fixture-sensitive", StringComparison.Ordinal));
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(request).Admission); Assert.AreEqual(1, calls);
    }

    /// <summary>
    /// 验证 CommunicationCommandQueueTests 的场景 MissingEvidenceIsNotAcknowledgedAndPartialAcknowledgementIsRetained，核对触发条件和可观察结果。
    /// <para>Checks that missing Evidence Is Not Acknowledged And Partial Acknowledgement Is Retained.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task MissingEvidenceIsNotAcknowledgedAndPartialAcknowledgementIsRetained()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session();
        await using var queue = new CommunicationCommandQueue(session, new Executor((a, _) =>
        { a.TryBeginSend(session, ["A", "B"]); a.TryAcknowledge(session, "A"); return Task.CompletedTask; }), budget);
        var request = new CommunicationWriteRequest(session, Guid.NewGuid(), "operator", null,
            new[] { "A", "B", "C" }.Select(p => KeyValuePair.Create(p, CommunicationValue.FromBoolean(true))));
        queue.Start(); var result = await queue.TryEnqueue(request).Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationCommandFailure.IncompleteEvidence, result.Failure);
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, result.Progress["A"].Stage);
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, result.Progress["B"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, result.Progress["C"].Stage);
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Shared Budget Refusal Produces An Explicit Unsent Result by comparing <c>budget.GetSnapshot().Active</c> with <c>1</c>.</para>
    /// </summary>
    /// <param name="stoppedBudget">传给 AreEqual 的 bool 输入。 / bool input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SharedBudgetRefusalProducesAnExplicitUnsentResult(bool stoppedBudget)
    {
        await using var budget = new CommunicationIoBudget(new(1, 1, 0)); var session = Session(); var calls = 0;
        using var occupied = (await budget.AcquireAsync(CommunicationIoKind.Asynchronous)).Lease!;
        if (stoppedBudget) _ = budget.StopAsync();
        await using var queue = new CommunicationCommandQueue(session, new Executor((_, _) => { calls++; return Task.CompletedTask; }), budget);
        queue.Start(); var result = await queue.TryEnqueue(Request(session)).Ticket.Completion.WaitAsync(Deadline);
        Assert.AreEqual(CommunicationCommandFailure.BudgetUnavailable, result.Failure);
        Assert.AreEqual(stoppedBudget ? CommunicationWriteFailure.Stopping : CommunicationWriteFailure.QueueFull, result.Progress["P"].Failure);
        Assert.AreEqual(0, calls); Assert.AreEqual(1, budget.GetSnapshot().Active); occupied.Dispose();
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().PeakActive</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Shared Budget Keeps Different Session Executors Within Its Actual In Flight Limit by comparing <c>budget.GetSnapshot().PeakActive</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SharedBudgetKeepsDifferentSessionExecutorsWithinItsActualInFlightLimit()
    {
        await using var budget = new CommunicationIoBudget(new(1, 1)); var a = Session("A"); var b = Session("B");
        var enteredA = Signal(); var enteredB = Signal(); var release = Signal();
        var first = new CommunicationCommandQueue(a, new Executor(async (x, _) => { enteredA.TrySetResult(); await release.Task; Ack(x); }), budget);
        var second = new CommunicationCommandQueue(b, new Executor((x, _) => { enteredB.TrySetResult(); Ack(x); return Task.CompletedTask; }), budget);
        try
        {
            first.Start(); second.Start(); var one = first.TryEnqueue(Request(a)); await enteredA.Task.WaitAsync(Deadline);
            var two = second.TryEnqueue(Request(b));
            // Observe positive admission state before checking that the executor is still blocked.
            using var timeout = new CancellationTokenSource(Deadline);
            while (budget.GetSnapshot().Waiting == 0) await Task.Delay(1, timeout.Token);
            Assert.IsFalse(enteredB.Task.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
            release.TrySetResult(); await Task.WhenAll(one.Ticket.Completion, two.Ticket.Completion).WaitAsync(Deadline);
            Assert.AreEqual(1, budget.GetSnapshot().PeakActive);
        }
        finally { release.TrySetResult(); await first.StopAsync().WaitAsync(Deadline); await second.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Blocking Sdk Cancellation Callback Cannot Block Caller Or Release Permit Before Returning by comparing <c>budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BlockingSdkCancellationCallbackCannotBlockCallerOrReleasePermitBeforeReturning()
    {
        await using var budget = new CommunicationIoBudget(new(1, 1)); var session = Session(); var entered = Signal(); var callback = Signal();
        var releaseIo = Signal(); using var releaseCallback = new ManualResetEventSlim();
        var executor = new Executor(async (a, token) =>
        {
            token.UnsafeRegister(_ => { callback.TrySetResult(); releaseCallback.Wait(); }, null);
            a.TryBeginSend(session, ["P"]); entered.TrySetResult(); await releaseIo.Task;
        });
        var queue = new CommunicationCommandQueue(session, executor, budget);
        using var cancel = new CancellationTokenSource();
        try
        {
            queue.Start(); var submission = queue.TryEnqueue(Request(session), cancel.Token); await entered.Task.WaitAsync(Deadline);
            // The delegate's entry signal can precede returning its Task to this wrapper on ARM64.
            // Await an explicit publication boundary rather than racing a nullable field read.
            var originalCall = await executor.ExecutionPublished.WaitAsync(Deadline);
            await Task.Run(cancel.Cancel).WaitAsync(Deadline); await callback.Task.WaitAsync(Deadline);
            releaseIo.TrySetResult(); await originalCall.WaitAsync(Deadline);
            Assert.IsFalse(submission.Ticket.Completion.IsCompleted); Assert.AreEqual(1, budget.GetSnapshot().Active);
            releaseCallback.Set(); await submission.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(0, budget.GetSnapshot().Active);
        }
        finally { releaseIo.TrySetResult(); releaseCallback.Set(); await queue.StopAsync().WaitAsync(Deadline); }
    }

    /// <summary>
    /// 在 CommunicationCommandQueue 场景下核对 <c>budget.GetSnapshot().PeakSynchronousActive</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Synchronous Fallback Runs Off The Admission Caller And Does Not Consume An Async Only Slot by comparing <c>budget.GetSnapshot().PeakSynchronousActive</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SynchronousFallbackRunsOffTheAdmissionCallerAndDoesNotConsumeAnAsyncOnlySlot()
    {
        await using var budget = new CommunicationIoBudget(new(2, 1)); var a = Session("A"); var b = Session("B"); var c = Session("C");
        var enteredA = Signal(); var enteredB = Signal(); using var release = new ManualResetEventSlim();
        var first = new CommunicationCommandQueue(a, new Executor((x, _) =>
        { enteredA.TrySetResult(); release.Wait(); Ack(x); return Task.CompletedTask; }), budget, kind: CommunicationIoKind.SynchronousFallback);
        var second = new CommunicationCommandQueue(b, new Executor((x, _) =>
        { enteredB.TrySetResult(); Ack(x); return Task.CompletedTask; }), budget, kind: CommunicationIoKind.SynchronousFallback);
        var third = new CommunicationCommandQueue(c, new Executor((x, _) => { Ack(x); return Task.CompletedTask; }), budget);
        try
        {
            first.Start(); second.Start(); third.Start();
            var admission = await Task.Run(() => first.TryEnqueue(Request(a))).WaitAsync(Deadline);
            await enteredA.Task.WaitAsync(Deadline); // Admission returned while the synchronous SDK body is still blocked.
            var waiting = second.TryEnqueue(Request(b)); using var timeout = new CancellationTokenSource(Deadline);
            while (budget.GetSnapshot().Waiting == 0) await Task.Delay(1, timeout.Token);
            Assert.IsFalse(enteredB.Task.IsCompleted);
            var asynchronous = await third.TryEnqueue(Request(c)).Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandFailure.None, asynchronous.Failure);
            Assert.AreEqual(2, budget.GetSnapshot().PeakActive); Assert.AreEqual(1, budget.GetSnapshot().PeakSynchronousActive);
            release.Set(); await Task.WhenAll(admission.Ticket.Completion, waiting.Ticket.Completion).WaitAsync(Deadline);
        }
        finally
        {
            release.Set(); await first.StopAsync().WaitAsync(Deadline); await second.StopAsync().WaitAsync(Deadline); await third.StopAsync().WaitAsync(Deadline);
        }
    }

    /// <summary>
    /// 验证 CommunicationCommandQueueTests 的场景 CancellationCallbackFailureIsReportedWithoutBreakingDrainOrExposingDriverMessage，核对触发条件和可观察结果。
    /// <para>Checks that cancellation Callback Failure Is Reported Without Breaking Drain Or Exposing Driver Message.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 CancellationCallbackFailureIsReportedWithoutBreakingDrainOrExposingDriverMessage 所要求的操作。 / The current state prevents completion of cancellation callback failure is reported without breaking drain or exposing driver message.</exception>
    [TestMethod]
    public async Task CancellationCallbackFailureIsReportedWithoutBreakingDrainOrExposingDriverMessage()
    {
        await using var budget = new CommunicationIoBudget(); var session = Session(); var entered = Signal(); var release = Signal();
        var queue = new CommunicationCommandQueue(session, new Executor(async (a, token) =>
        { token.UnsafeRegister(_ => throw new InvalidOperationException("fixture-sensitive-callback"), null); a.TryBeginSend(session, ["P"]); entered.TrySetResult(); await release.Task; }), budget);
        using var cancel = new CancellationTokenSource();
        try
        {
            queue.Start(); var submission = queue.TryEnqueue(Request(session), cancel.Token); await entered.Task.WaitAsync(Deadline); cancel.Cancel(); release.TrySetResult();
            var result = await submission.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(CommunicationCommandFailure.CancellationCallbackFailed, result.Failure); Assert.AreEqual(0, budget.GetSnapshot().Active);
            Assert.IsFalse(result.ToString().Contains("fixture-sensitive", StringComparison.Ordinal));
        }
        finally { release.TrySetResult(); await queue.StopAsync().WaitAsync(Deadline); }
    }
}
