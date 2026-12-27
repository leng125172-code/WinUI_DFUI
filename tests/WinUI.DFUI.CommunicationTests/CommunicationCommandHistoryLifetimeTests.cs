// ============================================================================
// 文件名称 / File Name   : CommunicationCommandHistoryLifetimeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 检查写命令历史达到上限前后的准入和对象释放。
//                          Check command admission and object release at the operation history limit.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 保留首个操作标识，核对已完成请求、票据和结果的生存期。
//                          Retain the first ID and inspect lifetimes of completed requests, tickets and results.
// 关键约束 / Constraints : 仅在单元测试中触发回收，使用内存执行器，不连接设备。
//                          Force collection only in tests and never connect the in-memory executor to a device.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 核对长期模拟负载使用的单设备写命令去重上限。
/// <para>Exercise the per-device write history limit used by the long-duration simulation.</para>
/// </summary>
[TestClass]
public sealed class CommunicationCommandHistoryLifetimeTests
{
    private const int Limit = 8192;

    /// <summary>
    /// 不访问传输层，只确认当前请求的一个点。
    /// <para>Acknowledge a single point locally without transport access.</para>
    /// </summary>
    private sealed class InMemoryExecutor : ICommunicationWriteExecutor
    {
        internal int Calls;

        /// <inheritdoc />
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Interlocked.Increment(ref Calls);
            Assert.IsTrue(attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys));
            Assert.IsTrue(attempt.TryAcknowledge(attempt.Request.Session, "P"));
            return Task.CompletedTask;
        }
    }

    private static CommunicationWriteRequest Request(CommunicationSessionId session, Guid operation) =>
        new(session, operation, "history-test", null, [KeyValuePair.Create("P", CommunicationValue.FromInt64(7))]);

    // [AI-Note] 单独退栈，避免测试自身的局部变量延长请求寿命。只返回弱引用。
    // [AI-Note] Return only weak references from a separate frame so the test cannot root completed work.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference[]> SubmitAsync(CommunicationCommandQueue queue,
        CommunicationSessionId session, Guid id)
    {
        var request = Request(session, id);
        var submission = queue.TryEnqueue(request);
        Assert.AreEqual(CommunicationCommandAdmission.Accepted, submission.Admission);
        var result = await submission.Ticket.Completion.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.AreEqual(CommunicationWriteStage.Acknowledged, result.Progress["P"].Stage);
        return [new(request), new(submission.Ticket), new(result)];
    }

    /// <summary>
    /// 首次确认后和达到上限时，空闲队列均应释放已完成对象，仍能拒绝旧标识。
    /// <para>Idle queues must release completed objects yet reject replays after one write and at full capacity.</para>
    /// </summary>
    /// <param name="count">顺序确认的唯一写请求数。 / Unique writes acknowledged sequentially.</param>
    /// <returns>等待确认、回收检查和队列关闭。 / Await acknowledgements, collection checks and teardown.</returns>
    [TestMethod]
    [DataRow(1)]
    [DataRow(Limit)]
    public async Task RememberIdsWithoutRetainingCompletedWrites(int count)
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var executor = new InMemoryExecutor();
        await using var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationCommandQueue(session, executor, budget, new(maximumRememberedOperations: Limit));
        queue.Start();
        var first = Guid.NewGuid();
        var initial = await SubmitAsync(queue, session, first);
        var last = initial;
        for (int i = 1; i < count; i++)
            last = await SubmitAsync(queue, session, Guid.NewGuid());

        // [AI-Note] 最后一次完成可能仍在工作线程退栈，检查前不入队新命令也不停止队列。
        // [AI-Note] Allow the worker to unwind without enqueuing another command or stopping the queue.
        for (int i = 0; i < 5; i++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10 << i)).ConfigureAwait(false);
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
            if (!initial.Any(r => r.IsAlive) && !last.Any(r => r.IsAlive)) break;
        }

        Assert.IsFalse(initial.Any(r => r.IsAlive), "The queue retained the first completed write.");
        Assert.IsFalse(last.Any(r => r.IsAlive), "The idle queue retained the last completed write.");
        Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(Request(session, first)).Admission);
        if (count == Limit)
            Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached,
                queue.TryEnqueue(Request(session, Guid.NewGuid())).Admission);
        var state = queue.GetSnapshot();
        Assert.AreEqual(count, state.RememberedOperations);
        Assert.AreEqual((long)count, state.Completed);
        Assert.AreEqual((long)count, state.Accepted);
        Assert.AreEqual(count, executor.Calls);
        Assert.AreEqual(0, state.Outstanding);
        Assert.AreEqual(0L, state.OutstandingBytes);
        Assert.IsFalse(state.Executing);
    }
}
