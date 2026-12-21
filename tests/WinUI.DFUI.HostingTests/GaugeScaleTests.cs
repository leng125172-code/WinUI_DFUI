// ============================================================================
// 文件名称 / File Name   : GaugeScaleTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GaugeScale 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GaugeScale.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对仪表量程与刻度。
//                          Checks gauge ranges and ticks using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 GaugeScale 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GaugeScale.</para>
/// </summary>
[TestClass]
public sealed class GaugeScaleTests
{
    private static GaugeReading Read(double value, double minimum = 0, double maximum = 100, double warning = 60, double fault = 80) => GaugeScale.Read(value, minimum, maximum, warning, fault);
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>r.HasReading</c> 为假。
    /// <para>Checks that Gauge Missing Reading Retains Valid Scale Only. The final condition <c>r.HasReading</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void GaugeMissingReadingRetainsValidScaleOnly()
    { var r = Read(double.NaN); Assert.AreEqual(GaugeCondition.NoReading, r.Condition); Assert.IsTrue(r.HasScale); Assert.IsFalse(r.HasReading); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeNonfiniteRangeEndpointsAreInvalid，核对触发条件和可观察结果。
    /// <para>Checks that gauge Nonfinite Range Endpoints Are Invalid.</para>
    /// </summary>
    [TestMethod]
    public void GaugeNonfiniteRangeEndpointsAreInvalid()
    { foreach (double bound in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity }) { Assert.AreEqual(GaugeCondition.InvalidRange, Read(1, bound, 100).Condition); Assert.AreEqual(GaugeCondition.InvalidRange, Read(1, 0, bound).Condition); } }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>r.HasReading</c> 为假。
    /// <para>Checks that Gauge Equal Or Reversed Range Never Creates Scale. The final condition <c>r.HasReading</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void GaugeEqualOrReversedRangeNeverCreatesScale()
    { foreach ((double min, double max) in new[] { (1d, 1d), (2d, 1d) }) { var r = Read(1, min, max); Assert.AreEqual(GaugeCondition.InvalidRange, r.Condition); Assert.IsFalse(r.HasScale); Assert.IsFalse(r.HasReading); } }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>r.HasScale</c> 为假。
    /// <para>Checks that Gauge Invalid Thresholds Fail Without Silently Sorting. The final condition <c>r.HasScale</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void GaugeInvalidThresholdsFailWithoutSilentlySorting()
    { foreach ((double warning, double fault) in new[] { (81d, 80d), (-1d, 80d), (60d, 101d), (double.PositiveInfinity, 80d), (60d, double.NegativeInfinity) }) { var r = Read(70, warning: warning, fault: fault); Assert.AreEqual(GaugeCondition.InvalidThresholds, r.Condition); Assert.IsFalse(r.HasScale); } }
    /// <summary>
    /// 在 GaugeScale 场景下核对 <c>r.WarningEnd</c>，期望结果为 <c>1d</c>。
    /// <para>Checks that Gauge Both Thresholds Can Be Disabled by comparing <c>r.WarningEnd</c> with <c>1d</c>.</para>
    /// </summary>
    [TestMethod]
    public void GaugeBothThresholdsCanBeDisabled()
    { var r = Read(100, warning: double.NaN, fault: double.NaN); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(1d, r.NormalEnd); Assert.AreEqual(1d, r.WarningEnd); }
    /// <summary>
    /// 在 GaugeScale 场景下核对 <c>r.WarningEnd</c>，期望结果为 <c>1d</c>。
    /// <para>Checks that Gauge Warning Only Leaves No Fault Band by comparing <c>r.WarningEnd</c> with <c>1d</c>.</para>
    /// </summary>
    [TestMethod]
    public void GaugeWarningOnlyLeavesNoFaultBand()
    { var r = Read(80, fault: double.NaN); Assert.AreEqual(GaugeCondition.Warning, r.Condition); Assert.AreEqual(.6, r.NormalEnd); Assert.AreEqual(1d, r.WarningEnd); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeFaultOnlyLeavesNoWarningBand，核对触发条件和可观察结果。
    /// <para>Checks that gauge Fault Only Leaves No Warning Band.</para>
    /// </summary>
    [TestMethod]
    public void GaugeFaultOnlyLeavesNoWarningBand()
    { var r = Read(79, warning: double.NaN); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(.8, r.NormalEnd); Assert.AreEqual(.8, r.WarningEnd); Assert.AreEqual(GaugeCondition.Fault, Read(80, warning: double.NaN).Condition); }
    /// <summary>
    /// 在 GaugeScale 场景下核对 <c>Read(Math.BitIncrement(80d)).Condition</c>，期望结果为 <c>GaugeCondition.Fault</c>。
    /// <para>Checks that Gauge Thresholds Are Inclusive At Adjacent Double Boundaries by comparing <c>Read(Math.BitIncrement(80d)).Condition</c> with <c>GaugeCondition.Fault</c>.</para>
    /// </summary>
    [TestMethod]
    public void GaugeThresholdsAreInclusiveAtAdjacentDoubleBoundaries()
    {
        Assert.AreEqual(GaugeCondition.Normal, Read(Math.BitDecrement(60d)).Condition); Assert.AreEqual(GaugeCondition.Warning, Read(60).Condition); Assert.AreEqual(GaugeCondition.Warning, Read(Math.BitIncrement(60d)).Condition);
        Assert.AreEqual(GaugeCondition.Warning, Read(Math.BitDecrement(80d)).Condition); Assert.AreEqual(GaugeCondition.Fault, Read(80).Condition); Assert.AreEqual(GaugeCondition.Fault, Read(Math.BitIncrement(80d)).Condition);
    }
    /// <summary>
    /// 在 GaugeScale 场景下核对 <c>r.WarningEnd</c>，期望结果为 <c>r.NormalEnd</c>。
    /// <para>Checks that Gauge Shared Threshold Prioritizes Fault And Has No Warning Band by comparing <c>r.WarningEnd</c> with <c>r.NormalEnd</c>.</para>
    /// </summary>
    [TestMethod]
    public void GaugeSharedThresholdPrioritizesFaultAndHasNoWarningBand()
    { var r = Read(60, warning: 60, fault: 60); Assert.AreEqual(GaugeCondition.Fault, r.Condition); Assert.AreEqual(r.NormalEnd, r.WarningEnd); }
    /// <summary>
    /// 在 GaugeScale 场景下核对 <c>Read(100).Fraction</c>，期望结果为 <c>1d</c>。
    /// <para>Checks that Gauge Exact Endpoints Remain Available by comparing <c>Read(100).Fraction</c> with <c>1d</c>.</para>
    /// </summary>
    [TestMethod]
    public void GaugeExactEndpointsRemainAvailable()
    { Assert.IsTrue(Read(0).HasReading); Assert.AreEqual(GaugeCondition.Normal, Read(0).Condition); Assert.AreEqual(0d, Read(0).Fraction); Assert.AreEqual(GaugeCondition.Fault, Read(100).Condition); Assert.AreEqual(1d, Read(100).Fraction); }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>low.HasReading &amp;&amp; high.HasReading</c> 为真。
    /// <para>Checks that Gauge Out Of Range Reading Clamps Only Geometry. The final condition <c>low.HasReading &amp;&amp; high.HasReading</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void GaugeOutOfRangeReadingClampsOnlyGeometry()
    { var low = Read(-10); var high = Read(110); Assert.AreEqual(GaugeCondition.BelowRange, low.Condition); Assert.AreEqual(GaugeCondition.AboveRange, high.Condition); Assert.AreEqual(0d, low.Fraction); Assert.AreEqual(1d, high.Fraction); Assert.IsTrue(low.HasReading && high.HasReading); }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>r.HasScale</c> 为真。
    /// <para>Checks that Gauge Nonfinite Readings Never Produce AValue Indicator. The final condition <c>r.HasScale</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void GaugeNonfiniteReadingsNeverProduceAValueIndicator()
    { foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) { var r = Read(value); Assert.AreEqual(GaugeCondition.NoReading, r.Condition); Assert.IsFalse(r.HasReading); Assert.IsTrue(r.HasScale); } }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>r.HasReading</c> 为真。
    /// <para>Checks that Gauge Overflowing Span Preserves Quarter Positions. The final condition <c>r.HasReading</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void GaugeOverflowingSpanPreservesQuarterPositions()
    {
        double[] values = [double.MinValue, double.MinValue / 2, 0, double.MaxValue / 2, double.MaxValue];
        for (int i = 0; i < values.Length; i++) { var r = Read(values[i], double.MinValue, double.MaxValue, double.NaN, double.NaN); Assert.AreEqual(i / 4d, r.Fraction, 1e-15); Assert.IsTrue(r.HasReading); }
    }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeSubnormalSpanPreservesQuarterPositions，核对触发条件和可观察结果。
    /// <para>Checks that gauge Subnormal Span Preserves Quarter Positions.</para>
    /// </summary>
    [TestMethod]
    public void GaugeSubnormalSpanPreservesQuarterPositions()
    { for (int i = 0; i <= 4; i++) Assert.AreEqual(i / 4d, Read(i * double.Epsilon, 0, 4 * double.Epsilon, double.NaN, double.NaN).Fraction); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeNarrowLargeSpanPreservesQuarterPositions，核对触发条件和可观察结果。
    /// <para>Checks that gauge Narrow Large Span Preserves Quarter Positions.</para>
    /// </summary>
    [TestMethod]
    public void GaugeNarrowLargeSpanPreservesQuarterPositions()
    {
        double[] values = new double[5]; values[4] = double.MaxValue;
        for (int i = 3; i >= 0; i--) values[i] = Math.BitDecrement(values[i + 1]);
        for (int i = 0; i <= 4; i++) Assert.AreEqual(i / 4d, Read(values[i], values[0], values[4], double.NaN, double.NaN).Fraction);
    }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeNegativeRangeAndChangedPolicyUseCurrentBounds，核对触发条件和可观察结果。
    /// <para>Checks that gauge Negative Range And Changed Policy Use Current Bounds.</para>
    /// </summary>
    [TestMethod]
    public void GaugeNegativeRangeAndChangedPolicyUseCurrentBounds()
    { var r = Read(-40, -50, -10, -30, -20); Assert.AreEqual(.25, r.Fraction); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(GaugeCondition.Warning, Read(-40, -50, -10, -45, -20).Condition); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeRadialEndpointsAndMidpointUseClockwiseOpenRing，核对触发条件和可观察结果。
    /// <para>Checks that gauge Radial Endpoints And Midpoint Use Clockwise Open Ring.</para>
    /// </summary>
    [TestMethod]
    public void GaugeRadialEndpointsAndMidpointUseClockwiseOpenRing()
    {
        var full = GaugeScale.Arc(0, 1, 220, 220, 12)!.Value;
        Assert.IsTrue(full.StartX < 110 && full.StartY > 110 && full.EndX > 110 && full.EndY > 110 && full.Large);
        var middle = GaugeScale.Polar(.5, full.Radius, 110, 110); Assert.AreEqual(110, middle.X, 1e-12); Assert.AreEqual(110 - full.Radius, middle.Y, 1e-12);
    }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>GaugeScale.Arc(0, .75, 220, 220, 12)!.Value.Large</c> 为真。
    /// <para>Checks that Gauge Arc Flags Distinguish Short And Large Segments. The final condition <c>GaugeScale.Arc(0, .75, 220, 220, 12)!.Value.Large</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void GaugeArcFlagsDistinguishShortAndLargeSegments()
    { Assert.IsFalse(GaugeScale.Arc(0, .5, 220, 220, 12)!.Value.Large); Assert.IsFalse(GaugeScale.Arc(0, 2d / 3, 220, 220, 12)!.Value.Large); Assert.IsTrue(GaugeScale.Arc(0, .75, 220, 220, 12)!.Value.Large); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeZeroWidthOrInvalidArcsAreOmitted，核对触发条件和可观察结果。
    /// <para>Checks that gauge Zero Width Or Invalid Arcs Are Omitted.</para>
    /// </summary>
    [TestMethod]
    public void GaugeZeroWidthOrInvalidArcsAreOmitted()
    { foreach ((double from, double to) in new[] { (0d, 0d), (.8, .2), (-.1, .5), (0d, 1.1), (double.NaN, 1d), (0d, double.PositiveInfinity) }) Assert.IsNull(GaugeScale.Arc(from, to, 220, 220, 12)); Assert.IsNull(GaugeScale.Arc(0, 1, 8, 8, 12)); }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeRadialGeometryRespectsNonSquareStrokeBounds，核对触发条件和可观察结果。
    /// <para>Checks that gauge Radial Geometry Respects Non Square Stroke Bounds.</para>
    /// </summary>
    [TestMethod]
    public void GaugeRadialGeometryRespectsNonSquareStrokeBounds()
    {
        foreach ((double width, double height) in new[] { (300d, 180d), (180d, 300d), (32d, 32d) })
        for (int i = 0; i <= 100; i++)
        { var arc = GaugeScale.Arc(0, 1, width, height, 12)!.Value; var p = GaugeScale.Polar(i / 100d, arc.Radius, width / 2, height / 2); Assert.IsTrue(p.X >= 6 && p.X <= width - 6 && p.Y >= 6 && p.Y <= height - 6); }
    }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeLiquidFillGrowsFromBottomAndIndicatorUsesSameHeight，核对触发条件和可观察结果。
    /// <para>Checks that gauge Liquid Fill Grows From Bottom And Indicator Uses Same Height.</para>
    /// </summary>
    [TestMethod]
    public void GaugeLiquidFillGrowsFromBottomAndIndicatorUsesSameHeight()
    { foreach (double fraction in new[] { 0d, .25, .5, 1d }) { var tank = GaugeScale.Tank(fraction, 280, 220, 12)!.Value; Assert.AreEqual(tank.Height * fraction, tank.FillHeight); Assert.AreEqual(tank.Y + tank.Height * (1 - fraction), tank.IndicatorY); Assert.AreEqual(tank.FillY, tank.IndicatorY, 1e-12); Assert.IsTrue(tank.BandX + 6 <= 280); } }
    /// <summary>
    /// 验证 GaugeScaleTests 的场景 GaugeTinyInvalidOrNonfiniteGeometrySafelyOmitsRendering，核对触发条件和可观察结果。
    /// <para>Checks that gauge Tiny Invalid Or Nonfinite Geometry Safely Omits Rendering.</para>
    /// </summary>
    [TestMethod]
    public void GaugeTinyInvalidOrNonfiniteGeometrySafelyOmitsRendering()
    {
        foreach ((double width, double height, double thickness) in new[] { (0d, 220d, 12d), (220d, 0d, 12d), (double.NaN, 220d, 12d), (220d, double.PositiveInfinity, 12d), (220d, 220d, 0d), (220d, 220d, double.NaN) })
        { Assert.IsNull(GaugeScale.Arc(0, 1, width, height, thickness)); Assert.IsNull(GaugeScale.Tank(.5, width, height, thickness)); }
        Assert.IsNull(GaugeScale.Tank(.5, 20, 60, 12)); Assert.IsNull(GaugeScale.Tank(double.NaN, 220, 220, 12)); Assert.IsNull(GaugeScale.Tank(-.1, 220, 220, 12)); Assert.IsNull(GaugeScale.Tank(1.1, 220, 220, 12));
    }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>GaugeScale.ValidFormat(format), format</c> 为真。
    /// <para>Checks that Gauge Standard Number Formats Have Bounded Precision. The final condition <c>GaugeScale.ValidFormat(format), format</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void GaugeStandardNumberFormatsHaveBoundedPrecision()
    { foreach (string format in new[] { "G", "g6", "G17", "F0", "F17", "N2", "E17", "R", "r" }) Assert.IsTrue(GaugeScale.ValidFormat(format), format); }
    /// <summary>
    /// 检查 GaugeScale 场景结束时 <c>GaugeScale.ValidFormat(format), format</c> 为假。
    /// <para>Checks that Gauge Dangerous Or Unsupported Number Formats Are Rejected. The final condition <c>GaugeScale.ValidFormat(format), format</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void GaugeDangerousOrUnsupportedNumberFormatsAreRejected()
    { foreach (string? format in new[] { null, "", "G999999999", "F18", "R0", "C2", "0.##", "G-1", "F 2", "D2", "G９" }) Assert.IsFalse(GaugeScale.ValidFormat(format), format); }
}
