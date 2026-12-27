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
        // [AI-Note] 只采用数组和列表的实际长度。流式输入逐项校验，不调用外部集合的 Count。
        // [AI-Note] Size from arrays and lists only. Validate lazy inputs as they arrive without calling a custom Count.
        var count = samples switch
        {
            CommunicationSample[] array => array.Length,
            List<CommunicationSample> list => list.Count,
            _ => 0
        };
        var capacity = Math.Min(count, limits.MaximumSamples);
        var copy = new List<CommunicationSample>(capacity);
        // [AI-Note] 索引只保存副本位置加一。保留至少一半空位，碰撞时仍须逐字比较点名。
        // [AI-Note] Store one-based positions only. Keep at least half the slots empty and compare full IDs on collision.
        const int smallLimit = 128;
        Span<byte> positions = capacity is > 0 and <= smallLimit ? stackalloc byte[smallLimit * 2] : default;
        positions.Clear();
        HashSet<string>? points = positions.IsEmpty ? new(capacity, StringComparer.Ordinal) : null;
        long bytes = 0;
        // [AI-Note] 逐项检查再加入快照，避免先物化超大输入。
        // [AI-Note] Check each item before storing it to avoid materializing an oversized input.
        foreach (var sample in samples)
        {
            if (copy.Count == limits.MaximumSamples) throw new ArgumentException("Sample count budget exceeded.", nameof(samples));
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session) throw new ArgumentException("A sample batch must belong to one connection.", nameof(samples));
            if (points is null && copy.Count == smallLimit)
            {
                // [AI-Note] 派生列表的枚举结果可能比 Count 多。保留已读点名，不重新枚举输入。
                // [AI-Note] A derived list may yield more than Count. Carry earlier IDs forward without replaying the source.
                points = new HashSet<string>(smallLimit + 1, StringComparer.Ordinal);
                foreach (var previous in copy) points.Add(previous.PointId);
            }
            bool unique = points is null
                ? TryIndexPoint(positions, copy, sample.PointId)
                : points.Add(sample.PointId);
            if (!unique) throw new ArgumentException("Sample points must be unique within a batch.", nameof(samples));
            bytes += sample.PayloadSizeBytes;
            if (bytes > limits.MaximumPayloadBytes) throw new ArgumentException("Sample payload budget exceeded.", nameof(samples));
            copy.Add(sample);
        }
        if (copy.Count == 0) throw new ArgumentException("A sample batch must not be empty.", nameof(samples));
        Session = session; Samples = copy.AsReadOnly(); PayloadSizeBytes = bytes;
    }
    /// <summary>
    /// 在小批次索引中登记当前点名，遇到同名点时拒绝登记。
    /// <para>Index the current point in a small batch and reject an exact duplicate.</para>
    /// </summary>
    /// <param name="positions">长度为二的幂，零表示空位。 / Power-of-two table with zero marking unused slots.</param>
    /// <param name="copy">已校验的采样副本，至多 127 项。 / Validated snapshot prefix of at most 127 samples.</param>
    /// <param name="pointId">待登记的点名。 / Point ID being admitted.</param>
    /// <returns>点名首次出现时返回 true。 / True for the first occurrence of this ID.</returns>
    private static bool TryIndexPoint(Span<byte> positions, List<CommunicationSample> copy, string pointId)
    {
        int mask = positions.Length - 1;
        int slot = StringComparer.Ordinal.GetHashCode(pointId) & mask;
        while (positions[slot] != 0)
        {
            if (string.Equals(copy[positions[slot] - 1].PointId, pointId, StringComparison.Ordinal)) return false;
            slot = (slot + 1) & mask;
        }
        positions[slot] = checked((byte)(copy.Count + 1));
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
