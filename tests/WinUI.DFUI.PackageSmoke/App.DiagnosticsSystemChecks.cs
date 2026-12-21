// ============================================================================
// 文件名称 / File Name   : App.DiagnosticsSystemChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 DiagnosticsSystemChecks.cs / Renamed from DiagnosticsSystemChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查系统设置下的诊断视图。
//                          Checks diagnostics under system settings in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对诊断材料与导出。
//                          Checks diagnostic records and export using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_DIAGNOSTICS && SMOKE_CONTROLS
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.PackageSmoke;

/// <summary>
/// 验证 DiagnosticsSystem 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for DiagnosticsSystem.</para>
/// </summary>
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
