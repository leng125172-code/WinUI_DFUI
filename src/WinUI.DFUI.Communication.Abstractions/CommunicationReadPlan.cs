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
/// 描述轮询点的逻辑标识及驱动地址，地址不得作为日志标签。
/// <para>Pairs a logical polling identity with a driver address that must not be used as a log label.</para>
/// </summary>
public sealed class CommunicationReadPoint
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    /// <summary>
    /// 校验点位和地址文本，按实际 UTF-8 字节数核算配置开销。
    /// <para>Validates both identifiers and measures their actual UTF-8 storage cost.</para>
    /// </summary>
    /// <param name="pointId">计划内唯一标识，最长 256 个 UTF-16 代码单元。 / Unique plan key of at most 256 UTF-16 code units.</param>
    /// <param name="address">传给驱动的地址，最长 1024 个 UTF-16 代码单元。 / Driver address of at most 1024 UTF-16 code units.</param>
    /// <param name="kind">解码后必须匹配的值类型。 / Required kind of the decoded value.</param>
    /// <param name="maximumValueBytes">单值上限 1～16777216 字节，默认 1024。 / Value limit of 1 to 16777216 bytes, default 1024.</param>
    /// <exception cref="ArgumentNullException">标识或地址为空引用。 / The point identifier or address is null.</exception>
    /// <exception cref="ArgumentException">文本为空白、首尾含空白、过长或 Unicode 无效。 / Text is blank, untrimmed, too long or invalid Unicode.</exception>
    /// <exception cref="ArgumentOutOfRangeException">值类型未定义或单值字节数越界。 / The kind is undefined or the value budget is out of range.</exception>
    public CommunicationReadPoint(string pointId, string address, CommunicationValueKind kind, int maximumValueBytes = 1024)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId); ArgumentException.ThrowIfNullOrWhiteSpace(address);
        if (pointId.Length > 256 || pointId.Trim() != pointId) throw new ArgumentException("Invalid point identity.", nameof(pointId));
        if (address.Length > 1024 || address.Trim() != address) throw new ArgumentException("Invalid read address.", nameof(address));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (maximumValueBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumValueBytes));
        // [AI-Note] 严格编码能拒绝孤立代理项，防止不同地址被替换为相同文本。
        // [AI-Note] Strict encoding rejects unpaired surrogates so distinct addresses cannot collapse to the same replacement text.
        try { ConfigurationSizeBytes = (long)Utf8.GetByteCount(pointId) + Utf8.GetByteCount(address); }
        catch (EncoderFallbackException) { throw new ArgumentException("Read identities and addresses must contain valid Unicode."); }
        PointId = pointId; Address = address; Kind = kind; MaximumValueBytes = maximumValueBytes;
    }
    /// <summary>
    /// 同一计划按序号区分大小写匹配结果的键。
    /// <para>Case-sensitive ordinal key matching samples to this plan.</para>
    /// </summary>
    public string PointId { get; }
    /// <summary>
    /// 由协议驱动解释的原始地址，禁止用作诊断标签。
    /// <para>Raw address interpreted by the protocol adapter. Keep it out of diagnostic labels.</para>
    /// </summary>
    public string Address { get; }
    /// <summary>
    /// 用于判定返回值能否按配置解码的类型。
    /// <para>Expected kind against which the decoded result is checked.</para>
    /// </summary>
    public CommunicationValueKind Kind { get; }
    /// <summary>
    /// 驱动为可变长度结果分配内存前必须检查的字节上限。
    /// <para>Byte ceiling to check before allocating a variable-length result.</para>
    /// </summary>
    public int MaximumValueBytes { get; }
    /// <summary>
    /// 标识与地址的 UTF-8 字节之和，不计采样值。
    /// <para>Combined UTF-8 bytes of the key and address, excluding sample values.</para>
    /// </summary>
    public long ConfigurationSizeBytes { get; }
}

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

/// <summary>
/// 由会话持有的可选采集接口。驱动负责报文分组与解码，不得启动脱离会话的任务或回调。
/// <para>Optional polling executor owned by a session. Drivers group and decode frames without detached tasks or callbacks.</para>
/// </summary>
public interface ICommunicationReadExecutor
{
    /// <summary>
    /// 每个配置点返回一个样本，失败点返回坏质量和空值。分配结果前必须校验数量、类型和字节限制。
    /// <para>Returns one sample per point, using bad quality and null for failures. Check count, type and byte budgets before allocation.</para>
    /// </summary>
    /// <param name="session">所有返回样本必须归属的连接。 / Connection to which all returned samples must belong.</param>
    /// <param name="plan">本轮点表与批次预算。 / Point map and budgets for this acquisition.</param>
    /// <param name="cancellationToken">请求取消采集，不能代替底层停止确认。 / Requests cancellation without certifying transport shutdown.</param>
    /// <returns>仅在原始读操作结束后完成的批次任务。 / A batch task that completes only once the original I/O has ended.</returns>
    Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken cancellationToken);
}
