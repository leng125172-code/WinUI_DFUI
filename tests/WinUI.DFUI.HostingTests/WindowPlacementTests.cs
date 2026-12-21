// ============================================================================
// 文件名称 / File Name   : WindowPlacementTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WindowPlacement 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WindowPlacement.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对窗口位置恢复。
//                          Checks window placement restoration using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 WindowPlacement 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for WindowPlacement.</para>
/// </summary>
[TestClass]
public sealed class WindowPlacementTests
{
    private static DfuiWindowPlacement Fit(DfuiWindowBounds saved, params DfuiWindowBounds[] areas)
        => DfuiWindowPlacementGeometry.Clamp(new(saved, false), areas);

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 VisibleNormalBoundsArePreserved，核对触发条件和可观察结果。
    /// <para>Checks that visible Normal Bounds Are Preserved.</para>
    /// </summary>
    [TestMethod]
    public void VisibleNormalBoundsArePreserved()
    {
        var bounds = new DfuiWindowBounds(300, 200, 1000, 700);
        Assert.AreEqual(bounds, Fit(bounds, new DfuiWindowBounds(0, 0, 1920, 1040)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 RemovedRightMonitorReturnsWindowToAvailableWorkArea，核对触发条件和可观察结果。
    /// <para>Checks that removed Right Monitor Returns Window To Available Work Area.</para>
    /// </summary>
    [TestMethod]
    public void RemovedRightMonitorReturnsWindowToAvailableWorkArea()
    {
        var result = Fit(new DfuiWindowBounds(2300, 180, 1200, 800), new DfuiWindowBounds(0, 0, 1920, 1040));
        Assert.AreEqual(new DfuiWindowBounds(720, 180, 1200, 800), result.NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 NegativeCoordinateMonitorIsNotMistakenForOffscreen，核对触发条件和可观察结果。
    /// <para>Checks that negative Coordinate Monitor Is Not Mistaken For Offscreen.</para>
    /// </summary>
    [TestMethod]
    public void NegativeCoordinateMonitorIsNotMistakenForOffscreen()
    {
        var bounds = new DfuiWindowBounds(-1700, 100, 900, 700);
        Assert.AreEqual(bounds, Fit(bounds, new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(-1920, 0, 1920, 1040)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 SpanningWindowUsesGreatestOverlapAndFitsThatMonitor，核对触发条件和可观察结果。
    /// <para>Checks that spanning Window Uses Greatest Overlap And Fits That Monitor.</para>
    /// </summary>
    [TestMethod]
    public void SpanningWindowUsesGreatestOverlapAndFitsThatMonitor()
    {
        var result = Fit(new DfuiWindowBounds(1700, 100, 1000, 700), new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(1920, 0, 1920, 1040));
        Assert.AreEqual(new DfuiWindowBounds(1920, 100, 1000, 700), result.NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 OversizedWindowShrinksToWorkArea，核对触发条件和可观察结果。
    /// <para>Checks that oversized Window Shrinks To Work Area.</para>
    /// </summary>
    [TestMethod]
    public void OversizedWindowShrinksToWorkArea()
    {
        Assert.AreEqual(new DfuiWindowBounds(0, 24, 1280, 696), Fit(new DfuiWindowBounds(-50, -20, 4000, 3000), new DfuiWindowBounds(0, 24, 1280, 696)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 MaximizedStateKeepsRecoverableNormalBounds，核对触发条件和可观察结果。
    /// <para>Checks that maximized State Keeps Recoverable Normal Bounds.</para>
    /// </summary>
    [TestMethod]
    public void MaximizedStateKeepsRecoverableNormalBounds()
    {
        var source = new DfuiWindowPlacement(new DfuiWindowBounds(5000, 100, 900, 650), true);
        var result = DfuiWindowPlacementGeometry.Clamp(source, [new DfuiWindowBounds(0, 0, 1920, 1040)]);
        Assert.IsTrue(result.IsMaximized); Assert.AreEqual(new DfuiWindowBounds(1020, 100, 900, 650), result.NormalBounds);
        Assert.AreEqual(new DfuiWindowBounds(5000, 100, 900, 650), source.NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 TaskbarExcludedWorkAreaRemainsUncovered，核对触发条件和可观察结果。
    /// <para>Checks that taskbar Excluded Work Area Remains Uncovered.</para>
    /// </summary>
    [TestMethod]
    public void TaskbarExcludedWorkAreaRemainsUncovered()
    {
        Assert.AreEqual(new DfuiWindowBounds(32, 240, 800, 800), Fit(new DfuiWindowBounds(0, 400, 800, 800), new DfuiWindowBounds(32, 0, 1888, 1040)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 VerticallyArrangedMonitorIsSupported，核对触发条件和可观察结果。
    /// <para>Checks that vertically Arranged Monitor Is Supported.</para>
    /// </summary>
    [TestMethod]
    public void VerticallyArrangedMonitorIsSupported()
    {
        var source = new DfuiWindowBounds(150, -950, 1000, 700);
        Assert.AreEqual(source, Fit(source, new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(0, -1080, 1920, 1080)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 FullyDetachedWindowUsesNearestAvailableMonitor，核对触发条件和可观察结果。
    /// <para>Checks that fully Detached Window Uses Nearest Available Monitor.</para>
    /// </summary>
    [TestMethod]
    public void FullyDetachedWindowUsesNearestAvailableMonitor()
    {
        Assert.AreEqual(new DfuiWindowBounds(-1920, 200, 900, 650), Fit(new DfuiWindowBounds(-5000, 200, 900, 650), new DfuiWindowBounds(0, 0, 1920, 1040), new DfuiWindowBounds(-1920, 0, 1920, 1040)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 ExtremeSavedCoordinatesAndSizesDoNotOverflow，核对触发条件和可观察结果。
    /// <para>Checks that extreme Saved Coordinates And Sizes Do Not Overflow.</para>
    /// </summary>
    [TestMethod]
    public void ExtremeSavedCoordinatesAndSizesDoNotOverflow()
    {
        foreach (int coordinate in new[] { int.MinValue, int.MaxValue })
            Assert.AreEqual(new DfuiWindowBounds(-1920, -1080, 1920, 1080), Fit(new(coordinate, coordinate, int.MaxValue, int.MaxValue), new DfuiWindowBounds(-1920, -1080, 1920, 1080)).NormalBounds);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 拒绝不符合约束的输入，预期抛出 ArgumentNullException。
    /// <para>Checks that Invalid Saved Or Monitor Sizes Are Rejected by requiring ArgumentNullException.</para>
    /// </summary>
    [TestMethod]
    public void InvalidSavedOrMonitorSizesAreRejected()
    {
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 0, 100), new DfuiWindowBounds(0, 0, 1920, 1040)));
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 100, 100)));
        Assert.ThrowsExactly<ArgumentException>(() => Fit(new DfuiWindowBounds(0, 0, 100, 100), new DfuiWindowBounds(0, 0, 1920, 0)));
        Assert.ThrowsExactly<ArgumentNullException>(() => DfuiWindowPlacementGeometry.Clamp(null!, [new DfuiWindowBounds(0, 0, 1920, 1040)]));
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 ExactMonitorTieUsesStableSuppliedOrder，核对触发条件和可观察结果。
    /// <para>Checks that exact Monitor Tie Uses Stable Supplied Order.</para>
    /// </summary>
    [TestMethod]
    public void ExactMonitorTieUsesStableSuppliedOrder()
    {
        var first = new DfuiWindowBounds(-1000, 0, 1000, 1000);
        var second = new DfuiWindowBounds(0, 0, 1000, 1000);
        var saved = new DfuiWindowBounds(-100, 100, 200, 300);
        Assert.AreEqual(-200, Fit(saved, first, second).NormalBounds.X);
        Assert.AreEqual(0, Fit(saved, second, first).NormalBounds.X);
    }

    /// <summary>
    /// 验证 WindowPlacementTests 的场景 PlacementDataRoundTripsWithoutChangingInputWorkAreas，核对触发条件和可观察结果。
    /// <para>Checks that placement Data Round Trips Without Changing Input Work Areas.</para>
    /// </summary>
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
