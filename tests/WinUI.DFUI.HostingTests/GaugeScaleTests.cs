using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class GaugeScaleTests
{
    private static GaugeReading Read(double value, double minimum = 0, double maximum = 100, double warning = 60, double fault = 80) => GaugeScale.Read(value, minimum, maximum, warning, fault);
    [TestMethod]
    public void GaugeMissingReadingRetainsValidScaleOnly()
    { var r = Read(double.NaN); Assert.AreEqual(GaugeCondition.NoReading, r.Condition); Assert.IsTrue(r.HasScale); Assert.IsFalse(r.HasReading); }
    [TestMethod]
    public void GaugeNonfiniteRangeEndpointsAreInvalid()
    { foreach (double bound in new[] { double.NaN, double.NegativeInfinity, double.PositiveInfinity }) { Assert.AreEqual(GaugeCondition.InvalidRange, Read(1, bound, 100).Condition); Assert.AreEqual(GaugeCondition.InvalidRange, Read(1, 0, bound).Condition); } }
    [TestMethod]
    public void GaugeEqualOrReversedRangeNeverCreatesScale()
    { foreach ((double min, double max) in new[] { (1d, 1d), (2d, 1d) }) { var r = Read(1, min, max); Assert.AreEqual(GaugeCondition.InvalidRange, r.Condition); Assert.IsFalse(r.HasScale); Assert.IsFalse(r.HasReading); } }
    [TestMethod]
    public void GaugeInvalidThresholdsFailWithoutSilentlySorting()
    { foreach ((double warning, double fault) in new[] { (81d, 80d), (-1d, 80d), (60d, 101d), (double.PositiveInfinity, 80d), (60d, double.NegativeInfinity) }) { var r = Read(70, warning: warning, fault: fault); Assert.AreEqual(GaugeCondition.InvalidThresholds, r.Condition); Assert.IsFalse(r.HasScale); } }
    [TestMethod]
    public void GaugeBothThresholdsCanBeDisabled()
    { var r = Read(100, warning: double.NaN, fault: double.NaN); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(1d, r.NormalEnd); Assert.AreEqual(1d, r.WarningEnd); }
    [TestMethod]
    public void GaugeWarningOnlyLeavesNoFaultBand()
    { var r = Read(80, fault: double.NaN); Assert.AreEqual(GaugeCondition.Warning, r.Condition); Assert.AreEqual(.6, r.NormalEnd); Assert.AreEqual(1d, r.WarningEnd); }
    [TestMethod]
    public void GaugeFaultOnlyLeavesNoWarningBand()
    { var r = Read(79, warning: double.NaN); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(.8, r.NormalEnd); Assert.AreEqual(.8, r.WarningEnd); Assert.AreEqual(GaugeCondition.Fault, Read(80, warning: double.NaN).Condition); }
    [TestMethod]
    public void GaugeThresholdsAreInclusiveAtAdjacentDoubleBoundaries()
    {
        Assert.AreEqual(GaugeCondition.Normal, Read(Math.BitDecrement(60d)).Condition); Assert.AreEqual(GaugeCondition.Warning, Read(60).Condition); Assert.AreEqual(GaugeCondition.Warning, Read(Math.BitIncrement(60d)).Condition);
        Assert.AreEqual(GaugeCondition.Warning, Read(Math.BitDecrement(80d)).Condition); Assert.AreEqual(GaugeCondition.Fault, Read(80).Condition); Assert.AreEqual(GaugeCondition.Fault, Read(Math.BitIncrement(80d)).Condition);
    }
    [TestMethod]
    public void GaugeSharedThresholdPrioritizesFaultAndHasNoWarningBand()
    { var r = Read(60, warning: 60, fault: 60); Assert.AreEqual(GaugeCondition.Fault, r.Condition); Assert.AreEqual(r.NormalEnd, r.WarningEnd); }
    [TestMethod]
    public void GaugeExactEndpointsRemainAvailable()
    { Assert.IsTrue(Read(0).HasReading); Assert.AreEqual(GaugeCondition.Normal, Read(0).Condition); Assert.AreEqual(0d, Read(0).Fraction); Assert.AreEqual(GaugeCondition.Fault, Read(100).Condition); Assert.AreEqual(1d, Read(100).Fraction); }
    [TestMethod]
    public void GaugeOutOfRangeReadingClampsOnlyGeometry()
    { var low = Read(-10); var high = Read(110); Assert.AreEqual(GaugeCondition.BelowRange, low.Condition); Assert.AreEqual(GaugeCondition.AboveRange, high.Condition); Assert.AreEqual(0d, low.Fraction); Assert.AreEqual(1d, high.Fraction); Assert.IsTrue(low.HasReading && high.HasReading); }
    [TestMethod]
    public void GaugeNonfiniteReadingsNeverProduceAValueIndicator()
    { foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) { var r = Read(value); Assert.AreEqual(GaugeCondition.NoReading, r.Condition); Assert.IsFalse(r.HasReading); Assert.IsTrue(r.HasScale); } }
    [TestMethod]
    public void GaugeOverflowingSpanPreservesQuarterPositions()
    {
        double[] values = [double.MinValue, double.MinValue / 2, 0, double.MaxValue / 2, double.MaxValue];
        for (int i = 0; i < values.Length; i++) { var r = Read(values[i], double.MinValue, double.MaxValue, double.NaN, double.NaN); Assert.AreEqual(i / 4d, r.Fraction, 1e-15); Assert.IsTrue(r.HasReading); }
    }
    [TestMethod]
    public void GaugeSubnormalSpanPreservesQuarterPositions()
    { for (int i = 0; i <= 4; i++) Assert.AreEqual(i / 4d, Read(i * double.Epsilon, 0, 4 * double.Epsilon, double.NaN, double.NaN).Fraction); }
    [TestMethod]
    public void GaugeNarrowLargeSpanPreservesQuarterPositions()
    {
        double[] values = new double[5]; values[4] = double.MaxValue;
        for (int i = 3; i >= 0; i--) values[i] = Math.BitDecrement(values[i + 1]);
        for (int i = 0; i <= 4; i++) Assert.AreEqual(i / 4d, Read(values[i], values[0], values[4], double.NaN, double.NaN).Fraction);
    }
    [TestMethod]
    public void GaugeNegativeRangeAndChangedPolicyUseCurrentBounds()
    { var r = Read(-40, -50, -10, -30, -20); Assert.AreEqual(.25, r.Fraction); Assert.AreEqual(GaugeCondition.Normal, r.Condition); Assert.AreEqual(GaugeCondition.Warning, Read(-40, -50, -10, -45, -20).Condition); }
    [TestMethod]
    public void GaugeRadialEndpointsAndMidpointUseClockwiseOpenRing()
    {
        var full = GaugeScale.Arc(0, 1, 220, 220, 12)!.Value;
        Assert.IsTrue(full.StartX < 110 && full.StartY > 110 && full.EndX > 110 && full.EndY > 110 && full.Large);
        var middle = GaugeScale.Polar(.5, full.Radius, 110, 110); Assert.AreEqual(110, middle.X, 1e-12); Assert.AreEqual(110 - full.Radius, middle.Y, 1e-12);
    }
    [TestMethod]
    public void GaugeArcFlagsDistinguishShortAndLargeSegments()
    { Assert.IsFalse(GaugeScale.Arc(0, .5, 220, 220, 12)!.Value.Large); Assert.IsFalse(GaugeScale.Arc(0, 2d / 3, 220, 220, 12)!.Value.Large); Assert.IsTrue(GaugeScale.Arc(0, .75, 220, 220, 12)!.Value.Large); }
    [TestMethod]
    public void GaugeZeroWidthOrInvalidArcsAreOmitted()
    { foreach ((double from, double to) in new[] { (0d, 0d), (.8, .2), (-.1, .5), (0d, 1.1), (double.NaN, 1d), (0d, double.PositiveInfinity) }) Assert.IsNull(GaugeScale.Arc(from, to, 220, 220, 12)); Assert.IsNull(GaugeScale.Arc(0, 1, 8, 8, 12)); }
    [TestMethod]
    public void GaugeRadialGeometryRespectsNonSquareStrokeBounds()
    {
        foreach ((double width, double height) in new[] { (300d, 180d), (180d, 300d), (32d, 32d) })
        for (int i = 0; i <= 100; i++)
        { var arc = GaugeScale.Arc(0, 1, width, height, 12)!.Value; var p = GaugeScale.Polar(i / 100d, arc.Radius, width / 2, height / 2); Assert.IsTrue(p.X >= 6 && p.X <= width - 6 && p.Y >= 6 && p.Y <= height - 6); }
    }
    [TestMethod]
    public void GaugeLiquidFillGrowsFromBottomAndIndicatorUsesSameHeight()
    { foreach (double fraction in new[] { 0d, .25, .5, 1d }) { var tank = GaugeScale.Tank(fraction, 280, 220, 12)!.Value; Assert.AreEqual(tank.Height * fraction, tank.FillHeight); Assert.AreEqual(tank.Y + tank.Height * (1 - fraction), tank.IndicatorY); Assert.AreEqual(tank.FillY, tank.IndicatorY, 1e-12); Assert.IsTrue(tank.BandX + 6 <= 280); } }
    [TestMethod]
    public void GaugeTinyInvalidOrNonfiniteGeometrySafelyOmitsRendering()
    {
        foreach ((double width, double height, double thickness) in new[] { (0d, 220d, 12d), (220d, 0d, 12d), (double.NaN, 220d, 12d), (220d, double.PositiveInfinity, 12d), (220d, 220d, 0d), (220d, 220d, double.NaN) })
        { Assert.IsNull(GaugeScale.Arc(0, 1, width, height, thickness)); Assert.IsNull(GaugeScale.Tank(.5, width, height, thickness)); }
        Assert.IsNull(GaugeScale.Tank(.5, 20, 60, 12)); Assert.IsNull(GaugeScale.Tank(double.NaN, 220, 220, 12)); Assert.IsNull(GaugeScale.Tank(-.1, 220, 220, 12)); Assert.IsNull(GaugeScale.Tank(1.1, 220, 220, 12));
    }
    [TestMethod]
    public void GaugeStandardNumberFormatsHaveBoundedPrecision()
    { foreach (string format in new[] { "G", "g6", "G17", "F0", "F17", "N2", "E17", "R", "r" }) Assert.IsTrue(GaugeScale.ValidFormat(format), format); }
    [TestMethod]
    public void GaugeDangerousOrUnsupportedNumberFormatsAreRejected()
    { foreach (string? format in new[] { null, "", "G999999999", "F18", "R0", "C2", "0.##", "G-1", "F 2", "D2", "G９" }) Assert.IsFalse(GaugeScale.ValidFormat(format), format); }
}
