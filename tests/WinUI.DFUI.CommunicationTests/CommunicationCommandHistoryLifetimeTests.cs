// ============================================================================
// 文件名称 / File Name   : CommunicationCommandHistoryLifetimeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
//                          2026-12-28 Codex 跨页重放及冲突检查 / Exercise page boundaries and collisions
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

    /// <summary>
    /// 跨页和重建索引后逐条重放，确保旧编号不会因桶冲突、末页未满或容量耗尽而失效。
    /// <para>Replay every ID across page boundaries, bucket collisions and exhausted capacity.</para>
    /// </summary>
    /// <param name="count">该队列的编号上限。 / Maximum number of admitted IDs.</param>
    /// <param name="collide">用相同散列的不同编号检查整条冲突链。 / Use distinct IDs with the same hash.</param>
    /// <returns>等待每次写入确认并释放队列。 / Wait for acknowledgements and queue disposal.</returns>
    [TestMethod]
    [DataRow(513, true)]
    [DataRow(1440, false)]
    [DataRow(65536, false)]
    public async Task ReplayEveryAdmittedIdAfterExpansion(int count, bool collide)
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var executor = new InMemoryExecutor();
        await using var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationCommandQueue(session, executor, budget, new(maximumRememberedOperations: count));
        queue.Start();
        var ids = new Guid[count];
        for (int i = 0; i < count; i++)
        {
            // [AI-Note] 两个相同的 32 位分量在当前运行时散列中抵消，编号本身仍各不相同。
            // [AI-Note] Matching 32-bit components cancel in the current runtime hash while the IDs remain distinct.
            var bytes = new byte[16];
            BitConverter.TryWriteBytes(bytes.AsSpan(), i + 1);
            if (collide) BitConverter.TryWriteBytes(bytes.AsSpan(8), i + 1);
            ids[i] = new Guid(bytes);
            if (collide) Assert.AreEqual(ids[0].GetHashCode(), ids[i].GetHashCode());
            await SubmitAsync(queue, session, ids[i]);
        }
        foreach (var id in ids)
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(Request(session, id)).Admission);
        Assert.AreEqual(CommunicationCommandAdmission.DeduplicationCapacityReached,
            queue.TryEnqueue(Request(session, Guid.NewGuid())).Admission);
        Assert.AreEqual(count, executor.Calls);
        Assert.AreEqual(count, queue.GetSnapshot().RememberedOperations);
    }

    /// <summary>
    /// 第二页预留成功后若宿主容量不足，释放配额后仍可提交同一编号。
    /// <para>Retry the first ID of page two after a Host capacity rejection without losing page one.</para>
    /// </summary>
    /// <returns>等待所有受理的命令完成。 / Await every accepted command.</returns>
    [TestMethod]
    public async Task HostRejectionAtPageBoundaryPreservesIdsAndRetrySlot()
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var executor = new InMemoryExecutor();
        var capacity = new CommunicationCommandCapacity(new(1, 4096));
        await using var budget = new CommunicationIoBudget();
        await using var queue = new CommunicationCommandQueue(session, executor, budget,
            new(maximumRememberedOperations: 257), capacity: capacity);
        queue.Start();
        var ids = Enumerable.Range(0, 257).Select(_ => Guid.NewGuid()).ToArray();
        for (int i = 0; i < 256; i++) await SubmitAsync(queue, session, ids[i]);

        using (var lease = capacity.TryReserve(1).Lease)
        {
            Assert.IsNotNull(lease);
            Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull,
                queue.TryEnqueue(Request(session, ids[256])).Admission);
            Assert.AreEqual(256, queue.GetSnapshot().RememberedOperations);
        }

        await SubmitAsync(queue, session, ids[256]);
        foreach (var id in ids)
            Assert.AreEqual(CommunicationCommandAdmission.DuplicateOperation, queue.TryEnqueue(Request(session, id)).Admission);
        Assert.AreEqual(257, executor.Calls);
        Assert.AreEqual(257, queue.GetSnapshot().RememberedOperations);
    }
}
