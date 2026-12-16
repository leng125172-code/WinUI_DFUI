// ============================================================================
// 文件名称 / File Name   : CommunicationSampleBatch.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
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
/// 限制每批点数和载荷，避免单次采样耗尽缓存。
/// <para>Bounds each acquisition by both sample count and payload size.</para>
/// </summary>
public sealed class CommunicationSampleBatchLimits
{
    /// <summary>
    /// 在构造批次前确定两项独立上限。
    /// <para>Sets independent count and payload limits before batch construction.</para>
    /// </summary>
    /// <param name="maximumSamples">每批 1～4096 个样本，默认 256。 / From 1 to 4096 samples per batch, default 256.</param>
    /// <param name="maximumPayloadBytes">每批 1～16777216 字节，默认 65536。 / From 1 to 16777216 bytes per batch, default 65536.</param>
    /// <exception cref="ArgumentOutOfRangeException">任一上限超出支持范围。 / Either limit is outside its supported range.</exception>
    public CommunicationSampleBatchLimits(int maximumSamples = 256, int maximumPayloadBytes = 65_536)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        MaximumSamples = maximumSamples; MaximumPayloadBytes = maximumPayloadBytes;
    }
    /// <summary>
    /// 每个点位只占一个名额，坏质量样本同样计数。
    /// <para>Each point occupies one slot, including samples with bad quality.</para>
    /// </summary>
    public int MaximumSamples { get; }
    /// <summary>
    /// 按样本载荷累计的字节上限，不含容器开销。
    /// <para>Caps the sum of sample payload bytes, excluding collection overhead.</para>
    /// </summary>
    public int MaximumPayloadBytes { get; }
}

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
        var copy = new List<CommunicationSample>(); var points = new HashSet<string>(StringComparer.Ordinal); long bytes = 0;
        // [AI-Note] 逐项检查再加入快照，避免先物化超大输入。
        // [AI-Note] Check each item before storing it to avoid materializing an oversized input.
        foreach (var sample in samples)
        {
            if (copy.Count == limits.MaximumSamples) throw new ArgumentException("Sample count budget exceeded.", nameof(samples));
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session) throw new ArgumentException("A sample batch must belong to one connection.", nameof(samples));
            if (!points.Add(sample.PointId)) throw new ArgumentException("Sample points must be unique within a batch.", nameof(samples));
            bytes += sample.PayloadSizeBytes;
            if (bytes > limits.MaximumPayloadBytes) throw new ArgumentException("Sample payload budget exceeded.", nameof(samples));
            copy.Add(sample);
        }
        if (copy.Count == 0) throw new ArgumentException("A sample batch must not be empty.", nameof(samples));
        Session = session; Samples = Array.AsReadOnly(copy.ToArray()); PayloadSizeBytes = bytes;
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
