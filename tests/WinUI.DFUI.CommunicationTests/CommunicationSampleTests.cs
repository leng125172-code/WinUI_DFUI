// ============================================================================
// 文件名称 / File Name   : CommunicationSampleTests.cs
// 项目/模块 / Module      : WinUI.DFUI.CommunicationTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 保留采样时间精度及原时区偏移 / Preserve timestamp precision and offsets
// 功能说明 / Description : 验证 CommunicationSample 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationSample.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 将 CommunicationTests 的实际输出与场景预期比对。
//                          Compare the observed CommunicationTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

/// <summary>
/// 验证 CommunicationSample 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CommunicationSample.</para>
/// </summary>
[TestClass]
public sealed class CommunicationSampleTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("PLC-甲", 1, Guid.NewGuid());

    /// <summary>
    /// 逐分钟核对合法时区范围，时间相同且偏移不同也要保留原值。
    /// <para>Check every legal minute offset, preserving both representations of the same instant.</para>
    /// </summary>
    [TestMethod]
    public void SampleRetainsAllMinuteOffsetsAndSubMillisecondPrecision()
    {
        var session = Session();
        var instant = Received.AddTicks(1234567);
        for (int minute = -840; minute <= 840; minute++)
        {
            var received = instant.ToOffset(TimeSpan.FromMinutes(minute));
            var source = instant.ToOffset(TimeSpan.FromMinutes(-minute));
            var sample = new CommunicationSample(session, "P0", 1, CommunicationQuality.Good,
                CommunicationValue.FromInt64(1), received, source);
            Assert.IsTrue(received.EqualsExact(sample.ReceivedAt));
            Assert.IsTrue(source.EqualsExact(sample.SourceTimestamp!.Value));
            Assert.IsFalse(sample.IsFreshAt(instant.AddTicks(-1), TimeSpan.MaxValue));
            Assert.IsTrue(sample.IsFreshAt(instant.AddTicks(1), TimeSpan.FromTicks(1)));
            Assert.IsFalse(sample.IsFreshAt(instant.AddTicks(2), TimeSpan.FromTicks(1)));
        }
    }

    /// <summary>
    /// 区分未提供设备时间、零刻度及最大刻度。
    /// <para>Distinguish missing device time from zero ticks and the maximum timestamp.</para>
    /// </summary>
    [TestMethod]
    public void SampleDistinguishesMissingSourceFromBothTimeLimits()
    {
        var session = Session();
        foreach (var time in new[] { DateTimeOffset.MinValue, DateTimeOffset.MaxValue })
        {
            var sample = new CommunicationSample(session, "P0", 1, CommunicationQuality.Good,
                CommunicationValue.FromBoolean(false), time, time);
            Assert.IsTrue(time.EqualsExact(sample.SourceTimestamp!.Value));
            Assert.IsTrue(time.EqualsExact(sample.ReceivedAt));
            Assert.IsTrue(sample.IsFreshAt(time, TimeSpan.FromTicks(1)));
            Assert.IsNull(new CommunicationSample(session, "P0", 1, CommunicationQuality.Good,
                CommunicationValue.FromBoolean(false), time).SourceTimestamp);
        }
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 的场景 IndependentHostsCannotAliasConnectionIdentityWithTheSameGeneration，核对触发条件和可观察结果。
    /// <para>Checks that independent Hosts Cannot Alias Connection Identity With The Same Generation.</para>
    /// </summary>
    [TestMethod]
    public void IndependentHostsCannotAliasConnectionIdentityWithTheSameGeneration()
    {
        var first = Session(); var second = Session();
        Assert.AreNotEqual(first, second);
        Assert.AreEqual(first, new CommunicationSessionId(first.DeviceId, first.Generation, first.ConnectionId));
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Session Cannot Represent An Uninitialized Connection by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void SessionCannotRepresentAnUninitializedConnection()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSessionId("PLC", 0, Guid.NewGuid()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSessionId("PLC", 1, Guid.Empty));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSessionId(" PLC", 1, Guid.NewGuid()));
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 的场景 BinarySnapshotDoesNotChangeWhenProducerOrConsumerMutatesItsArray，核对触发条件和可观察结果。
    /// <para>Checks that binary Snapshot Does Not Change When Producer Or Consumer Mutates Its Array.</para>
    /// </summary>
    [TestMethod]
    public void BinarySnapshotDoesNotChangeWhenProducerOrConsumerMutatesItsArray()
    {
        byte[] source = [1, 2, 3];
        var value = CommunicationValue.FromBytes(source);
        source[0] = 9;
        var exposed = (byte[])value.ToObject(); exposed[1] = 9;
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, (byte[])value.ToObject());
    }

    /// <summary>
    /// 检查 CommunicationSample 场景结束时 <c>sample.IsFreshAt(Received, TimeSpan.FromSeconds(1))</c> 为假。
    /// <para>Checks that Unknown Reading Remains Null Instead Of Inventing Zero. The final condition <c>sample.IsFreshAt(Received, TimeSpan.FromSeconds(1))</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void UnknownReadingRemainsNullInsteadOfInventingZero()
    {
        var sample = new CommunicationSample(Session(), "temperature", 0, CommunicationQuality.Bad, null, Received);
        Assert.IsNull(sample.Value);
        Assert.IsFalse(sample.IsFreshAt(Received, TimeSpan.FromSeconds(1)));
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Good Reading Without AValue Is Rejected by requiring ArgumentException.</para>
    /// </summary>
    [TestMethod]
    public void GoodReadingWithoutAValueIsRejected()
        => Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSample(Session(), "p", 1, CommunicationQuality.Good, null, Received));

    /// <summary>
    /// 检查 CommunicationSample 场景结束时 <c>sample.IsFreshAt(Received, TimeSpan.FromDays(1))</c> 为假。
    /// <para>Checks that Stale Reading Can Retain Its Last Value Without Becoming Fresh. The final condition <c>sample.IsFreshAt(Received, TimeSpan.FromDays(1))</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void StaleReadingCanRetainItsLastValueWithoutBecomingFresh()
    {
        var sample = new CommunicationSample(Session(), "p", 2, CommunicationQuality.Stale, CommunicationValue.FromInt64(42), Received);
        Assert.AreEqual(42L, sample.Value!.ToObject());
        Assert.IsFalse(sample.IsFreshAt(Received, TimeSpan.FromDays(1)));
    }

    /// <summary>
    /// 检查 CommunicationSample 场景结束时 <c>sample.IsFreshAt(Received.AddSeconds(-1), TimeSpan.FromSeconds(1))</c> 为假。
    /// <para>Checks that Freshness Uses Reception Time Even When Source Clock Is Ahead. The final condition <c>sample.IsFreshAt(Received.AddSeconds(-1), TimeSpan.FromSeconds(1))</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void FreshnessUsesReceptionTimeEvenWhenSourceClockIsAhead()
    {
        var sample = new CommunicationSample(Session(), "p", 1, CommunicationQuality.Good, CommunicationValue.FromBoolean(true), Received, Received.AddDays(1));
        Assert.IsTrue(sample.IsFreshAt(Received.AddSeconds(1), TimeSpan.FromSeconds(1)));
        Assert.IsFalse(sample.IsFreshAt(Received.AddSeconds(2), TimeSpan.FromSeconds(1)));
        Assert.IsFalse(sample.IsFreshAt(Received.AddSeconds(-1), TimeSpan.FromSeconds(1)));
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Invalid Sequence Quality And Expiry Cannot Masquerade As AReading by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void InvalidSequenceQualityAndExpiryCannotMasqueradeAsAReading()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSample(Session(), "p", -1, CommunicationQuality.Bad, null, Received));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSample(Session(), "p", 0, (CommunicationQuality)999, null, Received));
        var sample = new CommunicationSample(Session(), "p", 0, CommunicationQuality.Bad, null, Received);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => sample.IsFreshAt(Received, TimeSpan.Zero));
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Non Finite Numbers Are Not Good Measurement Values by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void NonFiniteNumbersAreNotGoodMeasurementValues()
    {
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommunicationValue.FromFloat64(value));
    }

    /// <summary>
    /// 在 CommunicationSample 场景下核对 <c>CommunicationValue.FromFloat64(1.25).Kind</c>，期望结果为 <c>CommunicationValueKind.Float64</c>。
    /// <para>Checks that Numeric Identity And Precision Are Preserved by comparing <c>CommunicationValue.FromFloat64(1.25).Kind</c> with <c>CommunicationValueKind.Float64</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumericIdentityAndPrecisionArePreserved()
    {
        Assert.AreEqual(ulong.MaxValue, CommunicationValue.FromUInt64(ulong.MaxValue).ToObject());
        Assert.AreEqual(long.MinValue, CommunicationValue.FromInt64(long.MinValue).ToObject());
        Assert.AreEqual(0.1234567890123456789012345678m, CommunicationValue.FromDecimal(0.1234567890123456789012345678m).ToObject());
        Assert.AreEqual(CommunicationValueKind.Float64, CommunicationValue.FromFloat64(1.25).Kind);
    }

    /// <summary>
    /// 验证 CommunicationSampleTests 拒绝不符合约束的输入，预期抛出 ArgumentNullException。
    /// <para>Checks that Null Text Does Not Become An Empty Or Numeric Value by requiring ArgumentNullException.</para>
    /// </summary>
    [TestMethod]
    public void NullTextDoesNotBecomeAnEmptyOrNumericValue()
        => Assert.ThrowsExactly<ArgumentNullException>(() => CommunicationValue.FromText(null!));

    /// <summary>
    /// 验证 CommunicationSampleTests 的场景 ContractAssemblyDoesNotLoadVendorOrDesktopFrameworkDependencies，核对触发条件和可观察结果。
    /// <para>Checks that contract Assembly Does Not Load Vendor Or Desktop Framework Dependencies.</para>
    /// </summary>
    [TestMethod]
    public void ContractAssemblyDoesNotLoadVendorOrDesktopFrameworkDependencies()
    {
        var dependencies = typeof(CommunicationSample).Assembly.GetReferencedAssemblies();
        var sharedFramework = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        Assert.IsTrue(dependencies.All(name => File.Exists(Path.Combine(sharedFramework, name.Name + ".dll"))),
            string.Join(", ", dependencies.Select(name => name.Name)));
        Assert.IsFalse(dependencies.Any(name => name.Name!.Contains("Windows") || name.Name.Contains("Hsl")));
    }
}
