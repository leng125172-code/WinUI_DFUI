// ============================================================================
// 文件名称 / File Name   : CommunicationOwnedCommandTests.Authorization.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-01
// 修改记录 / History     : 2027-01-01 Codex 初始创建 / Initial creation
// 功能说明 / Description : 核对写入等待期间撤权、执行前拒绝和授权回调退出时的资源归还。
//                          Verify revocation during waits, rejection before dispatch and resource release after authorization.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-01
// 核心职责 / Core Duty   : 使用真实宿主和受控会话检查执行器调用、操作编号和点位终态。
//                          Check executor calls, operation identities and terminal point evidence with a hosted controlled session.
// 关键约束 / Constraints : 只使用内存会话。等待信号或配额快照，不按固定延时推断执行阶段。
//                          Use in-memory sessions and wait for signals or budget snapshots instead of inferring state from a delay.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.TestKit;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 复用宿主命令夹具，核对取得执行资源后的授权复核。
/// <para>Exercise authorization after resource acquisition with the hosted command fixture.</para>
/// </summary>
public sealed partial class CommunicationOwnedCommandTests
{
    /// <summary>
    /// 第一条命令占用设备时，撤销第二条命令的权限并取消第三条命令。只有实际轮到执行的命令才可检查权限。
    /// <para>Hold the device with one write, revoke the next and cancel the third. Check permission only when execution is due.</para>
    /// </summary>
    /// <returns>等待同一设备上的三张票据结算和宿主清理。 / Await all three tickets for the device and Host cleanup.</returns>
    [TestMethod]
    public async Task QueuedWritesUseCurrentPermissionAndSkipAlreadyCancelledChecks()
    {
        var session = new ControlledWriteSession(new() { HoldWrite = true });
        var (host, probe) = Build([session]);
        try
        {
            using var cancel = new CancellationTokenSource();
            await host.StartAsync();
            var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
            await supervisor.Ready.WaitAsync(Deadline);
            var identity = Identity(supervisor);
            var initial = Request(identity);
            var active = supervisor.TryEnqueue(initial);
            await session.WriteGate.Reached.WaitAsync(Deadline);

            int checks = 0;
            bool allowed = true;
            Task<bool> Check(CancellationToken token)
            {
                Interlocked.Increment(ref checks);
                return Task.FromResult(Volatile.Read(ref allowed));
            }
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, supervisor.TryEnqueueAuthorized(initial, Check).Admission);
            var revoked = supervisor.TryEnqueueAuthorized(Request(identity), Check);
            var cancelled = supervisor.TryEnqueueAuthorized(Request(identity), Check, cancel.Token);
            Assert.AreEqual(CommunicationCommandAdmission.Accepted, revoked.Admission);
            Assert.AreEqual(CommunicationCommandAdmission.Accepted, cancelled.Admission);
            Assert.AreEqual(0, Volatile.Read(ref checks));
            Volatile.Write(ref allowed, false);
            cancel.Cancel();
            session.WriteGate.Release();

            var results = await Task.WhenAll(active.Ticket.Completion, revoked.Ticket.Completion, cancelled.Ticket.Completion).WaitAsync(Deadline);
            Assert.AreEqual(CommunicationWriteStage.Acknowledged, results[0].Progress["P"].Stage);
            Assert.AreEqual(CommunicationWriteFailure.PermissionDenied, results[1].Progress["P"].Failure);
            Assert.AreEqual(CommunicationWriteFailure.Cancelled, results[2].Progress["P"].Failure);
            Assert.IsTrue(results.Skip(1).All(result => result.Progress["P"].Stage == CommunicationWriteStage.RejectedBeforeSend));
            Assert.AreEqual(1, Volatile.Read(ref checks));
            Assert.AreEqual(1, session.Writes);
            Assert.AreEqual(0, supervisor.GetSnapshot().CommandCapacity!.Outstanding);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 占用唯一的 I/O 配额后提交两点写入。在等待期间改变权限，核对拒绝、异常和放行时的执行次数及双入口去重。
    /// <para>Hold the sole I/O permit while a two-point write waits. Change permission and verify dispatch counts and replay protection across both entry points.</para>
    /// </summary>
    /// <param name="decision">配额释放时策略返回的决定或故障类型。 / Decision or policy failure in effect when capacity becomes available.</param>
    /// <returns>等待写入票据和宿主完成清理。 / Await the write ticket and Host cleanup.</returns>
    [TestMethod]
    [DataRow("deny")]
    [DataRow("throw")]
    [DataRow("faulted")]
    [DataRow("cancelled")]
    [DataRow("allow")]
    public async Task ExecutionCheckRunsAfterBudgetWaitAndPreservesOperationId(string decision)
    {
        var session = new ControlledWriteSession();
        var (host, probe) = Build([session], budget: new(1, 1));
        try
        {
            using var timeout = new CancellationTokenSource(Deadline);
            await host.StartAsync(timeout.Token);
            var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
            await supervisor.Ready.WaitAsync(timeout.Token);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>();
            var request = new CommunicationWriteRequest(Identity(supervisor), Guid.NewGuid(), "operator", null,
                [KeyValuePair.Create("P", CommunicationValue.FromBoolean(true)), KeyValuePair.Create("Q", CommunicationValue.FromInt64(2))]);
            int calls = 0;
            string current = "allow";
            Task<bool> Check(CancellationToken token)
            {
                Interlocked.Increment(ref calls);
                return Volatile.Read(ref current) switch
                {
                    "allow" => Task.FromResult(true),
                    "throw" => throw new InvalidOperationException("test policy unavailable"),
                    "faulted" => Task.FromException<bool>(new InvalidOperationException("test policy failed")),
                    "cancelled" => Task.FromCanceled<bool>(new CancellationToken(true)),
                    _ => Task.FromResult(false)
                };
            }

            CommunicationCommandSubmission write;
            using (var held = (await budget.AcquireAsync(CommunicationIoKind.Asynchronous, timeout.Token)).Lease)
            {
                Assert.IsNotNull(held);
                write = supervisor.TryEnqueueAuthorized(request, Check, timeout.Token);
                Assert.AreEqual(CommunicationCommandAdmission.Accepted, write.Admission);
                while (budget.GetSnapshot().Waiting != 1) await Task.Delay(1, timeout.Token);
                Assert.AreEqual(0, Volatile.Read(ref calls));
                Assert.AreEqual(0, session.Writes);
                Assert.IsTrue(write.Ticket.GetSnapshot().Values.All(point => point.Stage == CommunicationWriteStage.PendingSend));
                Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, supervisor.TryEnqueue(request).Admission);
                Volatile.Write(ref current, decision);
            }

            var result = await write.Ticket.Completion.WaitAsync(timeout.Token);
            bool allowed = decision == "allow";
            Assert.AreEqual(allowed ? 1 : 0, session.Writes);
            Assert.AreEqual(allowed ? CommunicationCommandFailure.None : CommunicationCommandFailure.AdmissionRejected, result.Failure);
            Assert.AreEqual(2, result.Progress.Count);
            foreach (var point in result.Progress.Values)
            {
                Assert.AreEqual(allowed ? CommunicationWriteStage.Acknowledged : CommunicationWriteStage.RejectedBeforeSend, point.Stage);
                Assert.AreEqual(allowed ? CommunicationWriteFailure.None : CommunicationWriteFailure.PermissionDenied, point.Failure);
            }
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, supervisor.TryEnqueue(request).Admission);
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, supervisor.TryEnqueueAuthorized(request, Check).Admission);
            Assert.AreEqual(1, Volatile.Read(ref calls));
            Assert.AreEqual(0, budget.GetSnapshot().Active);
            Assert.AreEqual(0, supervisor.GetSnapshot().CommandCapacity!.Outstanding);
            var next = supervisor.TryEnqueue(Request(request.Session));
            Assert.AreEqual(CommunicationWriteStage.Acknowledged, (await next.Ticket.Completion.WaitAsync(timeout.Token)).Progress["P"].Stage);
        }
        finally { await Cleanup(host, probe); }
    }

    /// <summary>
    /// 授权检查收到取消后暂不返回。队列保持资源直到检查退出，迟到的允许结果不能启动执行器。
    /// <para>Delay a policy result after cancellation. The queue retains resources until the check exits and ignores its late approval.</para>
    /// </summary>
    /// <param name="shutdown">由宿主停机或调用方取消写入。 / Cancel through Host shutdown or the caller token.</param>
    /// <returns>等待授权回调、票据和宿主清理完成。 / Await policy completion, ticket settlement and Host cleanup.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task CancellationDuringAuthorizationWaitsForPolicyAndSuppressesLateApproval(bool shutdown)
    {
        var session = new ControlledWriteSession();
        var (host, probe) = Build([session], budget: new(1, 1));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            using var caller = new CancellationTokenSource();
            await host.StartAsync();
            var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
            await supervisor.Ready.WaitAsync(Deadline);
            var budget = host.Services.GetRequiredService<CommunicationIoBudget>();
            var write = supervisor.TryEnqueueAuthorized(Request(Identity(supervisor)), async token =>
            {
                using var registration = token.Register(() => cancelled.TrySetResult());
                entered.TrySetResult();
                await release.Task;
                return true;
            }, caller.Token);
            await entered.Task.WaitAsync(Deadline);
            var stop = shutdown ? supervisor.StopAsync() : null;
            if (!shutdown) caller.Cancel();
            await cancelled.Task.WaitAsync(Deadline);
            Assert.IsFalse(write.Ticket.Completion.IsCompleted);
            Assert.IsFalse(supervisor.ResourcesReleased.IsCompleted);
            Assert.AreEqual(1, budget.GetSnapshot().Active);
            Assert.AreEqual(1, supervisor.GetSnapshot().CommandCapacity!.Outstanding);
            Assert.AreEqual(0, session.Writes);
            Assert.AreEqual(0, session.Lifetime.StopCalls);

            release.TrySetResult();
            var result = await write.Ticket.Completion.WaitAsync(Deadline);
            Assert.AreEqual(shutdown ? CommunicationCommandFailure.Stopping : CommunicationCommandFailure.Cancelled, result.Failure);
            Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, result.Progress["P"].Stage);
            Assert.AreEqual(shutdown ? CommunicationWriteFailure.Stopping : CommunicationWriteFailure.Cancelled, result.Progress["P"].Failure);
            Assert.AreEqual(0, session.Writes);
            Assert.AreEqual(0, budget.GetSnapshot().Active);
            Assert.AreEqual(0, supervisor.GetSnapshot().CommandCapacity!.Outstanding);
            await (stop ?? supervisor.StopAsync()).WaitAsync(Deadline);
            Assert.IsTrue(supervisor.ResourcesReleased.IsCompletedSuccessfully);
        }
        finally
        {
            release.TrySetResult();
            await Cleanup(host, probe);
        }
    }
}
