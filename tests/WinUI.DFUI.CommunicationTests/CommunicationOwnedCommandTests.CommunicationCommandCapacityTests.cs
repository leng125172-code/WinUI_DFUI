// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedCommandTests.CommunicationCommandCapacityTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacityTests.cs 拆分 / Extracted from CommunicationCommandCapacityTests.cs
// 功能说明 / Description : 为 CommunicationCommandCapacityTests 提供 SizedRequest, new, HostCountBudgetIncludesOtherDevicesIoWaitersAndRejectedIdsRemainRetryable 操作，调用范围由 CommunicationOwnedCommandTests 限定。
//                          Provides SizedRequest, new, HostCountBudgetIncludesOtherDevicesIoWaitersAndRejectedIdsRemainRetryable operations for CommunicationCommandCapacityTests through CommunicationOwnedCommandTests.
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 在 CommunicationCommandCapacityTests 中隔离 CommunicationOwnedCommandTests 的命令执行与状态回报。
/// <para>Isolates command execution and status for CommunicationOwnedCommandTests within CommunicationCommandCapacityTests.</para>
/// </summary>
public sealed partial class CommunicationOwnedCommandTests
{
    private static CommunicationWriteRequest SizedRequest(CommunicationSessionId session, int bytes, Guid? operation = null) =>
        new(session, operation ?? Guid.NewGuid(), "fixture-operator", null, [KeyValuePair.Create("P", CommunicationValue.FromBytes(new byte[bytes]))]);

    /// <summary>
    /// 验证 CommunicationCommandCapacityTests 的场景 HostCountBudgetIncludesOtherDevicesIoWaitersAndRejectedIdsRemainRetryable，核对触发条件和可观察结果。
    /// <para>Checks that host Count Budget Includes Other Devices Io Waiters And Rejected Ids Remain Retryable.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>capacity.GetSnapshot().CountLimitRejections</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Host Byte Budget Spans Different Sized Active Commands And Accepts The Exact Boundary by comparing <c>capacity.GetSnapshot().CountLimitRejections</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>runtime.GetSnapshot().State</c>，期望结果为 <c>CommunicationSupervisorState.Running</c>。
    /// <para>Checks that Cancelled Write Retains Host Capacity After Executor Returns Until Its Sdk Callback Actually Ends by comparing <c>runtime.GetSnapshot().State</c> with <c>CommunicationSupervisorState.Running</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>runtime.GetSnapshot().CommandCapacity!.OutstandingBytes</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Cancelled Stop Wait And Abort Cannot Return Host Capacity While The Write Is Still In Flight by comparing <c>runtime.GetSnapshot().CommandCapacity!.OutstandingBytes</c> with <c>0L</c>.</para>
    /// </summary>
    /// <param name="abort">传给 CancelledStopWaitAndAbortCannotReturnHostCapacityWhileTheWriteIsStillInFlight 的 bool 输入。 / bool input to CancelledStopWaitAndAbortCannotReturnHostCapacityWhileTheWriteIsStillInFlight.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>capacity.GetSnapshot().Outstanding</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Upstream And Local Rejections Do Not Reserve Host Capacity Or Increase Its Rejection Counters by comparing <c>capacity.GetSnapshot().Outstanding</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>runtime.GetSnapshot().CommandCapacity!.Outstanding</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Disabled Or Read Only Sessions Never Reserve Capacity by comparing <c>runtime.GetSnapshot().CommandCapacity!.Outstanding</c> with <c>0</c>.</para>
    /// </summary>
    /// <param name="disabled">传给 AreEqual 的 bool 输入。 / bool input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>cb.GetSnapshot().Outstanding</c>，期望结果为 <c>0</c>。
    /// <para>Checks that Hosts Own Independent Capacity And Stopping One Cannot Release The Others Reservation by comparing <c>cb.GetSnapshot().Outstanding</c> with <c>0</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>capacity.GetSnapshot().OutstandingBytes</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Cross Device Burst And Stop Never Exceed Host Capacity Or Leave Reservations Behind by comparing <c>capacity.GetSnapshot().OutstandingBytes</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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
