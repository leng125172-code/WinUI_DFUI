#if SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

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
