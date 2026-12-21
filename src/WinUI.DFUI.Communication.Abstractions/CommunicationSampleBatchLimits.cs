// ============================================================================
// 文件名称 / File Name   : CommunicationSampleBatchLimits.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationSampleBatch.cs 拆分 / Extracted from CommunicationSampleBatch.cs
// 功能说明 / Description : 限制每批点数和载荷，避免单次采样耗尽缓存。
//                          Bounds each acquisition by both sample count and payload size.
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
