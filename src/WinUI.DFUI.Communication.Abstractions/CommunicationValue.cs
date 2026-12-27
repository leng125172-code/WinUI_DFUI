// ============================================================================
// 文件名称 / File Name   : CommunicationValue.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationSample.cs 拆分 / Extracted from CommunicationSample.cs
//                          2026-12-28 Codex 首次取值时装箱 / Defer scalar boxing until first access
// 功能说明 / Description : 保存不可变的点位值，变长载荷由运行时限制。
//                          Holds immutable point data with runtime limits on variable-length payloads.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 保留原始类型和位模式，按逻辑字节数计量载荷。
//                          Preserves the original type and bits and reports logical payload bytes.
// 关键约束 / Constraints : 多订阅者共用不可变标量，二进制读数始终复制。
//                          Share immutable scalars between subscribers and copy binary readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 保存不可变的点位值，变长载荷由运行时限制。
/// <para>Holds immutable point data with runtime limits on variable-length payloads.</para>
/// </summary>
public sealed class CommunicationValue
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);
    // [AI-Note] 采集与队列计量只需类型和长度。共用四个类型标记，避免为未读取的点逐项装箱。
    // [AI-Note] Acquisition and queue accounting need only type and size. Share four tags for unread scalars.
    private static readonly object BooleanTag = CommunicationValueKind.Boolean;
    private static readonly object SignedTag = CommunicationValueKind.Int64;
    private static readonly object UnsignedTag = CommunicationValueKind.UInt64;
    private static readonly object FloatTag = CommunicationValueKind.Float64;
    private readonly long _bits;
    private object _value;

    private CommunicationValue(object value, long bits = 0)
    {
        _value = value;
        _bits = bits;
    }

    /// <summary>
    /// 用于校验返回值与点表声明的类型是否一致。
    /// <para>Used to compare the decoded type with the configured point type.</para>
    /// </summary>
    public CommunicationValueKind Kind => Volatile.Read(ref _value) switch
    {
        CommunicationValueKind tag => tag,
        bool => CommunicationValueKind.Boolean,
        long => CommunicationValueKind.Int64,
        ulong => CommunicationValueKind.UInt64,
        double => CommunicationValueKind.Float64,
        decimal => CommunicationValueKind.Decimal,
        string => CommunicationValueKind.Text,
        byte[] => CommunicationValueKind.Bytes,
        _ => throw new InvalidOperationException("Unknown point value type.")
    };

    /// <summary>
    /// 按逻辑值计量，不包含协议帧头或托管对象开销。
    /// <para>Measures logical bytes without frame headers or managed object overhead.</para>
    /// </summary>
    public int PayloadSizeBytes => Volatile.Read(ref _value) switch
    {
        byte[] bytes => bytes.Length,
        string text => StrictUtf8.GetByteCount(text),
        bool or CommunicationValueKind.Boolean => 1,
        decimal => 16,
        _ => 8
    };
    /// <summary>
    /// 按一字节计入开关量预算。
    /// <para>Charges one byte for a discrete state.</para>
    /// </summary>
    /// <param name="value">开关状态。 / Discrete state.</param>
    /// <returns>类型固定为 Boolean 的不可变值。 / An immutable value tagged as Boolean.</returns>
    public static CommunicationValue FromBoolean(bool value) => new(BooleanTag, value ? 1 : 0);
    /// <summary>
    /// 保留有符号整数的负值和完整精度。
    /// <para>Preserves negative values and full signed integer precision.</para>
    /// </summary>
    /// <param name="value">带符号的读数。 / Signed reading.</param>
    /// <returns>类型固定为 Int64 的不可变值。 / An immutable value tagged as Int64.</returns>
    public static CommunicationValue FromInt64(long value) => new(SignedTag, value);
    /// <summary>
    /// 保存无符号计数，不经过浮点转换。
    /// <para>Preserves unsigned counters without floating-point conversion.</para>
    /// </summary>
    /// <param name="value">无符号原始值。 / Raw unsigned value.</param>
    /// <returns>类型固定为 UInt64 的不可变值。 / An immutable value tagged as UInt64.</returns>
    public static CommunicationValue FromUInt64(ulong value) => new(UnsignedTag, unchecked((long)value));
    /// <summary>
    /// 保留十进制读数，避免转换为二进制浮点。
    /// <para>Preserves decimal precision without binary floating-point conversion.</para>
    /// </summary>
    /// <param name="value">十进制读数。 / Decimal reading.</param>
    /// <returns>类型固定为 Decimal 的不可变值。 / An immutable value tagged as Decimal.</returns>
    public static CommunicationValue FromDecimal(decimal value) => new(value);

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
        return new(FloatTag, BitConverter.DoubleToInt64Bits(value));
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
        return new(value);
    }

    // [AI-Note] 接收缓冲区可被驱动复用，快照必须拥有独立的字节副本。
    // [AI-Note] The driver may reuse its receive buffer. A snapshot must own its bytes.
    /// <summary>
    /// 复制输入以隔离驱动复用的接收缓冲区。
    /// <para>Copies the input to isolate it from reused driver buffers.</para>
    /// </summary>
    /// <param name="value">按驱动顺序排列的字节。 / Bytes in driver order.</param>
    /// <returns>类型固定为 Bytes 的不可变值。 / An immutable value tagged as Bytes.</returns>
    public static CommunicationValue FromBytes(ReadOnlySpan<byte> value) => new(value.ToArray());

    /// <summary>
    /// 二进制数据每次返回独立副本，避免调用方改变已发布的读数。
    /// <para>Returns a fresh binary copy so callers cannot mutate published readings.</para>
    /// </summary>
    /// <returns>原始标量、不可变文本或字节副本。 / A scalar, immutable text or a byte copy.</returns>
    public object ToObject()
    {
        var current = Volatile.Read(ref _value);
        if (current is byte[] bytes) return bytes.ToArray();
        if (current is not CommunicationValueKind tag) return current;

        // [AI-Note] 整数保留全部 64 位，浮点按原位模式还原，不能把负零转成正零。
        // [AI-Note] Preserve all integer bits and reconstruct the exact double, including negative zero.
        object boxed = tag switch
        {
            CommunicationValueKind.Boolean => (object)(_bits != 0),
            CommunicationValueKind.Int64 => (object)_bits,
            CommunicationValueKind.UInt64 => (object)unchecked((ulong)_bits),
            CommunicationValueKind.Float64 => (object)BitConverter.Int64BitsToDouble(_bits),
            _ => throw new InvalidOperationException("Unknown scalar tag.")
        };
        // [AI-Note] 两个订阅者同时首次读取时，均返回先发布的对象，后续读取复用同一引用。
        // [AI-Note] Concurrent readers return the winning box and reuse it on subsequent reads.
        var prior = Interlocked.CompareExchange(ref _value, boxed, current);
        return ReferenceEquals(prior, current) ? boxed : prior;
    }
}
