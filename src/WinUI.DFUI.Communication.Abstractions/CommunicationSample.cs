// ============================================================================
// 文件名称 / File Name   : CommunicationSample.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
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
/// 同时核对设备、代次和连接标识，防止不同宿主的同代次样本混用。
/// <para>Combines device, generation and connection identities to separate equal generations from different hosts.</para>
/// </summary>
public sealed record CommunicationSessionId
{
    /// <summary>
    /// 构造可跨宿主区分的连接标识。
    /// <para>Identifies a connection across host instances.</para>
    /// </summary>
    /// <param name="deviceId">不含首尾空白的设备标识，最长 128 个 UTF-16 代码单元。 / Trimmed device ID of at most 128 UTF-16 code units.</param>
    /// <param name="generation">当前宿主内的正数代次。 / Positive generation within the host.</param>
    /// <param name="connectionId">本次连接的非空标识。 / Nonempty identifier of this connection.</param>
    /// <exception cref="ArgumentNullException">设备标识为空引用。 / The device ID is null.</exception>
    /// <exception cref="ArgumentException">设备标识无效或连接标识为空。 / Invalid device ID or empty connection ID.</exception>
    /// <exception cref="ArgumentOutOfRangeException">代次不为正数。 / The generation is not positive.</exception>
    public CommunicationSessionId(string deviceId, long generation, Guid connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId)
            throw new ArgumentException("Device identity must be trimmed and at most 128 characters.", nameof(deviceId));
        if (generation <= 0) throw new ArgumentOutOfRangeException(nameof(generation));
        if (connectionId == Guid.Empty) throw new ArgumentException("A connection identity is required.", nameof(connectionId));
        DeviceId = deviceId;
        Generation = generation;
        ConnectionId = connectionId;
    }

    /// <summary>
    /// 关联点表配置的设备键。
    /// <para>Device key used to locate the point configuration.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 只在所属宿主内比较的连接代次。
    /// <para>Connection generation comparable only within the owning host.</para>
    /// </summary>
    public long Generation { get; }
    /// <summary>
    /// 在宿主重建后仍可区分旧连接的唯一标识。
    /// <para>Distinguishes prior connections after the host is recreated.</para>
    /// </summary>
    public Guid ConnectionId { get; }
}

/// <summary>
/// 标识采样结果的可用程度，与接收时间共同决定时效。
/// <para>Indicates whether a reading is usable alongside its reception timestamp.</para>
/// </summary>
public enum CommunicationQuality
{
    /// <summary>已取得有效值，仍须核对时效。 / Valid reading subject to a separate age check.</summary>
    Good,
    /// <summary>有疑问的采样结果，使用前须核实。 / A questionable reading requiring verification.</summary>
    Uncertain,
    /// <summary>本次采样不可用，允许缺值。 / Unusable reading that may have no value.</summary>
    Bad,
    /// <summary>数据已过期，不应用作当前读数。 / Expired data unsuitable as a current reading.</summary>
    Stale
}

/// <summary>
/// 限定驱动交付的数据类型及逻辑载荷计量方式。
/// <para>Specifies the decoded value type and how its logical payload is measured.</para>
/// </summary>
public enum CommunicationValueKind
{
    /// <summary>开关量，逻辑载荷为一字节。 / Discrete state charged as one byte.</summary>
    Boolean,
    /// <summary>可为负的整数读数。 / Integer readings that can be negative.</summary>
    Int64,
    /// <summary>无符号计数或寄存器值。 / Unsigned counters or register values.</summary>
    UInt64,
    /// <summary>仅接受有限的双精度值。 / Finite double precision values only.</summary>
    Float64,
    /// <summary>十进制定点读数，按 16 字节计入预算。 / Decimal readings charged at 16 bytes.</summary>
    Decimal,
    /// <summary>按严格 UTF-8 编码计量的文本。 / Text measured with strict UTF-8 encoding.</summary>
    Text,
    /// <summary>保留驱动提供的字节顺序。 / Binary data in adapter-supplied byte order.</summary>
    Bytes
}


/// <summary>
/// 保存不可变的点位值，变长载荷由运行时限制。
/// <para>Holds immutable point data with runtime limits on variable-length payloads.</para>
/// </summary>
public sealed class CommunicationValue
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);
    private readonly object _value;

    private CommunicationValue(CommunicationValueKind kind, object value)
    {
        Kind = kind;
        _value = value;
    }

    /// <summary>
    /// 用于校验返回值与点表声明的类型是否一致。
    /// <para>Used to compare the decoded type with the configured point type.</para>
    /// </summary>
    public CommunicationValueKind Kind { get; }

    /// <summary>
    /// 按逻辑值计量，不包含协议帧头或托管对象开销。
    /// <para>Measures logical bytes without frame headers or managed object overhead.</para>
    /// </summary>
    public int PayloadSizeBytes => _value switch
    {
        byte[] bytes => bytes.Length,
        string text => StrictUtf8.GetByteCount(text),
        bool => 1,
        decimal => 16,
        _ => 8
    };
    /// <summary>
    /// 按一字节计入开关量预算。
    /// <para>Charges one byte for a discrete state.</para>
    /// </summary>
    /// <param name="value">开关状态。 / Discrete state.</param>
    /// <returns>类型固定为 Boolean 的不可变值。 / An immutable value tagged as Boolean.</returns>
    public static CommunicationValue FromBoolean(bool value) => new(CommunicationValueKind.Boolean, value);
    /// <summary>
    /// 保留有符号整数的负值和完整精度。
    /// <para>Preserves negative values and full signed integer precision.</para>
    /// </summary>
    /// <param name="value">带符号的读数。 / Signed reading.</param>
    /// <returns>类型固定为 Int64 的不可变值。 / An immutable value tagged as Int64.</returns>
    public static CommunicationValue FromInt64(long value) => new(CommunicationValueKind.Int64, value);
    /// <summary>
    /// 保存无符号计数，不经过浮点转换。
    /// <para>Preserves unsigned counters without floating-point conversion.</para>
    /// </summary>
    /// <param name="value">无符号原始值。 / Raw unsigned value.</param>
    /// <returns>类型固定为 UInt64 的不可变值。 / An immutable value tagged as UInt64.</returns>
    public static CommunicationValue FromUInt64(ulong value) => new(CommunicationValueKind.UInt64, value);
    /// <summary>
    /// 保留十进制读数，避免转换为二进制浮点。
    /// <para>Preserves decimal precision without binary floating-point conversion.</para>
    /// </summary>
    /// <param name="value">十进制读数。 / Decimal reading.</param>
    /// <returns>类型固定为 Decimal 的不可变值。 / An immutable value tagged as Decimal.</returns>
    public static CommunicationValue FromDecimal(decimal value) => new(CommunicationValueKind.Decimal, value);

    /// <summary>
    /// 拒绝用非有限值代替质量标记。
    /// <para>Rejects nonfinite values used in place of quality flags.</para>
    /// </summary>
    /// <param name="value">有限双精度读数。 / Finite double-precision reading.</param>
    /// <returns>类型固定为 Float64 的不可变值。 / An immutable value tagged as Float64.</returns>
    /// <exception cref="ArgumentOutOfRangeException">读数为 NaN 或无穷大。 / The reading is NaN or infinite.</exception>
    public static CommunicationValue FromFloat64(double value)
    {
        // [AI-Note] 非有限数无法作为有效工艺读数，异常状态由质量字段传递。
        // [AI-Note] Report invalid measurements through quality rather than accepting nonfinite process values.
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), "Non-finite readings need an explicit invalid-quality representation.");
        return new(CommunicationValueKind.Float64, value);
    }

    /// <summary>
    /// 严格校验文本，避免计算载荷时替换无效字符。
    /// <para>Validates text before budgeting to avoid replacing invalid characters.</para>
    /// </summary>
    /// <param name="value">有效的 Unicode 文本。 / Valid Unicode text.</param>
    /// <returns>类型固定为 Text 的不可变值。 / An immutable value tagged as Text.</returns>
    /// <exception cref="ArgumentNullException">输入为空引用。 / The input is null.</exception>
    /// <exception cref="ArgumentException">文本含无效代理项。 / The text contains invalid surrogates.</exception>
    public static CommunicationValue FromText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        try { _ = StrictUtf8.GetByteCount(value); }
        catch (System.Text.EncoderFallbackException error)
        { throw new ArgumentException("Text values must contain valid Unicode.", nameof(value), error); }
        return new(CommunicationValueKind.Text, value);
    }

    // [AI-Note] 接收缓冲区可被驱动复用，快照必须拥有独立的字节副本。
    // [AI-Note] The driver may reuse its receive buffer. A snapshot must own its bytes.
    /// <summary>
    /// 复制输入以隔离驱动复用的接收缓冲区。
    /// <para>Copies the input to isolate it from reused driver buffers.</para>
    /// </summary>
    /// <param name="value">按驱动顺序排列的字节。 / Bytes in driver order.</param>
    /// <returns>类型固定为 Bytes 的不可变值。 / An immutable value tagged as Bytes.</returns>
    public static CommunicationValue FromBytes(ReadOnlySpan<byte> value) => new(CommunicationValueKind.Bytes, value.ToArray());

    /// <summary>
    /// 二进制数据每次返回独立副本，避免调用方改变已发布的读数。
    /// <para>Returns a fresh binary copy so callers cannot mutate published readings.</para>
    /// </summary>
    /// <returns>原始标量、不可变文本或字节副本。 / A scalar, immutable text or a byte copy.</returns>
    public object ToObject() => _value is byte[] bytes ? bytes.ToArray() : _value;
}

/// <summary>
/// 将点位读数和质量绑定到一次连接，并区分接收时间与设备时间。
/// <para>Binds a reading and quality to one connection and separates reception time from device time.</para>
/// </summary>
public sealed class CommunicationSample
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);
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
        ReceivedAt = receivedAt;
        SourceTimestamp = sourceTimestamp;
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
    public DateTimeOffset ReceivedAt { get; }
    /// <summary>
    /// 保留设备原始时间，设备未提供时为空。
    /// <para>Original device time, or null when omitted.</para>
    /// </summary>
    public DateTimeOffset? SourceTimestamp { get; }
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
        return Quality == CommunicationQuality.Good && now >= ReceivedAt && now - ReceivedAt <= maximumAge;
    }
}
