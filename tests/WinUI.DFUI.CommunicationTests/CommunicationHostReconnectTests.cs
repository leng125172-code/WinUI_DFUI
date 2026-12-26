// ============================================================================
// 文件名称 / File Name   : CommunicationHostReconnectTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 核对重连后的去重历史与队列计数 / Verify deduplication history and queue counters after reconnect
// 功能说明 / Description : 验证 CommunicationHostReconnect 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationHostReconnect.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 通过独立用例核对断线重连。
//                          Checks connection recovery using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 验证 CommunicationHostReconnect 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationHostReconnect.</para>
/// </summary>
[TestClass]
public sealed class CommunicationHostReconnectTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(500);
    private static async Task Until(Func<bool> predicate)
    { using var timeout = new CancellationTokenSource(Deadline); while (!predicate()) await Task.Delay(1, timeout.Token); }

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Retry Is Explicit And Cannot Enable Connections By Itself by comparing <c>h.Probe.Created.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RetryIsExplicitAndCannotEnableConnectionsByItself()
    {
        await using var h = new Harness([[new()]], connections: false);
        await Assert.ThrowsExactlyAsync<OptionsValidationException>(() => h.Host.StartAsync());
        Assert.AreEqual(0, h.Probe.Constructions); Assert.AreEqual(0, h.Probe.Created.Count);
    }

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Default Disabled Still Stops On Explicit Transient Notification Without Another Attempt. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task DefaultDisabledStillStopsOnExplicitTransientNotificationWithoutAnotherAttempt()
    {
        var first = new Attempt(); await using var h = new Harness([[first, new()]], reconnect: false); await h.Start();
        first.Report(CommunicationFailureKind.TransientTransport); await h.Failed(); h.Clock.Advance(TimeSpan.FromHours(1));
        Assert.AreEqual(1, h.Probe.Created.Count); Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully);
    }

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Device().RetriesUsed</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Startup Ready Waits For Recovery And Uses New Scope And Connection Identity by comparing <c>h.Device().RetriesUsed</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Probe.UnsafeReplacement</c> 为假。
    /// <para>Checks that Online Recovery Cannot Start Before Every Actual Release Stage Ends. The final condition <c>h.Probe.UnsafeReplacement</c> must be false.</para>
    /// </summary>
    /// <param name="held">用于初始化 HoldStop 的 string 值。 / string value used to initialize HoldStop.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>(await fresh.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session</c>，期望结果为 <c>h.Session()</c>。
    /// <para>Checks that Read And Cancellation Callback Must End Before Retry And Old Subscription Closes by comparing <c>(await fresh.ReadAsync().WaitAsync(Deadline)).Samples.Single().Session</c> with <c>h.Session()</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 重连后保留已接纳的命令编号，原会话中已发送和排队的命令都不得重放。
    /// <para>Keep the IDs of admitted commands across reconnect without replaying sent or queued work.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SentAndQueuedCommandsNeverTransferAndRetargetedOperationIdsRemainRejected()
    {
        var first = new Attempt(); var next = new Attempt(); await using var h = new Harness([[first, next]], writes: true); await h.Start();
        var sentRequest = h.Write(); var sent = h.Runtime.TryEnqueue(sentRequest); await first.Writer.WriteGate.Reached.WaitAsync(Deadline);
        var queuedRequest = h.Write();
        var queued = h.Runtime.TryEnqueue(queuedRequest);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, queued.Admission);
        var before = h.Device();
        Assert.AreEqual(2, before.RememberedOperations);
        Assert.AreEqual(2, before.Commands!.RememberedOperations);
        Assert.AreEqual(2L, before.Commands.Accepted);
        first.Report(CommunicationFailureKind.TransientTransport);
        await Until(() => h.Device().State == CommunicationManagedSessionState.Draining);
        Assert.AreEqual(CommunicationCommandAdmission.NotReady, h.Runtime.TryEnqueue(h.Write()).Admission); Assert.AreEqual(1, h.Probe.Created.Count);
        await Until(() => sent.Ticket.GetSnapshot()["P"].Stage == CommunicationWriteStage.Indeterminate);
        first.Writer.WriteGate.Release(); await h.Backoff();
        Assert.AreEqual(CommunicationWriteStage.Indeterminate, (await sent.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, (await queued.Ticket.Completion).Progress["P"].Stage);
        Assert.AreEqual(0, h.Host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding);
        h.Clock.Advance(Delay); await h.Recovered(); Assert.AreEqual(0, next.Writer.Writes);
        // [AI-Note] 队列重建后计数清零，上一代已接纳、发送前终止的命令仍占用设备去重名额。
        // [AI-Note] Queue counters reset, but a command admitted and then stopped before send still occupies a device history slot.
        var recovered = h.Device();
        Assert.AreEqual(2, recovered.RememberedOperations);
        Assert.AreEqual(0, recovered.Commands!.RememberedOperations);
        Assert.AreEqual(0L, recovered.Commands.Accepted);
        Assert.AreEqual(0L, recovered.Commands.Completed);
        Assert.AreEqual(0, recovered.Commands.Outstanding);
        Assert.AreEqual(0, recovered.Commands.Queued);
        Assert.AreEqual(CommunicationCommandAdmission.WrongSession, h.Runtime.TryEnqueue(sentRequest).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(h.Write(queuedRequest.OperationId)).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, h.Runtime.TryEnqueue(h.Write(sentRequest.OperationId)).Admission);
        var fresh = h.Runtime.TryEnqueue(h.Write()); Assert.AreEqual(CommunicationCommandAdmission.Accepted, fresh.Admission);
        next.Writer.WriteGate.Release(); await fresh.Ticket.Completion.WaitAsync(Deadline); Assert.AreEqual(1, next.Writer.Writes);
        var after = h.Device();
        Assert.AreEqual(3, after.RememberedOperations);
        Assert.AreEqual(1, after.Commands!.RememberedOperations);
        Assert.AreEqual(1L, after.Commands.Accepted);
        Assert.AreEqual(1L, after.Commands.Completed);
    }

    /// <summary>
    /// 验证发布队列按会话计数，设备跨代保留发布编号，并与命令队列互相拦截重复编号。
    /// <para>Check per-session publish counts and device-wide duplicate rejection across generations and queue types.</para>
    /// </summary>
    /// <returns>等待两代会话的发布确认及重连检查完成。 / Awaits acknowledgements in both sessions and the reconnect checks.</returns>
    [TestMethod]
    public async Task PublishHistorySurvivesReconnectWhileTheNewQueueStartsEmpty()
    {
        var first = new Attempt();
        var next = new Attempt();
        await using var h = new Harness([[first, next]], writes: true, extra: options =>
        {
            options.EnablePublishing = true;
            options.AddPublisher(new("D0", new CommunicationPublishQueueOptions(maximumRememberedOperations: 2)));
        });
        await h.Start();
        var write = h.Write();
        first.Writer.WriteGate.Release();
        var command = h.Runtime.TryEnqueue(write);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, command.Admission);
        await command.Ticket.Completion.WaitAsync(Deadline);
        var request = new CommunicationPublishRequest(h.Session(), Guid.NewGuid(), "fixture-actor", "events", [42]);
        var original = h.Runtime.TryPublish(request);
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, original.Admission);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await original.Ticket.Completion.WaitAsync(Deadline)).Stage);
        var before = h.Device();
        Assert.AreEqual(1, before.RememberedPublishedOperations);
        Assert.AreEqual(1, before.Publishing!.RememberedOperations);
        Assert.AreEqual(1L, before.Publishing.Completed);

        first.Report(CommunicationFailureKind.TransientTransport);
        await h.Backoff();
        h.Clock.Advance(Delay);
        await h.Recovered();
        var recovered = h.Device();
        Assert.AreEqual(1, recovered.RememberedPublishedOperations);
        Assert.AreEqual(0, recovered.Publishing!.RememberedOperations);
        Assert.AreEqual(0L, recovered.Publishing.Accepted);
        Assert.AreEqual(0L, recovered.Publishing.Completed);
        Assert.AreEqual(0, recovered.Publishing.Outstanding);
        Assert.AreEqual(0, recovered.Publishing.Queued);
        Assert.AreEqual(CommunicationPublishAdmission.WrongSession, h.Runtime.TryPublish(request).Admission);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(new(h.Session(), request.OperationId, "fixture-actor", "events", [43])).Admission);
        Assert.AreEqual(CommunicationPublishAdmission.DuplicateOperation,
            h.Runtime.TryPublish(new(h.Session(), write.OperationId, "fixture-actor", "events", [44])).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation,
            h.Runtime.TryEnqueue(h.Write(request.OperationId)).Admission);

        // [AI-Note] 新队列只接纳了一条消息，设备两代共用的两个发布名额此时已经用完。
        // [AI-Note] One new admission fills the second device-wide publish slot across the two generations.
        var fresh = h.Runtime.TryPublish(new(h.Session(), Guid.NewGuid(), "fixture-actor", "events", [45]));
        Assert.AreEqual(CommunicationPublishAdmission.Accepted, fresh.Admission);
        Assert.AreEqual(CommunicationPublishStage.ProtocolAcknowledged,
            (await fresh.Ticket.Completion.WaitAsync(Deadline)).Stage);
        Assert.AreEqual(CommunicationPublishAdmission.DeduplicationCapacityReached,
            h.Runtime.TryPublish(new(h.Session(), Guid.NewGuid(), "fixture-actor", "events", [46])).Admission);
        var after = h.Device();
        Assert.AreEqual(2, after.RememberedPublishedOperations);
        Assert.AreEqual(1, after.Publishing!.RememberedOperations);
        Assert.AreEqual(1L, after.Publishing.Accepted);
        Assert.AreEqual(1L, after.Publishing.Completed);
    }

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Attempts[0][1].Writer.Writes</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Operation History Capacity Is Bounded Across Generations And Never Evicted by comparing <c>h.Attempts[0][1].Writer.Writes</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OperationHistoryCapacityIsBoundedAcrossGenerationsAndNeverEvicted()
    {
        var first = new Attempt(); await using var h = new Harness([[first, new()]], writes: true, commandHistory: 1); await h.Start();
        var sent = h.Runtime.TryEnqueue(h.Write()); first.Writer.WriteGate.Release(); await sent.Ticket.Completion.WaitAsync(Deadline);
        first.Report(CommunicationFailureKind.TransientTransport); await h.Backoff(); h.Clock.Advance(Delay); await h.Recovered();
        Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached, h.Runtime.TryEnqueue(h.Write()).Admission);
        Assert.AreEqual(1, h.Device().RememberedOperations); Assert.AreEqual(0, h.Attempts[0][1].Writer.Writes);
    }

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Permanent Or Unknown Online Failure Stops Siblings Without Retry. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <param name="kind">传给 Report 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to Report.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Late License Notification After Read Failure Prevents Retry Despite First Transient Evidence by comparing <c>h.Probe.Created.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Broken Notification Task Or Invalid Kind Is Unknown Not Retryable by comparing <c>h.Probe.Created.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <param name="invalidKind">传给 BrokenNotificationTaskOrInvalidKindIsUnknownNotRetryable 的 bool 输入。 / bool input to BrokenNotificationTaskOrInvalidKindIsUnknownNotRetryable.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Explicit Notification Before Ready Is Not Replaced By An Unexplained Stopped Signal by comparing <c>h.Probe.Created.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExplicitNotificationBeforeReadyIsNotReplacedByAnUnexplainedStoppedSignal()
    {
        var first = new Attempt(); first.Report(CommunicationFailureKind.LicenseDenied); first.Lifetime.ConfirmStopped();
        await using var h = new Harness([[first, new()]]); await h.Host.StartAsync();
        await Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => h.Runtime.Ready.WaitAsync(Deadline)); await h.Failed();
        var fault = h.Device().LastFaults.Single(); Assert.AreEqual(CommunicationSessionFailure.TransportReportedFailure, fault.Failure);
        Assert.AreEqual(CommunicationFailureKind.LicenseDenied, fault.Kind); Assert.AreEqual(1, h.Probe.Created.Count);
    }

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Leases.Count</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Retry Exhaustion Counts Initial Plus Configured Retries And Stops Required Batch by comparing <c>h.Leases.Count</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Clock.PendingTimers</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop Or Root Dispose During Backoff Cancels Timer Without Another Factory by comparing <c>h.Clock.PendingTimers</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="disposeRoot">传给 StopOrRootDisposeDuringBackoffCancelsTimerWithoutAnotherFactory 的 bool 输入。 / bool input to StopOrRootDisposeDuringBackoffCancelsTimerWithoutAnotherFactory.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Startup Cancellation During Retry Delay Does Not Survive As Detached Reconnect. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Runtime.GetSnapshot().PeakConcurrentStarts</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Backoff Does Not Monopolize Startup Slot And Root Ready Requires Current Owners Online by comparing <c>h.Runtime.GetSnapshot().PeakConcurrentStarts</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BackoffDoesNotMonopolizeStartupSlotAndRootReadyRequiresCurrentOwnersOnline()
    {
        await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()], [new()]], starts: 1);
        await h.Host.StartAsync(); await h.Backoff(); await Until(() => h.Device(1).State == CommunicationManagedSessionState.Online);
        Assert.IsFalse(h.Runtime.Ready.IsCompleted); Assert.AreEqual(0, h.Runtime.GetSnapshot().ActiveStarts); Assert.AreEqual(2, h.Probe.Created.Count);
        var sibling = h.Session(1); h.Clock.Advance(Delay); await h.Runtime.Ready.WaitAsync(Deadline);
        Assert.AreEqual(sibling, h.Session(1)); Assert.AreEqual(1, h.Runtime.GetSnapshot().PeakConcurrentStarts);
    }

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Session(1).Generation</c>，期望结果为 <c>2L</c>。
    /// <para>Checks that Concurrent Device Retries Respect Shared Handshake Bound by comparing <c>h.Session(1).Generation</c> with <c>2L</c>.</para>
    /// </summary>
    /// <param name="starts">传给 AreEqual 的 int 输入。 / int input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>first.Lifetime.DisposeCalls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Unknown Session Release Or Failed Scope Disposal Quarantines And Never Retries by comparing <c>first.Lifetime.DisposeCalls</c> with <c>1</c>.</para>
    /// </summary>
    /// <param name="scopeFailure">用于初始化 Faults 的 bool 值。 / bool value used to initialize Faults.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> 为真。
    /// <para>Checks that Cancelled Stop Wait Cannot Lose Ownership Or Enable Replacement. The final condition <c>h.Runtime.ResourcesReleased.IsCompletedSuccessfully</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Probe.Created.Count</c>，期望结果为 <c>2</c>。
    /// <para>Checks that Reconnect Configuration Is Frozen And Options Cache Cannot Reconfigure Live Runtime by comparing <c>h.Probe.Created.Count</c> with <c>2</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Runtime.GetSnapshot().Devices.All(d =&gt; d.State == CommunicationManagedSessionState.Online)</c> 为真。
    /// <para>Checks that Root Ready Cannot Use An Owners Historical Success While That Device Is Reconnecting. The final condition <c>h.Runtime.GetSnapshot().Devices.All(d =&gt; d.State == CommunicationManagedSessionState.Online)</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationHostReconnect 场景下核对 <c>h.Budget.GetSnapshot().Active</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Stop Racing Retry Timer Cannot Leave Another Attempt Or Timer After Completion by comparing <c>h.Budget.GetSnapshot().Active</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task StopRacingRetryTimerCannotLeaveAnotherAttemptOrTimerAfterCompletion()
    {
        for (var i = 0; i < 8; i++)
        {
            await using var h = new Harness([[new(CommunicationFailureKind.TransientTransport), new()]]);
            await h.Host.StartAsync(); await h.Backoff(); var firing = Task.Run(() => h.Clock.Advance(Delay));
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(firing, h.Runtime.StopAsync()).WaitAsync(Deadline);
            var creates = h.Probe.Created.Count; h.Clock.Advance(TimeSpan.FromHours(1));
            Assert.IsTrue(creates is 1 or 2); Assert.AreEqual(creates, h.Probe.Created.Count);
            Assert.IsTrue(h.Runtime.ResourcesReleased.IsCompletedSuccessfully); Assert.IsFalse(h.Probe.UnsafeReplacement);
            Assert.AreEqual(0, h.Leases.Count); Assert.AreEqual(0, h.Clock.PendingTimers); Assert.AreEqual(0, h.Budget.GetSnapshot().Active);
        }
    }

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Probe.UnsafeReplacement</c> 为假。
    /// <para>Checks that Eligible Open Timeout Still Retains Startup Slot Until Original Open And Scope End. The final condition <c>h.Probe.UnsafeReplacement</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 检查 CommunicationHostReconnect 场景结束时 <c>h.Probe.UnsafeReplacement</c> 为假。
    /// <para>Checks that Failed Create With No Returned Session Still Disposes Factory Scope Before Retry. The final condition <c>h.Probe.UnsafeReplacement</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
        /// <summary>
        /// 为 Harness 绑定本次使用的依赖与初始条件（attempts, reconnect, connections, polling）。
        /// <para>Initializes Harness with the supplied attempts, reconnect, connections, polling context.</para>
        /// </summary>
        /// <param name="attempts">用于初始化 Attempts 的 Attempt[][] 值。 / Attempt[][] value used to initialize Attempts.</param>
        /// <param name="reconnect">传给 Harness 的 bool 输入。省略时为 <c>true</c>。 / bool input to Harness. Defaults to <c>true</c>.</param>
        /// <param name="connections">用于初始化 EnableConnections 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize EnableConnections. Defaults to <c>true</c>.</param>
        /// <param name="polling">用于初始化 EnablePolling 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize EnablePolling. Defaults to <c>false</c>.</param>
        /// <param name="writes">用于初始化 EnableWrites 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize EnableWrites. Defaults to <c>false</c>.</param>
        /// <param name="maximumRetries">首次尝试失败后最多允许追加的重试次数。省略时为 <c>3</c>。 / Additional attempts permitted after an initial failure. Defaults to <c>3</c>.</param>
        /// <param name="starts">用于初始化 MaximumConcurrentStarts 的 int 值。省略时为 <c>4</c>。 / int value used to initialize MaximumConcurrentStarts. Defaults to <c>4</c>.</param>
        /// <param name="commandHistory">本次调用的 commandHistory 输入，按 int 约定处理。省略时为 <c>4096</c>。 / int input for command history in this operation. Defaults to <c>4096</c>.</param>
        /// <param name="extra">本次调用使用的 extra 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for extra. Defaults to <c>null</c>.</param>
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
        /// <summary>
        /// 记录 Harness 场景中的 Host，用于核对预期和实际行为。
        /// <para>Captures host for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public IHost Host { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Attempts，用于核对预期和实际行为。
        /// <para>Captures attempts for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Attempt[][] Attempts { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Probe，用于核对预期和实际行为。
        /// <para>Captures probe for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Probe Probe { get; }
        /// <summary>
        /// 记录 Harness 场景中的 Clock，用于核对预期和实际行为。
        /// <para>Captures clock for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public ManualCommunicationTimeProvider Clock { get; } = new();
        /// <summary>
        /// 记录 Harness 场景中的 Disposal，用于核对预期和实际行为。
        /// <para>Captures disposal for comparing expected and observed behavior in Harness.</para>
        /// </summary>
        public Task? Disposal { get; set; }
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSupervisor&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSupervisor Runtime => Host.Services.GetRequiredService<CommunicationSupervisor>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationIoBudget&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationIoBudget Budget => Host.Services.GetRequiredService<CommunicationIoBudget>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationSampleHub&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationSampleHub Hub => Host.Services.GetRequiredService<CommunicationSampleHub>();
        /// <summary>
        /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> 计算，读取时以 Harness 的状态为准。
        /// <para>Derived from <c>Host.Services.GetRequiredService&lt;CommunicationResourceLeases&gt;()</c> in the current Harness context.</para>
        /// </summary>
        public CommunicationResourceLeases Leases => Host.Services.GetRequiredService<CommunicationResourceLeases>();
        /// <summary>
        /// 在 Harness 中核对 Device 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the device scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>0</c>。 / Position within the current collection bounds. Defaults to <c>0</c>.</param>
        /// <returns>供调用方继续处理的 CommunicationManagedSessionSnapshot 结果。 / CommunicationManagedSessionSnapshot result for the caller of device.</returns>
        public CommunicationManagedSessionSnapshot Device(int index = 0) => Runtime.GetSnapshot().Devices[index];
        /// <summary>
        /// 在 Harness 中核对 Session 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the session scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>0</c>。 / Position within the current collection bounds. Defaults to <c>0</c>.</param>
        /// <returns>供调用方继续处理的 CommunicationSessionId 结果。 / CommunicationSessionId result for the caller of session.</returns>
        public CommunicationSessionId Session(int index = 0) => Device(index).Session;
        /// <summary>
        /// 在 Harness 中核对 Start 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the start scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Start() { await Host.StartAsync(); await Runtime.Ready.WaitAsync(Deadline); }
        /// <summary>
        /// 在 Harness 中核对 Backoff 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the backoff scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="retry">传给 Backoff 的 int 输入。省略时为 <c>1</c>。 / int input to Backoff. Defaults to <c>1</c>.</param>
        /// <param name="index">当前集合内的位置，使用前需核对范围。省略时为 <c>0</c>。 / Position within the current collection bounds. Defaults to <c>0</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task Backoff(int retry = 1, int index = 0)
        {
            await Until(() => Device(index).State == CommunicationManagedSessionState.Backoff && Device(index).RetriesUsed == retry);
            await Clock.WaitForTimerScheduledAsync(TimeSpan.FromTicks(Delay.Ticks * (1L << (retry - 1)))).WaitAsync(Deadline);
        }
        /// <summary>
        /// 在 Harness 中核对 Recovered 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the recovered scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task Recovered() => Until(() => Device().State == CommunicationManagedSessionState.Online && Session().Generation == 2);
        /// <summary>
        /// 在 Harness 中核对 Failed 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the failed scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <returns>异步完成后提供 Failed 的处理结果。 / Await for the result of failed.</returns>
        public Task<CommunicationSupervisorException> Failed() => Assert.ThrowsExactlyAsync<CommunicationSupervisorException>(() => Runtime.Completion.WaitAsync(Deadline));
        /// <summary>
        /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
        /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 CommunicationSampleSubscription 结果。 / CommunicationSampleSubscription result for the caller of subscribe.</returns>
        public CommunicationSampleSubscription Subscribe() { var result = Runtime.TrySubscribe(Session()); Assert.AreEqual(CommunicationSampleSubscriptionAdmission.Created, result.Admission); return result.Subscription!; }
        /// <summary>
        /// 在 Harness 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in Harness within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 Write 的 Guid? 输入。省略时为 <c>null</c>。 / Guid? input to Write. Defaults to <c>null</c>.</param>
        /// <returns>供调用方继续处理的 CommunicationWriteRequest 结果。 / CommunicationWriteRequest result for the caller of write.</returns>
        public CommunicationWriteRequest Write(Guid? id = null) => new(Session(), id ?? Guid.NewGuid(), "fixture-actor", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(1))]);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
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

    /// <summary>
    /// 在 CommunicationHostReconnectTests 中隔离 Probe 的断线重连。
    /// <para>Isolates connection recovery for Probe within CommunicationHostReconnectTests.</para>
    /// </summary>
    /// <param name="attempts">本次调用的 attempts 输入，按 Attempt[][] 约定处理。 / Attempt[][] input for attempts in this operation.</param>
    public sealed class Probe(Attempt[][] attempts)
    {
        private readonly object _gate = new();
        private readonly int[] _next = new int[attempts.Length];
        /// <summary>
        /// 记录 Probe 场景中的 Created，用于核对预期和实际行为。
        /// <para>Captures created for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public ConcurrentQueue<Attempt> Created { get; } = new();
        /// <summary>
        /// 记录 Probe 场景中的 Constructions，用于核对预期和实际行为。
        /// <para>Captures constructions for comparing expected and observed behavior in Probe.</para>
        /// </summary>
        public int Constructions, DisposedScopes;
        /// <summary>
        /// 供 Probe 在处理 Unsafe Replacement 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for unsafe replacement in Probe. Re-evaluate after a state change.</para>
        /// </summary>
        public bool UnsafeReplacement;
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 Probe 中核对 Create 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the create scenario in Probe within the supplied test conditions.</para>
        /// </summary>
        /// <param name="id">传给 Parse 的 string 输入。 / string input to Parse.</param>
        /// <param name="identity">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        /// <param name="scope">用于初始化 ScopeId 的 Guid 值。 / Guid value used to initialize ScopeId.</param>
        /// <returns>供调用方继续处理的 Attempt 结果。 / Attempt result for the caller of create.</returns>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_next[index] &gt;= attempts[index].Length</c>。 / Rejected when a guard holds, including <c>_next[index] &gt;= attempts[index].Length</c>.</exception>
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
    /// <summary>
    /// 在 CommunicationHostReconnectTests 中隔离 Sentinel 的断线重连。
    /// <para>Isolates connection recovery for Sentinel within CommunicationHostReconnectTests.</para>
    /// </summary>
    public sealed class Sentinel {
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public Guid Id { get; } = Guid.NewGuid(); }
    /// <summary>
    /// 在 CommunicationHostReconnectTests 中隔离 Factory 的断线重连。
    /// <para>Isolates connection recovery for Factory within CommunicationHostReconnectTests.</para>
    /// </summary>
    /// <param name="probe">记录用例触发的调用和状态，供断言核对执行顺序。 / Test observer used to check call ordering and state transitions.</param>
    /// <param name="sentinel">本次调用的 sentinel 输入，按 Sentinel 约定处理。 / Sentinel input for sentinel in this operation.</param>
    public sealed class Factory(Probe probe, Sentinel sentinel) : ICommunicationSessionFactory, IAsyncDisposable
    {
        private readonly Probe _probe = Count(probe);
        private Attempt? _attempt;
        private static Probe Count(Probe probe) { Interlocked.Increment(ref probe.Constructions); return probe; }
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>_attempt.FactoryFailure is { } kind</c>。 / Rejected when a guard holds, including <c>_attempt.FactoryFailure is { } kind</c>.</exception>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId identity)
        {
            _attempt = _probe.Create(definition.DeviceId, identity, sentinel.Id);
            if (_attempt.FactoryFailure is { } kind) throw new CommunicationTransportException(kind);
            return _attempt;
        }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>a.FailScope</c>。 / Rejected when a guard holds, including <c>a.FailScope</c>.</exception>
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
    /// <summary>
    /// 在 CommunicationHostReconnectTests 中隔离 Attempt 的断线重连。
    /// <para>Isolates connection recovery for Attempt within CommunicationHostReconnectTests.</para>
    /// </summary>
    public sealed class Attempt : ICommunicationSessionLifetime, ICommunicationSessionFaultSource, ICommunicationReadExecutor, ICommunicationWriteExecutor, ICommunicationMessagePublisher
    {
        private readonly CommunicationFailureKind? _openFailure;
        private readonly bool _holdCallback;
        private readonly TaskCompletionSource<CommunicationFailureKind> _failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private long _sequence;
        private int _reads, _callbacks;
        /// <summary>
        /// 为 Attempt 绑定本次使用的依赖与初始条件（openFailure, lifetime, holdScope, failScope）。
        /// <para>Initializes Attempt with the supplied openFailure, lifetime, holdScope, failScope context.</para>
        /// </summary>
        /// <param name="openFailure">传给 Attempt 的 CommunicationFailureKind? 输入。省略时为 <c>null</c>。 / CommunicationFailureKind? input to Attempt. Defaults to <c>null</c>.</param>
        /// <param name="lifetime">用于初始化 Lifetime 的 ControlledSessionSettings? 值。省略时为 <c>null</c>。 / ControlledSessionSettings? value used to initialize Lifetime. Defaults to <c>null</c>.</param>
        /// <param name="holdScope">本次调用的 holdScope 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for hold scope in this operation. Defaults to <c>false</c>.</param>
        /// <param name="failScope">用于初始化 FailScope 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize FailScope. Defaults to <c>false</c>.</param>
        /// <param name="holdReadCallback">本次调用的 holdReadCallback 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for hold read callback in this operation. Defaults to <c>false</c>.</param>
        public Attempt(CommunicationFailureKind? openFailure = null, ControlledSessionSettings? lifetime = null, bool holdScope = false, bool failScope = false, bool holdReadCallback = false)
        {
            _openFailure = openFailure; _holdCallback = holdReadCallback; FailScope = failScope;
            Writer = new(new() { HoldWrite = true, Lifetime = lifetime }); if (!holdScope) ScopeGate.Release(); if (!holdReadCallback) CallbackGate.Release();
        }
        /// <summary>
        /// 记录 Attempt 场景中的 Writer，用于核对预期和实际行为。
        /// <para>Captures writer for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public ControlledWriteSession Writer { get; }
        /// <summary>
        /// 由当前实例的 <c>Writer.Lifetime</c> 计算，读取时以 Attempt 的状态为准。
        /// <para>Derived from <c>Writer.Lifetime</c> in the current Attempt context.</para>
        /// </summary>
        public ControlledSessionLifetime Lifetime => Writer.Lifetime;
        /// <summary>
        /// 由当前实例的 <c>_failure.Task</c> 计算，读取时以 Attempt 的状态为准。
        /// <para>Derived from <c>_failure.Task</c> in the current Attempt context.</para>
        /// </summary>
        public Task<CommunicationFailureKind> Failure => _failure.Task;
        /// <summary>
        /// 仅当所属工作真正退出后才可将此信号作为完成依据。
        /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
        /// </summary>
        public Task Stopped => Lifetime.Stopped;
        /// <summary>
        /// 记录 Attempt 场景中的 ReadGate，用于核对预期和实际行为。
        /// <para>Captures read gate for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public Gate ReadGate { get; } = new();
        /// <summary>
        /// 记录 Attempt 场景中的 CallbackGate，用于核对预期和实际行为。
        /// <para>Captures callback gate for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public Gate CallbackGate { get; } = new();
        /// <summary>
        /// 记录 Attempt 场景中的 ScopeGate，用于核对预期和实际行为。
        /// <para>Captures scope gate for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public Gate ScopeGate { get; } = new();
        /// <summary>
        /// 供等待方观察 Attempt 的 Read Returned 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Read Returned milestone in Attempt without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource ReadReturned { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供 Attempt 核对 Active Reads 的当前观测值，并发更新后应重新读取。
        /// <para>Observed active reads in Attempt. Read again after concurrent updates.</para>
        /// </summary>
        public int ActiveReads => Volatile.Read(ref _reads);
        /// <summary>
        /// 供 Attempt 核对 Callbacks 的当前观测值，并发更新后应重新读取。
        /// <para>Observed callbacks in Attempt. Read again after concurrent updates.</para>
        /// </summary>
        public int Callbacks => Volatile.Read(ref _callbacks);
        /// <summary>
        /// 记录 Attempt 场景中的 ScopeAttempts，用于核对预期和实际行为。
        /// <para>Captures scope attempts for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public int ScopeAttempts;
        /// <summary>
        /// 供 Attempt 在处理 Scope Disposed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for scope disposed in Attempt. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ScopeDisposed;
        /// <summary>
        /// 供 Attempt 在处理 Fail Scope 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for fail scope in Attempt. Re-evaluate after a state change.</para>
        /// </summary>
        public bool FailScope { get; }
        /// <summary>
        /// 记录 Attempt 场景中的 ReadFailure，用于核对预期和实际行为。
        /// <para>Captures read failure for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public CommunicationFailureKind? ReadFailure { get; init; }
        /// <summary>
        /// 记录 Attempt 场景中的 FactoryFailure，用于核对预期和实际行为。
        /// <para>Captures factory failure for comparing expected and observed behavior in Attempt.</para>
        /// </summary>
        public CommunicationFailureKind? FactoryFailure { get; init; }
        /// <summary>
        /// 限定事件和操作所属的连接代次，重连后需重新匹配。
        /// <para>Connection generation used to correlate events and operations across reconnects.</para>
        /// </summary>
        public CommunicationSessionId? Session { get; set; }
        /// <summary>
        /// 用于在 Attempt 范围内关联 Scope Id 对应的记录，不能以显示文本替代。
        /// <para>Correlates scope id records within Attempt independently of display text.</para>
        /// </summary>
        public Guid ScopeId { get; set; }
        /// <summary>
        /// 在 Attempt 中核对 Report 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the report scenario in Attempt within the supplied test conditions.</para>
        /// </summary>
        /// <param name="kind">传给 TrySetResult 的 CommunicationFailureKind 输入。 / CommunicationFailureKind input to TrySetResult.</param>
        public void Report(CommunicationFailureKind kind) => _failure.TrySetResult(kind);
        /// <summary>
        /// 在 Attempt 中核对 Broken Notification 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the broken notification scenario in Attempt within the supplied test conditions.</para>
        /// </summary>
        public void BrokenNotification() => _failure.TrySetException(new InvalidOperationException("fixture-sensitive-notification"));
        /// <inheritdoc />
        /// <remarks>
        /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
        /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
        /// </remarks>
        /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>_openFailure is { } kind</c>。 / Rejected when a guard holds, including <c>_openFailure is { } kind</c>.</exception>
        public async Task OpenAsync(CancellationToken token) { await Writer.OpenAsync(token); if (_openFailure is { } kind) throw new CommunicationTransportException(kind); }
        /// <inheritdoc />
        /// <remarks>
        /// 在 Attempt 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in Attempt within the supplied test conditions.</para>
        /// </remarks>
        /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>ReadFailure is { } kind</c>。 / Rejected when a guard holds, including <c>ReadFailure is { } kind</c>.</exception>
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
        /// <inheritdoc />
        /// <remarks>
        /// 在 Attempt 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in Attempt within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token) => Writer.ExecuteAsync(attempt, token);

        /// <inheritdoc />
        /// <remarks>
        /// 由内存对端立即确认，以便在重连前观察已完成的发布。
        /// <para>The in-memory peer acknowledges immediately so the test observes a completed publish before reconnect.</para>
        /// </remarks>
        public Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken)
        {
            attempt.TryAcknowledgeProtocol(attempt.Request.Session);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        /// <remarks>
        /// 发起有序停机，取消等待不表示后台工作已经结束。
        /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
        /// </remarks>
        public Task StopAsync(CancellationToken token) => Writer.StopAsync(token);
        /// <inheritdoc />
        /// <remarks>
        /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
        /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
        /// </remarks>
        public void RequestAbort() => Writer.RequestAbort();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public ValueTask DisposeAsync() => Writer.DisposeAsync();
    }
    /// <summary>
    /// 在 CommunicationHostReconnectTests 中隔离 Gate 的断线重连。
    /// <para>Isolates connection recovery for Gate within CommunicationHostReconnectTests.</para>
    /// </summary>
    public sealed class Gate
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供等待方观察 Gate 的 Reached 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Reached milestone in Gate without relying on fixed delays.</para>
        /// </summary>
        public Task Reached => _reached.Task;
        /// <summary>
        /// 在 Gate 中核对 Release 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the release scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        public void Release() => _release.TrySetResult();
        /// <summary>
        /// 在 Gate 中核对 Wait 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the wait scenario in Gate within the supplied test conditions.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WaitAsync() { _reached.TrySetResult(); return _release.Task; }
    }
}
