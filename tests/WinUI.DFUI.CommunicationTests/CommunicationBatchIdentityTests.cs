// ============================================================================
// 文件名称 / File Name   : CommunicationBatchIdentityTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 检查不同批量下的点名判重、采集顺序和单次枚举。
//                          Check point identity, acquisition order and single-pass enumeration across batch sizes.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 区分同桶点名、大小写差异和相同文本，并用实际枚举结果核对样本上限。
//                          Distinguish bucket collisions, case variants and equal text. Enforce limits on actual enumeration.
// 关键约束 / Constraints : 仅用进程内合成样本，不依赖固定哈希值，不访问设备。
//                          Use synthetic in-process samples without fixed hash values or device access.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 采样批次按点名的序号比较结果判重，点数和输入容器的变化不能改变这一规则。
/// <para>Point IDs use ordinal equality regardless of sample count or input container.</para>
/// </summary>
[TestClass]
public sealed class CommunicationBatchIdentityTests
{
    /// <summary>
    /// 一百点数组中，同桶的不同点和仅大小写不同的点均须保留。修改原数组不影响批次顺序。
    /// <para>Preserve colliding names and case variants in a 100-point array. Later array changes must not reorder the batch.</para>
    /// </summary>
    [TestMethod]
    public void HundredPointsKeepDistinctNamesAndOriginalArrayOrder()
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var expected = Samples(session, 100);
        var input = expected.ToArray();
        var batch = new CommunicationSampleBatch(session, input);
        Array.Reverse(input);
        CheckSnapshot(session, expected, batch);
        RejectDuplicate(session, DuplicateLast(expected));
    }

    /// <summary>
    /// 一百二十八点列表清空后，快照仍须完整。派生列表即使报告更大的数量，也只按实际枚举项计数。
    /// <para>Keep all 128 points after clearing the list. An inflated count on a derived list must not reject the actual sequence.</para>
    /// </summary>
    [TestMethod]
    public void At128PointsListCountCannotOverrideEnumeration()
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var expected = Samples(session, 128);
        var input = expected.ToList();
        var batch = new CommunicationSampleBatch(session, input);
        input.Clear();
        CheckSnapshot(session, expected, batch);
        RejectDuplicate(session, DuplicateLast(expected).ToList());

        var inflated = new DivergentList(expected, 129);
        Assert.AreEqual(129, inflated.Count);
        CheckSnapshot(session, expected, new CommunicationSampleBatch(session, inflated, new(128)));
        Assert.AreEqual(1, inflated.Passes);
    }

    /// <summary>
    /// 第一百二十九项跨过计数边界时仍要核对先前的点名，列表报告的较小数量不能掩盖重复或超限。
    /// <para>Compare item 129 against earlier points even when a list reports fewer elements. Reject both duplicates and overflow.</para>
    /// </summary>
    [TestMethod]
    public void At129PointsAnUnderreportedListCannotHideTheLastPoint()
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var expected = Samples(session, 129);
        CheckSnapshot(session, expected, new CommunicationSampleBatch(session, expected));
        var repeated = DuplicateLast(expected);
        RejectDuplicate(session, repeated);

        var input = new DivergentList(expected, 100);
        Assert.AreEqual(100, input.Count);
        CheckSnapshot(session, expected, new CommunicationSampleBatch(session, input));
        Assert.AreEqual(1, input.Passes);
        var duplicate = new DivergentList(repeated, 100);
        RejectDuplicate(session, duplicate);
        Assert.AreEqual(1, duplicate.Passes);
        var excess = new DivergentList(expected, 100);
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSampleBatch(session, excess, new(128)));
        Assert.AreEqual(1, excess.Passes);
    }

    /// <summary>
    /// 四千零九十六点允许完整交付。遇到第一个超限点应立即拒绝，不能重读、截断或继续枚举。
    /// <para>Accept all 4096 points. Reject the first excess sample without a second pass, truncation or further enumeration.</para>
    /// </summary>
    [TestMethod]
    public void MaximumBatchConsumesOnePassAndStopsOnTheFirstExcessPoint()
    {
        var session = new CommunicationSessionId("D", 1, Guid.NewGuid());
        var expected = Samples(session, 4096);
        var limits = new CommunicationSampleBatchLimits(4096, 1_048_576);
        CheckSnapshot(session, expected, new CommunicationSampleBatch(session, expected, limits));
        RejectDuplicate(session, DuplicateLast(expected), limits);

        int passes = 0, yielded = 0;
        IEnumerable<CommunicationSample> Stream(bool overflow)
        {
            if (++passes != 1) throw new InvalidOperationException("The sample source was enumerated twice.");
            foreach (var sample in expected)
            {
                yielded++;
                yield return sample;
            }
            if (!overflow) yield break;
            // [AI-Note] 超限项本身有独立点名且字节预算充足，确保异常只能来自点数限制。
            // [AI-Note] The excess point has a unique ID and fits the byte budget, isolating the count limit.
            yielded++;
            yield return Sample(session, "Overflow", 4096);
            throw new InvalidOperationException("Enumeration continued past the first excess sample.");
        }

        CheckSnapshot(session, expected, new CommunicationSampleBatch(session, Stream(false), limits));
        Assert.AreEqual(1, passes);
        Assert.AreEqual(4096, yielded);
        passes = yielded = 0;
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSampleBatch(session, Stream(true), limits));
        Assert.AreEqual(1, passes);
        Assert.AreEqual(4097, yielded);
    }

    private static CommunicationSample Sample(CommunicationSessionId session, string point, int index) =>
        new(session, point, index, CommunicationQuality.Good, CommunicationValue.FromInt64(index), DateTimeOffset.UnixEpoch);

    private static CommunicationSample[] Samples(CommunicationSessionId session, int count)
    {
        // [AI-Note] 哈希种子随进程变化。513 个不同点名分入 256 个桶，至少有一桶包含三个不同点名。
        // [AI-Note] Hash seeds vary by process. Putting 513 names into 256 buckets guarantees three distinct names in one bucket.
        var collisions = Enumerable.Range(0, 513).Select(i => $"Probe{i}")
            .GroupBy(name => StringComparer.Ordinal.GetHashCode(name) & 255)
            .First(group => group.Count() >= 3).Take(3).ToArray();
        var samples = Enumerable.Range(0, count).Select(i => Sample(session, $"P{i}", i)).ToArray();
        samples[0] = Sample(session, collisions[0], 0);
        samples[1] = Sample(session, collisions[1], 1);
        samples[2] = Sample(session, "Speed", 2);
        samples[3] = Sample(session, "speed", 3);
        samples[^2] = Sample(session, collisions[2], count - 2);
        return samples;
    }

    private static CommunicationSample[] DuplicateLast(CommunicationSample[] original)
    {
        // [AI-Note] 复制碰撞链中第二个点名的文本，并保留末项自己的序号，排除仅按引用或序号判重的实现。
        // [AI-Note] Copy the second colliding name but retain the last sequence to expose reference-only or sequence-only checks.
        var input = original.ToArray();
        string repeated = new(original[1].PointId.ToCharArray());
        Assert.AreNotSame(original[1].PointId, repeated);
        Assert.AreEqual(original[1].PointId, repeated);
        input[^1] = Sample(original[1].Session, repeated, input.Length - 1);
        return input;
    }

    private static void RejectDuplicate(CommunicationSessionId session, IEnumerable<CommunicationSample> input,
        CommunicationSampleBatchLimits? limits = null)
    {
        var error = Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSampleBatch(session, input, limits));
        Assert.AreEqual("samples", error.ParamName);
    }

    private static void CheckSnapshot(CommunicationSessionId session, CommunicationSample[] expected,
        CommunicationSampleBatch batch)
    {
        Assert.AreEqual(session, batch.Session);
        Assert.AreEqual(expected.Length, batch.Samples.Count);
        Assert.AreEqual(expected.Sum(item => item.PayloadSizeBytes), batch.PayloadSizeBytes);
        for (int i = 0; i < expected.Length; i++)
            Assert.AreSame(expected[i], batch.Samples[i]);
    }

    /// <summary>
    /// 基类存储只提供数量提示，泛型枚举器单独提供真正的采样序列。
    /// <para>The base storage provides only a count hint. The generic enumerator supplies the actual sample sequence.</para>
    /// </summary>
    private sealed class DivergentList : List<CommunicationSample>, IEnumerable<CommunicationSample>
    {
        private readonly IEnumerable<CommunicationSample> _actual;
        /// <summary>输入被枚举的次数。 / Number of passes over the input.</summary>
        internal int Passes { get; private set; }

        /// <summary>
        /// 模拟基类计数与实际枚举不一致的列表。
        /// <para>Construct a list whose base count differs from its enumerated length.</para>
        /// </summary>
        /// <param name="actual">枚举值。 / Values to enumerate.</param>
        /// <param name="reported">基类返回的数量。 / Count returned by the base list.</param>
        internal DivergentList(CommunicationSample[] actual, int reported) : base(Enumerable.Repeat(actual[0], reported))
        {
            _actual = actual;
        }

        /// <inheritdoc />
        IEnumerator<CommunicationSample> IEnumerable<CommunicationSample>.GetEnumerator()
        {
            if (++Passes != 1) throw new InvalidOperationException("The derived list was enumerated twice.");
            return _actual.GetEnumerator();
        }
    }
}
