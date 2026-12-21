// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacityTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationCommandCapacity 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationCommandCapacity.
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
/// 验证 CommunicationCommandCapacity 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationCommandCapacity.</para>
/// </summary>
[TestClass]
public sealed class CommunicationCommandCapacityTests
{
    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>snapshot.Rejected</c>，期望结果为 <c>2L</c>。
    /// <para>Checks that Count And Byte Limits Are Inclusive And Lease Return Cannot Be Repeated by comparing <c>snapshot.Rejected</c> with <c>2L</c>.</para>
    /// </summary>
    [TestMethod]
    public void CountAndByteLimitsAreInclusiveAndLeaseReturnCannotBeRepeated()
    {
        var capacity = new CommunicationCommandCapacity(new(2, 10));
        using var first = capacity.TryReserve(4).Lease!; using var second = capacity.TryReserve(6).Lease!;
        Assert.AreEqual(10L, capacity.GetSnapshot().OutstandingBytes);
        Assert.AreEqual(CommunicationCommandCapacityAdmission.CountLimit, capacity.TryReserve(1).Admission);
        first.Dispose(); Assert.AreEqual(CommunicationCommandCapacityAdmission.ByteLimit, capacity.TryReserve(5).Admission);
        using var newer = capacity.TryReserve(4).Lease!; first.Dispose();
        Assert.AreEqual(2, capacity.GetSnapshot().Outstanding); Assert.AreEqual(10L, capacity.GetSnapshot().OutstandingBytes);
        newer.Dispose(); second.Dispose(); var snapshot = capacity.GetSnapshot();
        Assert.AreEqual(0, snapshot.Outstanding); Assert.AreEqual(0L, snapshot.OutstandingBytes);
        Assert.AreEqual(1L, snapshot.CountLimitRejections); Assert.AreEqual(1L, snapshot.ByteLimitRejections); Assert.AreEqual(2L, snapshot.Rejected);
    }

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>capacity.GetSnapshot().OutstandingBytes</c>，期望结果为 <c>0L</c>。
    /// <para>Checks that Concurrent Reservations Cannot Overrun Shared Bytes Even When Count Limit Has Room by comparing <c>capacity.GetSnapshot().OutstandingBytes</c> with <c>0L</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ConcurrentReservationsCannotOverrunSharedBytesEvenWhenCountLimitHasRoom()
    {
        var capacity = new CommunicationCommandCapacity(new(64, 80));
        var reservations = await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() => capacity.TryReserve(5))));
        try
        {
            Assert.AreEqual(16, reservations.Count(r => r.Admission == CommunicationCommandCapacityAdmission.Granted));
            Assert.AreEqual(48, reservations.Count(r => r.Admission == CommunicationCommandCapacityAdmission.ByteLimit));
            Assert.AreEqual(16, capacity.GetSnapshot().PeakOutstanding); Assert.AreEqual(80L, capacity.GetSnapshot().PeakOutstandingBytes);
        }
        finally { Parallel.ForEach(reservations, r => { r.Lease?.Dispose(); r.Lease?.Dispose(); }); }
        Assert.AreEqual(0, capacity.GetSnapshot().Outstanding); Assert.AreEqual(0L, capacity.GetSnapshot().OutstandingBytes);
    }

    /// <summary>
    /// 验证 CommunicationCommandCapacityTests 的场景 CapacityUsesFirstValidatedHostConfigurationEvenIfMonitorCacheChangesBeforeResolution，核对触发条件和可观察结果。
    /// <para>Checks that capacity Uses First Validated Host Configuration Even If Monitor Cache Changes Before Resolution.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CapacityUsesFirstValidatedHostConfigurationEvenIfMonitorCacheChangesBeforeResolution()
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); var calls = 0;
        builder.Services.AddDfuiCommunication(o => { calls++; o.CommandCapacity = new(calls, calls * 10); });
        var host = builder.Build();
        try
        {
            _ = host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue;
            host.Services.GetRequiredService<IOptionsMonitorCache<CommunicationOptions>>().TryRemove(Options.DefaultName);
            Assert.AreEqual(2, host.Services.GetRequiredService<IOptionsMonitor<CommunicationOptions>>().CurrentValue.CommandCapacity.MaximumOutstanding);
            var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
            using var first = capacity.TryReserve(5).Lease!;
            Assert.AreEqual(CommunicationCommandCapacityAdmission.CountLimit, capacity.TryReserve(1).Admission);
            Assert.AreEqual(1, host.Services.GetRequiredService<CommunicationConfiguration>().CommandCapacity.MaximumOutstanding);
        }
        finally { await ((IAsyncDisposable)host).DisposeAsync(); }
    }

    /// <summary>
    /// 在 CommunicationCommandCapacity 场景下核对 <c>executor.Calls</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Queued Cancellation Keeps Capacity Until The Cold Queue Actually Drains by comparing <c>executor.Calls</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task QueuedCancellationKeepsCapacityUntilTheColdQueueActuallyDrains()
    {
        var capacity = new CommunicationCommandCapacity(new(1)); await using var io = new CommunicationIoBudget(); var executor = new AckExecutor();
        var a = new CommunicationSessionId("A", 1, Guid.NewGuid()); var b = new CommunicationSessionId("B", 1, Guid.NewGuid());
        static CommunicationWriteRequest Request(CommunicationSessionId id) => new(id, Guid.NewGuid(), "fixture", null, [KeyValuePair.Create("P", CommunicationValue.FromBoolean(true))]);
        await using var first = new CommunicationCommandQueue(a, executor, io, null, CommunicationIoKind.Asynchronous, capacity);
        await using var second = new CommunicationCommandQueue(b, executor, io, null, CommunicationIoKind.Asynchronous, capacity);
        using var cancel = new CancellationTokenSource(); var one = first.TryEnqueue(Request(a), cancel.Token); cancel.Cancel(); var retry = Request(b);
        Assert.AreEqual(CommunicationWriteStage.RejectedBeforeSend, one.Ticket.GetSnapshot()["P"].Stage);
        Assert.IsFalse(one.Ticket.Completion.IsCompleted); Assert.AreEqual(1, capacity.GetSnapshot().Outstanding);
        Assert.AreEqual(CommunicationCommandAdmission.HostCapacityFull, second.TryEnqueue(retry).Admission);
        await first.StopAsync(); Assert.AreEqual(0, capacity.GetSnapshot().Outstanding);
        var two = second.TryEnqueue(retry); Assert.AreEqual(CommunicationCommandAdmission.Accepted, two.Admission);
        second.Start(); await two.Ticket.Completion.WaitAsync(TimeSpan.FromSeconds(10)); Assert.AreEqual(1, executor.Calls);
    }

    private sealed class AckExecutor : ICommunicationWriteExecutor
    {
        /// <summary>
        /// 记录 AckExecutor 场景中的 Calls，用于核对预期和实际行为。
        /// <para>Captures calls for comparing expected and observed behavior in AckExecutor.</para>
        /// </summary>
        public int Calls;
        /// <inheritdoc />
        /// <remarks>
        /// 在 AckExecutor 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the execute scenario in AckExecutor within the supplied test conditions.</para>
        /// </remarks>
        public Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            if (attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys))
                foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
            return Task.CompletedTask;
        }
    }
}
