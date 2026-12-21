// ============================================================================
// 文件名称 / File Name   : CommunicationReadPlan.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 定义点位轮询计划和单次采集结果的约束。
//                          Defines polling plans and constraints on a single acquisition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 校验点表、值类型与载荷预算，将报文分组和解码留给驱动。
//                          Validates point identities, value kinds and budgets while leaving framing and decoding to drivers.
// 关键约束 / Constraints : 地址仅供驱动使用，读取失败也须保留该点位的质量信息。
//                          Keep addresses within the driver and preserve quality information even for failed reads.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 固定一次轮询的点表和预算，仅供点位采集使用。
/// <para>Freezes the point map and budgets for polling, separate from message channels and listeners.</para>
/// </summary>
public sealed class CommunicationReadPlan
{
    /// <summary>
    /// 按点位标识建立只读索引，配置文本合计不得超过 65536 字节。
    /// <para>Builds a read-only point index with a combined 65536-byte configuration limit.</para>
    /// </summary>
    /// <param name="points">至少一个点位，标识不可重复。 / One or more points with distinct identifiers.</param>
    /// <param name="limits">本计划的批次限制，空值采用默认配置。 / Batch limits for this plan, or null for defaults.</param>
    /// <exception cref="ArgumentNullException">集合或点位为空引用。 / The sequence or a point is null.</exception>
    /// <exception cref="ArgumentException">没有点位、标识重复、点数或配置字节数超限。 / No points, duplicate keys or excessive point count or configuration size.</exception>
    public CommunicationReadPlan(IEnumerable<CommunicationReadPoint> points, CommunicationSampleBatchLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(points); Limits = limits ?? new();
        var copy = new Dictionary<string, CommunicationReadPoint>(StringComparer.Ordinal); long bytes = 0;
        foreach (var point in points)
        {
            if (copy.Count == Limits.MaximumSamples) throw new ArgumentException("Read point count budget exceeded.", nameof(points));
            ArgumentNullException.ThrowIfNull(point);
            if (!copy.TryAdd(point.PointId, point)) throw new ArgumentException("Duplicate polling point.", nameof(points));
            bytes += point.ConfigurationSizeBytes;
            if (bytes > 65_536) throw new ArgumentException("Read configuration byte budget exceeded.", nameof(points));
        }
        if (copy.Count == 0) throw new ArgumentException("Polling requires at least one point.", nameof(points));
        Points = new System.Collections.ObjectModel.ReadOnlyDictionary<string, CommunicationReadPoint>(copy);
        ConfigurationSizeBytes = bytes;
    }
    /// <summary>
    /// 按区分大小写的标识关联采样请求与返回结果。
    /// <para>Matches requests and samples by case-sensitive identifier.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationReadPoint> Points { get; }
    /// <summary>
    /// 用于规划请求点数并约束结果载荷的预算。
    /// <para>Limits used to size the request and constrain its result payload.</para>
    /// </summary>
    public CommunicationSampleBatchLimits Limits { get; }
    /// <summary>
    /// 全部点位标识和地址占用的 UTF-8 字节数。
    /// <para>UTF-8 bytes consumed by all point identifiers and addresses.</para>
    /// </summary>
    public long ConfigurationSizeBytes { get; }
}
