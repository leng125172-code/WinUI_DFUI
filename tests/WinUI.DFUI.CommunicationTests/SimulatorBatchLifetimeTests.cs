// ============================================================================
// 文件名称 / File Name   : SimulatorBatchLifetimeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-28
// 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证模拟设备切换点表、读取失败和空闲时的样本寿命。
//                          Check simulator sample lifetimes across plan changes, failed reads and idle periods.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-28
// 核心职责 / Core Duty   : 核对批次快照、成功读取次数和调用方放弃的样本。
//                          Verify batch snapshots, successful read counts and discarded samples.
// 关键约束 / Constraints : 只观察公开行为，回收检查期间保持模拟设备在线且不再发起读取。
//                          Observe public behavior with the simulator online and idle during collection checks.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证同一模拟会话连续读取不同点表时，每批数据只属于本次成功读取。
/// <para>Verify that each successful read on a simulator session owns an independent snapshot.</para>
/// </summary>
[TestClass]
public sealed class SimulatorBatchLifetimeTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 在 128 点、单点、129 点和反序 128 点之间切换，回查各批的点序、读数和序号。
    /// <para>Recheck order, readings and sequence numbers after switching between 128, one, 129 and 128 reversed points.</para>
    /// </summary>
    /// <returns>等待各批读取和快照复查完成。 / Awaits all reads and snapshot checks.</returns>
    [TestMethod]
    public async Task RetainedBatchesKeepTheirOriginalOrderAndValuesAcrossPlanChanges()
    {
        await using var session = CreateSession(out var catalog);
        await session.OpenAsync(default).WaitAsync(Deadline);
        int[][] orders =
        [
            Enumerable.Range(0, 128).ToArray(),
            [128],
            Enumerable.Range(0, 129).ToArray(),
            Enumerable.Range(1, 128).Reverse().ToArray()
        ];
        var batches = new List<CommunicationSampleBatch>();
        foreach (var order in orders)
        {
            var plan = new CommunicationReadPlan(order.Select(Point));
            batches.Add(await session.ReadAsync(session.Session, plan, default).WaitAsync(Deadline));
        }

        // [AI-Note] 最后一轮完成后再检查旧批次，才能发现后续读取对旧快照的改写。
        // [AI-Note] Inspect earlier batches after the final read to catch any overwrite by a later plan.
        for (int round = 0; round < orders.Length; round++)
        {
            var batch = batches[round];
            Assert.AreEqual(session.Session, batch.Session);
            Assert.AreEqual(orders[round].Length, batch.Samples.Count);
            for (int index = 0; index < orders[round].Length; index++)
            {
                var sample = batch.Samples[index];
                Assert.AreEqual(session.Session, sample.Session);
                Assert.AreEqual((long)round, sample.Sequence);
                CheckReading(sample, orders[round][index], round);
            }
        }
        Assert.AreEqual(4L, catalog.GetSnapshot("D").SuccessfulReads);
    }

    /// <summary>
    /// 在末点使用错误地址，验证此前各点不会混入下次读取，模拟计数器只随成功批次前进。
    /// <para>Reject a bad final address without leaking earlier samples or advancing the simulated counter.</para>
    /// </summary>
    /// <returns>等待两种点表长度下的失败和恢复读取。 / Awaits failure and recovery for both plan sizes.</returns>
    [TestMethod]
    public async Task InvalidLastAddressLeavesTheNextReadCleanAndCountersUnchanged()
    {
        await using var session = CreateSession(out var catalog);
        await session.OpenAsync(default).WaitAsync(Deadline);
        long successes = 0;
        foreach (int count in new[] { 128, 129 })
        {
            var points = Enumerable.Range(0, count).Select(Point).ToArray();
            points[^1] = new(points[^1].PointId, "wrong-address", CommunicationValueKind.Int64, 8);
            var invalid = new CommunicationReadPlan(points);
            var error = await Assert.ThrowsExactlyAsync<CommunicationTransportException>(
                () => session.ReadAsync(session.Session, invalid, default).WaitAsync(Deadline));
            Assert.AreEqual(CommunicationFailureKind.InvalidConfiguration, error.Kind);
            var failed = catalog.GetSnapshot("D");
            Assert.AreEqual(2 * successes + 1, failed.ReadCalls);
            Assert.AreEqual(successes, failed.SuccessfulReads);

            // [AI-Note] 只读刚才失败的末点。任何残留的前缀样本都会改变返回点数。
            // [AI-Note] Request only the failed final point so any leftover prefix changes the sample count.
            var retry = new CommunicationReadPlan([Point(count - 1)]);
            var batch = await session.ReadAsync(session.Session, retry, default).WaitAsync(Deadline);
            Assert.AreEqual(1, batch.Samples.Count);
            CheckReading(batch.Samples[0], count - 1, successes);
            successes++;
            var recovered = catalog.GetSnapshot("D");
            Assert.AreEqual(2 * successes, recovered.ReadCalls);
            Assert.AreEqual(successes, recovered.SuccessfulReads);
        }
    }

    /// <summary>
    /// 调用方放下整批结果后，仍在线的空闲设备应允许所有样本回收，随后可继续采样。
    /// <para>Allow every discarded sample to be collected while the device stays online and ready for another read.</para>
    /// </summary>
    /// <returns>等待两侧边界的样本回收检查及后续读取。 / Awaits collection checks and follow-up reads at both sizes.</returns>
    [TestMethod]
    public async Task OnlineIdleDeviceReleasesEveryDiscardedSampleBeforeTheNextRead()
    {
        foreach (int count in new[] { 128, 129 })
        {
            await using var session = CreateSession(out var catalog);
            await session.OpenAsync(default).WaitAsync(Deadline);
            var plan = new CommunicationReadPlan(Enumerable.Range(0, count).Select(Point));
            var discarded = await ReadAndForget(session, plan);
            Assert.AreEqual(count, discarded.Length);

            // [AI-Note] 仅在寿命测试中触发回收。留出读取线程退栈的时间，期间不取快照或重读。
            // [AI-Note] Force collection only in this lifetime test. Let the reader unwind without snapshots or new reads.
            for (int attempt = 0; attempt < 5; attempt++)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(10 << attempt)).ConfigureAwait(false);
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
                if (!AnyAlive(discarded)) break;
            }
            Assert.IsFalse(AnyAlive(discarded), $"The idle device retained samples from a {count}-point read.");
            GC.KeepAlive(catalog);
            GC.KeepAlive(session);
            Assert.AreEqual(session.Session, catalog.GetSnapshot("D").ActiveSession);
            var next = await session.ReadAsync(session.Session, plan, default).WaitAsync(Deadline);
            Assert.AreEqual(count, next.Samples.Count);
            CheckReading(next.Samples[^1], count - 1, 1);
            Assert.AreEqual(2L, catalog.GetSnapshot("D").SuccessfulReads);
        }
    }

    private static SimulatorSession CreateSession(out SimulatorCatalog catalog)
    {
        // [AI-Note] 点号决定百位，成功轮次决定个位，便于区分点位错序和上轮残值。
        // [AI-Note] Space counters by 100 so incorrect point order and stale readings are distinguishable.
        var points = Enumerable.Range(0, 129).Select(index => new SimulatorPoint(
            $"P{index}", CommunicationValue.FromInt64(100L * index), signal: SimulatorSignal.Counter));
        catalog = new SimulatorCatalog([new SimulatorDevice("D", points)]);
        var definition = new CommunicationDeviceDefinition("D", "Counter simulator", SimulatorSessionFactory.CapabilityId,
            null, CommunicationResourceIdentity.Named("simulation", "D"));
        return (SimulatorSession)new SimulatorSessionFactory(catalog).Create(definition, new("D", 1, Guid.NewGuid()));
    }

    private static CommunicationReadPoint Point(int index) =>
        new($"P{index}", $"sim/P{index}", CommunicationValueKind.Int64, 8);

    private static void CheckReading(CommunicationSample sample, int index, long priorSuccesses)
    {
        Assert.AreEqual($"P{index}", sample.PointId);
        Assert.AreEqual(CommunicationQuality.Good, sample.Quality);
        Assert.AreEqual(100L * index + priorSuccesses, (long)sample.Value!.ToObject());
    }

    // [AI-Note] 让读取任务和批次留在独立方法内，调用方仅保存样本的弱引用。
    // [AI-Note] Confine the read task and batch to this method. Only weak sample references escape.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference<CommunicationSample>[]> ReadAndForget(
        SimulatorSession session, CommunicationReadPlan plan)
    {
        var batch = await session.ReadAsync(session.Session, plan, default).WaitAsync(Deadline);
        return batch.Samples.Select(sample => new WeakReference<CommunicationSample>(sample)).ToArray();
    }

    // [AI-Note] 每次检查后立即释放查找目标产生的临时强引用，避免跨轮保活。
    // [AI-Note] End temporary strong references from target lookup before the next collection.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool AnyAlive(WeakReference<CommunicationSample>[] samples) =>
        samples.Any(sample => sample.TryGetTarget(out _));
}
