// ============================================================================
// 文件名称 / File Name   : CommunicationSample.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-29 Codex 保留采样时间精度及原时区偏移 / Preserve timestamp precision and offsets
// 功能说明 / Description : 记录点位值、采样质量和接收时间。
//                          Records point values, quality and reception time.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分连接代次，并按逻辑载荷为样本计费。
//                          Distinguishes connection generations and accounts for logical sample bytes.
// 关键约束 / Constraints : 设备时钟可能不同步，时效由接收端判定。
//                          Determine freshness at the receiver because device clocks may differ.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 将点位读数和质量绑定到一次连接，并区分接收时间与设备时间。
/// <para>Binds a reading and quality to one connection and separates reception time from device time.</para>
/// </summary>
public sealed class CommunicationSample
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);

    // DateTimeOffset 的偏移量以整分钟计。保留本地刻度及原偏移，避免每点内嵌两个完整时间结构。
    // Offsets use whole minutes. Keep local ticks and offsets without embedding both full timestamp structs.
    private readonly long _receivedTicks;
    private readonly long _sourceTicks;
    private readonly short _receivedMinutes;
    private readonly short _sourceMinutes;

    /// <summary>
    /// 验证采样标识并计算批次需要预留的字节数。
    /// <para>Validates sample identity and computes its charge against the batch budget.</para>
    /// </summary>
    /// <param name="session">实际采集所用的连接。 / Connection used for acquisition.</param>
    /// <param name="pointId">已去除首尾空白的点位标识，最长 256 个 UTF-16 代码单元。 / Trimmed point ID of at most 256 UTF-16 code units.</param>
    /// <param name="sequence">非负采样序号。 / Nonnegative sample sequence.</param>
    /// <param name="quality">本次采集的质量判定。 / Quality assigned during acquisition.</param>
    /// <param name="value">质量为 Good 时必须提供。 / Required when quality is Good.</param>
    /// <param name="receivedAt">接收端记录的到达时间。 / Arrival time measured at the receiver.</param>
    /// <param name="sourceTimestamp">可选的设备时间，仅供追溯。 / Optional device timestamp for traceability.</param>
    /// <exception cref="ArgumentNullException">会话或点位标识为空引用。 / The session or point ID is null.</exception>
    /// <exception cref="ArgumentException">标识不合规，或有效读数缺少值。 / Invalid identity or missing value on a good sample.</exception>
    /// <exception cref="ArgumentOutOfRangeException">序号为负或质量类别未定义。 / Negative sequence or undefined quality.</exception>
    public CommunicationSample(CommunicationSessionId session, string pointId, long sequence,
        CommunicationQuality quality, CommunicationValue? value,
        DateTimeOffset receivedAt, DateTimeOffset? sourceTimestamp = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId);
        if (pointId.Length > 256 || pointId.Trim() != pointId)
            throw new ArgumentException("Point identity must be trimmed and at most 256 characters.", nameof(pointId));
        long identityBytes;
        try { identityBytes = (long)StrictUtf8.GetByteCount(pointId) + StrictUtf8.GetByteCount(session.DeviceId); }
        catch (System.Text.EncoderFallbackException) { throw new ArgumentException("Sample identities must contain valid Unicode.", nameof(pointId)); }
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        if (!Enum.IsDefined(quality)) throw new ArgumentOutOfRangeException(nameof(quality));
        // [AI-Note] 禁止将无值样本标为有效，以免下游误用默认数值。
        // [AI-Note] Reject missing good values so consumers cannot mistake a default value for a reading.
        if (quality == CommunicationQuality.Good && value is null)
            throw new ArgumentException("A good reading must contain an actual typed value.", nameof(value));
        Session = session;
        PointId = pointId;
        Sequence = sequence;
        Quality = quality;
        Value = value;
        _receivedTicks = receivedAt.Ticks;
        _receivedMinutes = (short)(receivedAt.Offset.Ticks / TimeSpan.TicksPerMinute);
        // 零刻度是有效时间，负值才表示设备没有提供时间戳。
        // Zero ticks is a valid timestamp. Only a negative value denotes an absent device time.
        _sourceTicks = sourceTimestamp?.Ticks ?? -1;
        _sourceMinutes = (short)(sourceTimestamp.GetValueOrDefault().Offset.Ticks / TimeSpan.TicksPerMinute);
        PayloadSizeBytes = identityBytes + (value?.PayloadSizeBytes ?? 0);
    }

    /// <summary>
    /// 重连后用于过滤旧数据的连接标识。
    /// <para>Identifies stale connection data after reconnecting.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 匹配轮询计划的点位键。
    /// <para>Matches this sample to the polling plan.</para>
    /// </summary>
    public string PointId { get; }
    /// <summary>
    /// 用于比对采集顺序的非负序号。
    /// <para>Nonnegative sequence used to compare acquisition order.</para>
    /// </summary>
    public long Sequence { get; }
    /// <summary>
    /// 使用读数前必须核实的采样状态。
    /// <para>Acquisition status to check before using the reading.</para>
    /// </summary>
    public CommunicationQuality Quality { get; }
    /// <summary>
    /// 缺值不得推断为零或关闭状态。
    /// <para>A missing value must not be interpreted as zero or off.</para>
    /// </summary>
    public CommunicationValue? Value { get; }
    /// <summary>
    /// 用于时效判断的接收端时刻。
    /// <para>Receiver timestamp used to evaluate freshness.</para>
    /// </summary>
    public DateTimeOffset ReceivedAt => new(_receivedTicks, TimeSpan.FromTicks(_receivedMinutes * TimeSpan.TicksPerMinute));
    /// <summary>
    /// 保留设备原始时间，设备未提供时为空。
    /// <para>Original device time, or null when omitted.</para>
    /// </summary>
    public DateTimeOffset? SourceTimestamp => _sourceTicks < 0 ? null :
        new DateTimeOffset(_sourceTicks, TimeSpan.FromTicks(_sourceMinutes * TimeSpan.TicksPerMinute));
    /// <summary>
    /// 累计设备标识与点位标识的 UTF-8 字节和实际值载荷。
    /// <para>Counts UTF-8 bytes for both identities plus the value payload.</para>
    /// </summary>
    public long PayloadSizeBytes { get; }

    /// <summary>
    /// 只接受质量良好、接收时间不在未来且未超过允许年龄的样本。
    /// <para>Accepts good samples received no later than now and within the allowed age.</para>
    /// </summary>
    /// <param name="now">接收端当前时间。 / Current time at the receiver.</param>
    /// <param name="maximumAge">正数时效上限，包含边界。 / Positive inclusive age limit.</param>
    /// <returns>仅当质量与时间均满足要求时返回真。 / True only when both quality and age are acceptable.</returns>
    /// <exception cref="ArgumentOutOfRangeException">允许年龄不大于零。 / The age limit is not positive.</exception>
    public bool IsFreshAt(DateTimeOffset now, TimeSpan maximumAge)
    {
        if (maximumAge <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(maximumAge));
        long ageTicks = now.UtcTicks - (_receivedTicks - _receivedMinutes * TimeSpan.TicksPerMinute);
        return Quality == CommunicationQuality.Good && ageTicks >= 0 && ageTicks <= maximumAge.Ticks;
    }
}
