// ============================================================================
// 文件名称 / File Name   : App.PlacementChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 PlacementChecks.cs / Renamed from PlacementChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查窗口位置和边界。
//                          Checks window placement and bounds in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using Windows.Graphics;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 在 PlacementChecks 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within PlacementChecks.</para>
/// </summary>
public partial class App
{
    private async Task LaunchPlacements(string report)
    {
#if SMOKE_CONTROLS
        _lifecycle.InitializeResources(this);
#endif
        var config = _lifecycle.GetRequiredService<IDfuiConfigStore>();
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        await config.UpdateAsync(settings => settings.CustomSections["Dfui.WindowPlacement"] = JsonSerializer.SerializeToElement(new
        {
            version = 1,
            windows = new Dictionary<string, DfuiWindowPlacement>
            {
                ["main"] = new(new(50000, 60000, 900, 650), false),
                ["tool-a"] = new(new(-50000, -60000, 520, 360), false)
            }
        }, json));
        await _lifecycle.LaunchWindowAsync<PlacementProbeWindow>(onWindowStarted: async (primary, token) =>
        {
            var checks = new List<string>();
            var manager = _lifecycle.WindowManager;
            try
            {
                var displays = DisplayArea.FindAll();
                var areas = new RectInt32[displays.Count];
                for (int i = 0; i < displays.Count; i++) areas[i] = displays[i].WorkArea;
                await WaitForCondition(() => primary.FirstActivationBounds is not null && primary.Status.IsLoaded, token);
                bool Visible(DfuiWindowBounds b) => areas.Any(a => b.X >= a.X && b.Y >= a.Y
                    && (long)b.X + b.Width <= (long)a.X + a.Width && (long)b.Y + b.Height <= (long)a.Y + a.Height);
                Require(primary.FirstActivationBounds is { } first && Visible(first), "The primary window was activated before offscreen recovery.");
                checks.Add("async primary launch restores an offscreen record into an actual monitor work area before activation");
                var child = manager.OpenSecondary<PlacementChildWindow>("tool-a");
                Require(Visible(Bounds(child)), "The keyed secondary window was not recovered.");
                Require(ReferenceEquals(child, manager.OpenSecondary<PlacementChildWindow>("tool-a")), "The same key created duplicate windows.");
                bool primaryRejected = false, wrongTypeRejected = false;
                try { manager.OpenSecondary<PlacementProbeWindow>("main"); } catch (InvalidOperationException) { primaryRejected = true; }
                try { manager.OpenSecondary<PlacementProbeWindow>("tool-a"); } catch (InvalidOperationException) { wrongTypeRejected = true; }
                Require(primaryRejected && wrongTypeRejected, "A persistent key was assigned to the primary or an incompatible type.");
                checks.Add("keyed secondary windows reactivate one instance and reject reserved or incompatible identities");

                var area = areas[0];
                var expected = new DfuiWindowBounds(area.X + 40, area.Y + 50, Math.Min(520, area.Width - 40), Math.Min(360, area.Height - 50));
                child.AppWindow.MoveAndResize(Rect(expected));
                await WaitForCondition(() => Bounds(child) == expected, token);
                var presenter = (OverlappedPresenter)child.AppWindow.Presenter;
                presenter.Maximize();
                await WaitForCondition(() => presenter.State == OverlappedPresenterState.Maximized, token);
                await manager.SavePlacementsAsync(token);
                var saved = Saved("tool-a");
                Require(saved.IsMaximized && saved.NormalBounds == expected, "Maximization overwrote the normal restore rectangle.");
                presenter.Minimize();
                await WaitForCondition(() => presenter.State == OverlappedPresenterState.Minimized, token);
                await manager.SavePlacementsAsync(token);
                Require(Saved("tool-a") == saved, "Minimization replaced the normal bounds or maximized flag.");
                checks.Add("native maximize then minimize retains the previous normal bounds and maximized restore flag");
                child.Close();
                await WaitForCondition(() => !manager.Windows.Contains(child), token);
                var reopened = manager.OpenSecondary<PlacementChildWindow>("tool-a");
                Require(!ReferenceEquals(child, reopened), "A closed keyed window remained registered.");
                var reopenedPresenter = (OverlappedPresenter)reopened.AppWindow.Presenter;
                await WaitForCondition(() => reopenedPresenter.State == OverlappedPresenterState.Maximized, token);
                reopenedPresenter.Restore();
                await WaitForCondition(() => Bounds(reopened) == expected, token);
                checks.Add("closed keyed windows unregister and reopen with saved maximization and normal restore geometry");

                var other = manager.OpenSecondary<PlacementChildWindow>("tool-b");
                var otherBounds = expected with { X = area.X + 90, Y = area.Y + 100 };
                otherBounds = DfuiWindowPlacementGeometry.Clamp(new(otherBounds, false),
                    areas.Select(a => new DfuiWindowBounds(a.X, a.Y, a.Width, a.Height)).ToArray()).NormalBounds;
                other.AppWindow.MoveAndResize(Rect(otherBounds));
                await WaitForCondition(() => Bounds(other) == otherBounds, token);
                await manager.SavePlacementsAsync(token);
                Require(Saved("tool-a").NormalBounds == expected && Saved("tool-b").NormalBounds == otherBounds,
                    "Multiple keyed windows overwrote each other's saved data.");
                checks.Add("two real keyed windows persist independently through the existing JSON configuration store");
#if SMOKE_CONTROLS
                await CaptureWindowSystem(reopened, reopened.SystemSurface!, "placement-tool-a", "key=tool-a", token);
                await CaptureWindowSystem(other, other.SystemSurface!, "placement-tool-b", "key=tool-b", token);
#endif
                var initialMax = new PlacementChildWindow();
                initialMax.AppWindow.MoveAndResize(Rect(expected));
                ((OverlappedPresenter)initialMax.AppWindow.Presenter).Maximize();
                await WaitForCondition(() => ((OverlappedPresenter)initialMax.AppWindow.Presenter).State == OverlappedPresenterState.Maximized, token);
                manager.OpenSecondary(initialMax, "initial-max");
                await manager.SavePlacementsAsync(token);
                Require(Saved("initial-max").IsMaximized && Saved("initial-max").NormalBounds == expected,
                    "Attaching an already maximized window persisted the maximized outer rectangle as normal bounds.");
                initialMax.Close();
                checks.Add("an already maximized window without prior saved data preserves its actual native restore rectangle");
                reopened.Close(); other.Close();
                await WaitForCondition(() => manager.Windows.Count == 1, token);
                var final = DfuiWindowPlacementGeometry.Clamp(new(new(area.X + 100, area.Y + 80, 850, 620), false),
                    areas.Select(a => new DfuiWindowBounds(a.X, a.Y, a.Width, a.Height)).ToArray()).NormalBounds;
                primary.AppWindow.MoveAndResize(Rect(final));
                await WaitForCondition(() => Bounds(primary) == final, token);
                // No explicit flush here: the external driver closes this primary window.
                // Its final JSON record is read back after normal process shutdown.
                primary.Status.Text = "PLACEMENT PASSED";
#if SMOKE_CONTROLS
                await CaptureWindowSystem(primary, primary.SystemSurface!, "placement-primary", "key=main", token);
#endif
                WriteReport(report, new { Result = "PASS", Checks = checks, ExpectedFinalPrimary = final,
                    ExpectedToolA = expected, ExpectedToolB = otherBounds, ConfigPath = config.FilePath,
                    RasterizationScale = primary.Status.XamlRoot.RasterizationScale, SystemHighContrast = new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast });
            }
            catch (Exception error)
            {
                primary.Status.Text = "PLACEMENT FAILED";
                WriteReport(report, new { Result = "FAIL", Checks = checks, Error = error.ToString() });
            }
            DfuiWindowPlacement Saved(string key) => config.Current.CustomSections["Dfui.WindowPlacement"].GetProperty("windows").GetProperty(key).Deserialize<DfuiWindowPlacement>(json)!;
        });
    }

    private static DfuiWindowBounds Bounds(Window window) => new(window.AppWindow.Position.X, window.AppWindow.Position.Y, window.AppWindow.Size.Width, window.AppWindow.Size.Height);
    private static RectInt32 Rect(DfuiWindowBounds b) => new(b.X, b.Y, b.Width, b.Height);
}
