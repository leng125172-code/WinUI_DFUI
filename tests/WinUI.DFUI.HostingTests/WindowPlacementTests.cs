using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class WindowPlacementTests
{
    private static DfuiWindowPlacement Fit(DfuiWindowBounds saved, params DfuiWindowBounds[] areas)
        => DfuiWindowPlacementGeometry.Clamp(new(saved, false), areas);

    [TestMethod]
    public void VisibleNormalBoundsArePreserved()
    {
        var bounds = new DfuiWindowBounds(300, 200, 1000, 700);
        Assert.AreEqual(bounds, Fit(bounds, new DfuiWindowBounds(0, 0, 1920, 1040)).NormalBounds);
    }

    [TestMethod]
    public void RemovedRightMonitorReturnsWindowToAvailableWorkArea()
    {
        var result = Fit(new DfuiWindowBounds(2300, 180, 1200, 800), new DfuiWindowBounds(0, 0, 1920, 1040));
        Assert.AreEqual(new DfuiWindowBounds(720, 180, 1200, 800), result.NormalBounds);
    }

    [TestMethod]
    public void NegativeCoordinateMonitorIsNotMistakenForOffscreen()
    {
        var bounds = new DfuiWindowBounds(-1700, 100, 900, 700);
        Assert.AreEqual(bounds, Fit(bounds, new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(-1920, 0, 1920, 1040)).NormalBounds);
    }

    [TestMethod]
    public void SpanningWindowUsesGreatestOverlapAndFitsThatMonitor()
    {
        var result = Fit(new DfuiWindowBounds(1700, 100, 1000, 700), new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(1920, 0, 1920, 1040));
        Assert.AreEqual(new DfuiWindowBounds(1920, 100, 1000, 700), result.NormalBounds);
    }

    [TestMethod]
    public void OversizedWindowShrinksToWorkArea()
    {
        Assert.AreEqual(new DfuiWindowBounds(0, 24, 1280, 696), Fit(new DfuiWindowBounds(-50, -20, 4000, 3000), new DfuiWindowBounds(0, 24, 1280, 696)).NormalBounds);
    }

    [TestMethod]
    public void MaximizedStateKeepsRecoverableNormalBounds()
    {
        var source = new DfuiWindowPlacement(new DfuiWindowBounds(5000, 100, 900, 650), true);
        var result = DfuiWindowPlacementGeometry.Clamp(source, [new DfuiWindowBounds(0, 0, 1920, 1040)]);
        Assert.IsTrue(result.IsMaximized); Assert.AreEqual(new DfuiWindowBounds(1020, 100, 900, 650), result.NormalBounds);
        Assert.AreEqual(new DfuiWindowBounds(5000, 100, 900, 650), source.NormalBounds);
    }

    [TestMethod]
    public void TaskbarExcludedWorkAreaRemainsUncovered()
    {
        Assert.AreEqual(new DfuiWindowBounds(32, 240, 800, 800), Fit(new DfuiWindowBounds(0, 400, 800, 800), new DfuiWindowBounds(32, 0, 1888, 1040)).NormalBounds);
    }

    [TestMethod]
    public void VerticallyArrangedMonitorIsSupported()
    {
        var source = new DfuiWindowBounds(150, -950, 1000, 700);
        Assert.AreEqual(source, Fit(source, new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(0, -1080, 1920, 1080)).NormalBounds);
    }

    [TestMethod]
    public void FullyDetachedWindowUsesNearestAvailableMonitor()
    {
        Assert.AreEqual(new DfuiWindowBounds(-1920, 200, 900, 650), Fit(new DfuiWindowBounds(-5000, 200, 900, 650), new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(-1920, 0, 1920, 1040)).NormalBounds);
    }

    [TestMethod]
    public void ExtremeSavedCoordinatesAndSizesDoNotOverflow()
    {
        foreach (int coordinate in new[] { int.MinValue, int.MaxValue })
            Assert.AreEqual(new DfuiWindowBounds(-1920, -1080, 1920, 1080), Fit(new(coordinate, coordinate, int.MaxValue, int.MaxValue), new DfuiWindowBounds(-1920, -1080, 1920, 1080)).NormalBounds);
    }

    [TestMethod]
    public void InvalidSavedOrMonitorSizesAreRejected()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 0, 100), new DfuiWindowBounds(0, 0, 1920, 1040)));
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 100, 100)));
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 100, 100), new DfuiWindowBounds(0, 0, 1920, 0)));
        Assert.ThrowsExactly<ArgumentNullException>(() => DfuiWindowPlacementGeometry.Clamp(null!, [new DfuiWindowBounds(0, 0, 1920, 1040)]));
    }

    [TestMethod]
    public void ExactMonitorTieUsesStableSuppliedOrder()
    {
        var first = new DfuiWindowBounds(-1000, 0, 1000, 1000);
        var second = new DfuiWindowBounds(0, 0, 1000, 1000);
        var saved = new DfuiWindowBounds(-100, 100, 200, 300);
        Assert.AreEqual(-200, Fit(saved, first, second).NormalBounds.X);
        Assert.AreEqual(0, Fit(saved, second, first).NormalBounds.X);
    }

    [TestMethod]
    public void PlacementDataRoundTripsWithoutChangingInputWorkAreas()
    {
        var source = new DfuiWindowPlacement(new DfuiWindowBounds(-1200, 100, 800, 600), true);
        var json = System.Text.Json.JsonSerializer.Serialize(source);
        var restored = System.Text.Json.JsonSerializer.Deserialize<DfuiWindowPlacement>(json);
        Assert.AreEqual(source, restored);
        DfuiWindowBounds[] areas = [new DfuiWindowBounds(-1920, 0, 1920, 1040)];
        DfuiWindowPlacementGeometry.Clamp(source, areas);
        Assert.AreEqual(new DfuiWindowBounds(-1920, 0, 1920, 1040), areas[0]);
    }
}
