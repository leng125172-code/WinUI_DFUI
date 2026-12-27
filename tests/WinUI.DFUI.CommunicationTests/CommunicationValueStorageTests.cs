// ============================================================================
// 文件名称 / File Name   : CommunicationValueStorageTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-28
// 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial creation
// 功能说明 / Description : 核对点值的数值精度、载荷字节数和并发读取时的对象复用。
//                          Check numeric precision, payload lengths and object reuse across concurrent point reads.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex CLI / GPT-6
// 生成时间 / Generated   : 2026-12-28
// 核心职责 / Core Duty   : 保留标量类型与位模式，区分不可变文本和可修改的字节副本。
//                          Preserve scalar types and bit patterns and distinguish immutable text from writable byte copies.
// 关键约束 / Constraints : 只从公开接口观察合成点值，不依赖私有字段、分配次数或线程执行先后。
//                          Use public APIs on synthetic values without assumptions about fields, allocation counts or thread order.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 核对点值首次读取和重复读取时的类型、内容、逻辑字节数及对象归属。
/// <para>Verify types, contents, logical sizes and object ownership on first and repeated point reads.</para>
/// </summary>
[TestClass]
public sealed class CommunicationValueStorageTests
{
    /// <summary>
    /// 验证有符号边界、跨过符号位的无符号计数以及超出双精度整数精确范围的读数。
    /// <para>Preserve signed limits, unsigned counters across the sign bit and integers beyond exact double precision.</para>
    /// </summary>
    [TestMethod]
    public void IntegerLimitsKeepTheirFullWidthAndSignedness()
    {
        long[] signed = [long.MinValue, -(1L << 53) - 1, -1, 0, (1L << 53) + 1, long.MaxValue];
        foreach (long number in signed)
            CheckScalar(CommunicationValue.FromInt64(number), CommunicationValueKind.Int64, 8, number);

        ulong[] unsigned = [ulong.MinValue, 1, (1UL << 53) + 1, (1UL << 63) - 1, 1UL << 63, ulong.MaxValue];
        foreach (ulong number in unsigned)
            CheckScalar(CommunicationValue.FromUInt64(number), CommunicationValueKind.UInt64, 8, number);
    }

    /// <summary>
    /// 保留零的符号、正负非正规数和有限极值。无穷大与 NaN 不得作为读数进入样本。
    /// <para>Keep signed zero, subnormal values of both signs and finite extremes. Reject infinities and NaN as readings.</para>
    /// </summary>
    [TestMethod]
    public void FloatingPointRetainsEveryFiniteBitAndRejectsNonfiniteValues()
    {
        double[] finite = [0d, BitConverter.Int64BitsToDouble(long.MinValue), double.Epsilon, -double.Epsilon,
            BitConverter.Int64BitsToDouble(0x000F_FFFF_FFFF_FFFF), double.MinValue, double.MaxValue];
        foreach (double number in finite)
            CheckScalar(CommunicationValue.FromFloat64(number), CommunicationValueKind.Float64, 8, number);

        foreach (double number in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            var error = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommunicationValue.FromFloat64(number));
            Assert.AreEqual("value", error.ParamName);
        }
    }

    /// <summary>
    /// 相同读数的不同小数位数、负零和完整的九十六位有效数字都须按原表示返回。
    /// <para>Preserve different scales for equal readings, negative zero and all 96 significand bits.</para>
    /// </summary>
    [TestMethod]
    public void DecimalKeepsScaleSignAndAllThreeSignificandWords()
    {
        decimal[] values = [1m, 1.0000m, -123.4500m, new decimal(0, 0, 0, true, 28),
            new decimal(1, 0, 0, false, 28), new decimal(-1, -2, -3, true, 17), decimal.MinValue, decimal.MaxValue];
        foreach (decimal number in values)
            CheckScalar(CommunicationValue.FromDecimal(number), CommunicationValueKind.Decimal, 16, number);
    }

    /// <summary>
    /// 两种开关状态都以布尔值返回，逻辑载荷均为一字节。
    /// <para>Return both discrete states as booleans and charge one logical byte each.</para>
    /// </summary>
    [TestMethod]
    public void DiscreteStatesRemainBooleanAndCostOneByte()
    {
        CheckScalar(CommunicationValue.FromBoolean(false), CommunicationValueKind.Boolean, 1, false);
        CheckScalar(CommunicationValue.FromBoolean(true), CommunicationValueKind.Boolean, 1, true);
    }

    /// <summary>
    /// 文本按 UTF-8 字节计费，保留内嵌空字符和组合字符，拒绝不完整的代理项。
    /// <para>Count UTF-8 bytes, preserve embedded NULs and combining marks, and reject unpaired surrogates.</para>
    /// </summary>
    [TestMethod]
    public void TextUsesStrictUtf8WithoutNormalizingOrReplacingCharacters()
    {
        (string Text, int Size)[] readings = [("", 0), ("轴\0A😀", 9), ("é", 2), ("e\u0301", 3)];
        foreach (var (text, size) in readings)
        {
            var value = CommunicationValue.FromText(text);
            CheckScalar(value, CommunicationValueKind.Text, size, text);
            Assert.AreSame(text, value.ToObject());
        }
        Assert.ThrowsExactly<ArgumentNullException>(() => CommunicationValue.FromText(null!));
        foreach (string text in new[] { "\uD800", "\uDC00", "A\uD800B" })
        {
            var error = Assert.ThrowsExactly<ArgumentException>(() => CommunicationValue.FromText(text));
            Assert.AreEqual("value", error.ParamName);
            Assert.IsInstanceOfType<EncoderFallbackException>(error.InnerException);
        }
    }

    /// <summary>
    /// 只复制接收缓冲区中的有效片段，后续修改原缓冲区或任意返回副本都不能影响下一次读取。
    /// <para>Copy only the valid buffer slice. Mutating the source or a returned array must not affect subsequent reads.</para>
    /// </summary>
    [TestMethod]
    public void ByteSnapshotsOwnTheRequestedSliceAndReturnIndependentCopies()
    {
        byte[] source = [11, 0, 255, 128, 22];
        byte[] expected = [0, 255, 128];
        var value = CommunicationValue.FromBytes(source.AsSpan(1, 3));
        Array.Fill(source, (byte)42);
        CheckMetadata(value, CommunicationValueKind.Bytes, 3);
        var first = (byte[])value.ToObject();
        CollectionAssert.AreEqual(expected, first);
        var second = (byte[])value.ToObject();
        Assert.AreNotSame(first, second);
        first[0] = 5;
        CollectionAssert.AreEqual(expected, second);
        second[1] = 7;
        CollectionAssert.AreEqual(expected, (byte[])value.ToObject());
        CheckMetadata(value, CommunicationValueKind.Bytes, 3);
        var empty = CommunicationValue.FromBytes([]);
        CheckMetadata(empty, CommunicationValueKind.Bytes, 0);
        Assert.AreEqual(0, ((byte[])empty.ToObject()).Length);
    }

    /// <summary>
    /// 多个读取者同时首次访问同一个标量时，所有读取都必须取得同一装箱对象及一致的类型和载荷长度。
    /// <para>Concurrent first readers of a scalar must all observe the same boxed object, type and logical size on every access.</para>
    /// </summary>
    /// <returns>等待所有读取者退出后核对各次结果。 / Join all readers before checking every observation.</returns>
    /// <exception cref="TimeoutException">读取者未在时限内全部到达起点。 / Readers did not reach the start barrier in time.</exception>
    [TestMethod]
    public async Task ConcurrentFirstReadsShareOneObjectForEachScalar()
    {
        const int readers = 4, passes = 32;
        (CommunicationValue Value, CommunicationValueKind Kind, int Size, object Expected)[] samples =
        [
            (CommunicationValue.FromInt64(long.MinValue), CommunicationValueKind.Int64, 8, long.MinValue),
            (CommunicationValue.FromUInt64(ulong.MaxValue), CommunicationValueKind.UInt64, 8, ulong.MaxValue),
            (CommunicationValue.FromFloat64(-double.Epsilon), CommunicationValueKind.Float64, 8, -double.Epsilon),
            (CommunicationValue.FromDecimal(-12.3400m), CommunicationValueKind.Decimal, 16, -12.3400m),
            (CommunicationValue.FromBoolean(false), CommunicationValueKind.Boolean, 1, false),
            (CommunicationValue.FromBoolean(true), CommunicationValueKind.Boolean, 1, true)
        ];
        using var start = new Barrier(readers);
        // [AI-Note] 每种标量都在首次调用前同步。独立线程避免占满线程池，先收集结果再断言，防止断言中断其余读取者。
        // [AI-Note] Synchronize before each first call on dedicated threads. Record observations before asserting so no reader strands the rest.
        var jobs = Enumerable.Range(0, readers).Select(_ => Task.Factory.StartNew(() =>
        {
            var seen = new (object Box, CommunicationValueKind Kind, int Size)[samples.Length, passes];
            for (int i = 0; i < samples.Length; i++)
            {
                var value = samples[i].Value;
                if (!start.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Scalar readers did not rendezvous.");
                for (int pass = 0; pass < passes; pass++)
                    seen[i, pass] = (value.ToObject(), value.Kind, value.PayloadSizeBytes);
            }
            return seen;
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        var results = await Task.WhenAll(jobs);
        for (int i = 0; i < samples.Length; i++)
        {
            var sample = samples[i];
            var first = results[0][i, 0].Box;
            CheckContents(sample.Expected, first);
            foreach (var seen in results)
            {
                for (int pass = 0; pass < passes; pass++)
                {
                    Assert.AreSame(first, seen[i, pass].Box);
                    Assert.AreEqual(sample.Kind, seen[i, pass].Kind);
                    Assert.AreEqual(sample.Size, seen[i, pass].Size);
                }
            }
            Assert.AreSame(first, sample.Value.ToObject());
            CheckMetadata(sample.Value, sample.Kind, sample.Size);
        }
    }

    private static void CheckScalar(CommunicationValue value, CommunicationValueKind kind, int size, object expected)
    {
        CheckMetadata(value, kind, size);
        object box = value.ToObject();
        CheckContents(expected, box);
        Assert.AreSame(box, value.ToObject());
        CheckMetadata(value, kind, size);
    }

    private static void CheckMetadata(CommunicationValue value, CommunicationValueKind kind, int size)
    {
        Assert.AreEqual(kind, value.Kind);
        Assert.AreEqual(size, value.PayloadSizeBytes);
    }

    private static void CheckContents(object expected, object actual)
    {
        Assert.AreEqual(expected.GetType(), actual.GetType());
        // [AI-Note] 数值相等无法识别零的符号或十进制尾零的丢失，按公开位表示核对。
        // [AI-Note] Numeric equality hides lost zero signs and decimal trailing zeros. Compare their public bit representations.
        if (expected is double number)
            Assert.AreEqual(BitConverter.DoubleToInt64Bits(number), BitConverter.DoubleToInt64Bits((double)actual));
        else if (expected is decimal scaled)
            CollectionAssert.AreEqual(decimal.GetBits(scaled), decimal.GetBits((decimal)actual));
        else
            Assert.AreEqual(expected, actual);
    }
}
