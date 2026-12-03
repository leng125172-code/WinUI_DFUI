#if SMOKE_DIAGNOSTICS && SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    private IndustrialStateView? _diagnosticsSystemView;
    private bool _diagnosticsBusyCaptured;
    private int _diagnosticsSystemOperation;
    private readonly List<object> _diagnosticsSystemExports = [];

    private async Task PrepareDiagnosticsSystemSurface(StackPanel root, CancellationToken token)
    {
        if (!SystemAcceptance) return;
        // Keep the interaction viewport finite; reuse the existing feedback template.
        root.Children.Clear(); root.MaxWidth = 900;
        _diagnosticsSystemView = new() { Title = "Diagnostics ready", Description = "Choose a support ZIP path or cancel the export.", MinHeight = 140 };
        AutomationProperties.SetAutomationId(_diagnosticsSystemView, "DiagnosticsSystemState");
        root.Children.Add(_diagnosticsSystemView);
        await WaitForCondition(() => _diagnosticsSystemView.IsLoaded, token);
        await CaptureDiagnosticsState("diagnostics-ready", token);
    }

    private async Task CaptureDiagnosticsState(string label, CancellationToken token)
    {
        var view = _diagnosticsSystemView ?? throw new InvalidOperationException("Diagnostics presentation fixture was not mounted.");
        foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
        {
            _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
            await WaitForCondition(() => view.ActualTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
            await CaptureIndustrialPresentation(view, label + (mode == DfuiThemeMode.Dark ? "-dark" : "-light"));
        }
    }

    private async Task CaptureDiagnosticsBusy(StackPanel root, NativeDiagnosticsProbe probe, CancellationToken token)
    {
        ContentDialog? Current() => OwnPopupElements(root).OfType<ContentDialog>()
            .FirstOrDefault(dialog => dialog.IsLoaded && AutomationProperties.GetAutomationId(dialog) == "Dfui.BusyDialog");
        await WaitForCondition(() => Current() is not null, token);
        await probe.Entered.WaitAsync(TimeSpan.FromSeconds(8), token);
        var dialog = Current()!;
        if (!_diagnosticsBusyCaptured)
        {
            foreach (var mode in new[] { DfuiThemeMode.Dark, DfuiThemeMode.Light })
            {
                _lifecycle.GetRequiredService<IDfuiThemeService>().SetTheme(mode);
                await WaitForCondition(() => dialog.RequestedTheme == (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light), token);
                await CaptureA1Dialog(dialog, "diagnostics-busy" + (mode == DfuiThemeMode.Dark ? "-dark" : "-light"), token);
            }
            _diagnosticsBusyCaptured = true;
        }
        // The real input driver waits for this receipt before cancelling the modal.
        WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "diagnostics-capture-ready.json"),
            new { Operation = ++_diagnosticsSystemOperation, Scale = dialog.XamlRoot.RasterizationScale,
                SystemHighContrast = new AccessibilitySettings().HighContrast });
    }

    private async Task RecordDiagnosticsSystemExport(string outcome, string path, byte[]? before, byte[]? after,
        DfuiDiagnosticsBundleResult? committed, CancellationToken token)
    {
        if (!SystemAcceptance) return;
        var view = _diagnosticsSystemView!;
        view.Title = committed is not null ? "Diagnostics export published" : "Diagnostics export cancelled";
        view.Description = outcome;
        _diagnosticsSystemExports.Add(new { Operation = _diagnosticsSystemOperation, Outcome = outcome, Path = path,
            Before = before is null ? null : Convert.ToHexString(before), After = after is null ? null : Convert.ToHexString(after),
            Committed = committed is not null, EntryCount = committed?.EntryCount, SizeBytes = committed?.SizeBytes,
            Scale = view.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
        WriteReport(Path.Combine(Environment.GetEnvironmentVariable("DFUI_SMOKE_RESULTS")!, "diagnostics-system-exports.json"), _diagnosticsSystemExports.ToArray());
        if (committed is not null) await CaptureDiagnosticsState("diagnostics-result", token);
    }
}
#endif
