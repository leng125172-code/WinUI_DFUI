// ============================================================================
// 文件名称 / File Name   : App.WindowSystemChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 WindowSystemChecks.cs / Renamed from WindowSystemChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查系统设置下的窗口外观。
//                          Checks window appearance under system settings in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对窗口作用域与生命周期。
//                          Checks window scope and lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 WindowSystem 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for WindowSystem.</para>
/// </summary>
public partial class App
{
    private readonly List<object> _windowSystemIdentities = [];

    internal static IndustrialPageLayout CreateWindowSystemSurface(UIElement content)
    {
        var surface = (IndustrialPageLayout)XamlReader.Load("""<controls:IndustrialPageLayout xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:controls="using:WinUI.DFUI.Controls" Background="{ThemeResource DfCanvas}"/>""");
        surface.Content = content;
        return surface;
    }

    private async Task CaptureWindowSystem(Window window, IndustrialPageLayout surface, string label, string state, CancellationToken token)
    {
        if (!SystemAcceptance) return;
        await WaitForCondition(() => surface.IsLoaded, token);
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => surface.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            string name = label + (mode == DfuiThemeMode.Dark ? "-dark" : "-light");
            await CaptureIndustrialPresentation(surface, name, "DfCanvas");
            var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(window.AppWindow.Id, Microsoft.UI.Windowing.DisplayAreaFallback.Nearest).WorkArea;
            var position = window.AppWindow.Position; var size = window.AppWindow.Size;
            bool contained = position.X >= area.X && position.Y >= area.Y && (long)position.X + size.Width <= (long)area.X + area.Width
                && (long)position.Y + size.Height <= (long)area.Y + area.Height;
            Require(contained, name + " fixture extends outside its real monitor work area");
            _windowSystemIdentities.Add(new { Label = name, ProcessId = Environment.ProcessId,
                Hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window).ToInt64(), WindowId = window.AppWindow.Id.Value,
                Scale = surface.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast,
                State = state, SurfaceWidth = surface.ActualWidth, SurfaceHeight = surface.ActualHeight,
                Bounds = new { X = position.X, Y = position.Y, Width = size.Width, Height = size.Height },
                WorkArea = new { area.X, area.Y, area.Width, area.Height }, Contained = contained });
            WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "window-system-identities.json"), _windowSystemIdentities.ToArray());
        }
    }
}
#endif
