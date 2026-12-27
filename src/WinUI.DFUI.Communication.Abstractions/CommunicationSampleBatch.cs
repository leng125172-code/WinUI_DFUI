// ============================================================================
// 文件名称 / File Name   : CommunicationSampleBatch.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-26 Codex 按已知点数预留批次容量 / Reserve bounded capacity for known batch sizes
//                          2026-12-27 Codex 小批次按点名查重 / Index point names in small batches
// 功能说明 / Description : 约束单次采样的点数和载荷，隔离不同会话的结果。
//                          Bounds sample counts and payloads while keeping results from different sessions separate.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在发布前校验点位唯一性、会话归属和累计字节数。
//                          Validates point uniqueness, session ownership and total bytes before publication.
// 关键约束 / Constraints : 拒绝空批次和超限数据，不得静默截断。
//                          Reject empty and oversized batches without silently dropping samples.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 保存一次会话内的采样快照，构造过程不访问设备。
/// <para>Captures samples from one session without performing device I/O.</para>
/// </summary>
public sealed class CommunicationSampleBatch
{
    /// <summary>
    /// 复制输入并在发布前核对每个样本的连接代次。
    /// <para>Copies the input and verifies the connection generation of every sample before publication.</para>
    /// </summary>
    /// <param name="session">批次所属的设备连接。 / Device connection owning this batch.</param>
    /// <param name="samples">按采集顺序提供的非空样本集合。 / Nonempty samples in acquisition order.</param>
    /// <param name="limits">为空时使用默认点数和字节限制。 / Null selects the default count and byte limits.</param>
    /// <exception cref="ArgumentNullException">会话、集合或其中的样本为空。 / The session, sequence or an element is null.</exception>
    /// <exception cref="ArgumentException">集合为空、跨会话、点位重复或超限。 / The batch is empty, mixes sessions, repeats a point or exceeds a limit.</exception>
    public CommunicationSampleBatch(CommunicationSessionId session, IEnumerable<CommunicationSample> samples, CommunicationSampleBatchLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(samples); limits ??= new();
        // [AI-Note] 仅为长度已知且未超限的普通集合复制一次。派生列表可能重写枚举，须按实际输入校验。
        // [AI-Note] Copy only bounded plain collections up front. Derived lists may enumerate different elements.
        CommunicationSample[]? snapshot = samples switch
        {
            CommunicationSample[] array when array.Length <= limits.MaximumSamples => (CommunicationSample[])array.Clone(),
            List<CommunicationSample> list when list.GetType() == typeof(List<CommunicationSample>) &&
                list.Count <= limits.MaximumSamples => list.ToArray(),
            _ => null
        };
        long bytes = 0;
        if (snapshot is not null)
        {
            // [AI-Note] 索引存放位置加一。超过半表容量的批次继续使用按完整点名做序数比较的集合。
            // [AI-Note] Store one-based positions. Above half occupancy retain the ordinal set for larger batches.
            if (snapshot.Length == 0) throw new ArgumentException("A sample batch must not be empty.", nameof(samples));
            if (snapshot.Length > limits.MaximumSamples) throw new ArgumentException("Sample count budget exceeded.", nameof(samples));
            Span<byte> positions = snapshot.Length <= 128 ? stackalloc byte[256] : default;
            positions.Clear();
            HashSet<string>? points = positions.IsEmpty ? new(snapshot.Length, StringComparer.Ordinal) : null;
            for (int i = 0; i < snapshot.Length; ++i)
            {
                var sample = snapshot[i];
                CheckSample(sample);
                bool unique = points is null
                    ? TryIndexPoint(positions, snapshot.AsSpan(0, i), sample.PointId)
                    : points.Add(sample.PointId);
                CheckPayload(sample, unique);
            }
            Samples = Array.AsReadOnly(snapshot);
        }
        else
        {
            // [AI-Note] 未知长度时只枚举一次，读到超限的第一项立即拒绝。
            // [AI-Note] Enumerate an unknown source once, stopping at its first excess element.
            var copy = new List<CommunicationSample>();
            var points = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sample in samples)
            {
                if (copy.Count == limits.MaximumSamples) throw new ArgumentException("Sample count budget exceeded.", nameof(samples));
                CheckSample(sample);
                CheckPayload(sample, points.Add(sample.PointId));
                copy.Add(sample);
            }
            if (copy.Count == 0) throw new ArgumentException("A sample batch must not be empty.", nameof(samples));
            Samples = copy.AsReadOnly();
        }
        Session = session;
        PayloadSizeBytes = bytes;

        void CheckSample(CommunicationSample sample)
        {
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session) throw new ArgumentException("A sample batch must belong to one connection.", nameof(samples));
        }

        void CheckPayload(CommunicationSample sample, bool unique)
        {
            if (!unique) throw new ArgumentException("Sample points must be unique within a batch.", nameof(samples));
            bytes += sample.PayloadSizeBytes;
            if (bytes > limits.MaximumPayloadBytes) throw new ArgumentException("Sample payload budget exceeded.", nameof(samples));
        }
    }

    /// <summary>
    /// 在小批次索引中登记当前点名，遇到同名点时拒绝登记。
    /// <para>Index the current point in a small batch and reject an exact duplicate.</para>
    /// </summary>
    /// <param name="positions">长度为二的幂，零表示空位。 / Power-of-two table with zero marking unused slots.</param>
    /// <param name="copy">已校验的采样副本，至多 127 项。 / Validated snapshot prefix of at most 127 samples.</param>
    /// <param name="pointId">待登记的点名。 / Point ID being admitted.</param>
    /// <returns>点名首次出现时返回 true。 / True for the first occurrence of this ID.</returns>
    private static bool TryIndexPoint(Span<byte> positions, ReadOnlySpan<CommunicationSample> copy, string pointId)
    {
        int mask = positions.Length - 1;
        int slot = StringComparer.Ordinal.GetHashCode(pointId) & mask;
        while (positions[slot] != 0)
        {
            if (string.Equals(copy[positions[slot] - 1].PointId, pointId, StringComparison.Ordinal)) return false;
            slot = (slot + 1) & mask;
        }
        positions[slot] = checked((byte)(copy.Length + 1));
        return true;
    }

    /// <summary>
    /// 用于识别重连前残留批次的连接标识。
    /// <para>Connection identity used to discard stale batches after reconnection.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 保持输入顺序的只读快照，同一点位最多出现一次。
    /// <para>Read-only snapshot in input order with at most one sample per point.</para>
    /// </summary>
    public IReadOnlyList<CommunicationSample> Samples { get; }
    /// <summary>
    /// 供订阅缓冲区记账的实际样本载荷总字节数。
    /// <para>Total sample payload bytes charged to subscription buffers.</para>
    /// </summary>
    public long PayloadSizeBytes { get; }
}
