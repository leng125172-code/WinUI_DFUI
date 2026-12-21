// ============================================================================
// 文件名称 / File Name   : GalleryWindowServiceCode.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryWindowServiceCode 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryWindowServiceCode in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryWindowServiceCode。
//                          Map view data and interaction results to GalleryWindowServiceCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;

namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryWindowServiceCode
{
    internal static string Diagnostics(string title, string message)
    {
        using var stream = typeof(GalleryWindowServiceCode).Assembly.GetManifestResourceStream("Dfui.Gallery.DiagnosticsSample.cs")
            ?? throw new InvalidOperationException("Missing diagnostics example source.");
        using var reader = new StreamReader(stream);
        // [AI-Note] 先拼入同命名空间的结果类型，保留示例所需的全部声明。
        // [AI-Note] Include the result declaration inside the sample namespace so copied code compiles independently.
        using var result = typeof(GalleryWindowServiceCode).Assembly.GetManifestResourceStream("Dfui.Gallery.DiagnosticsOutcome.cs")
            ?? throw new InvalidOperationException("Missing diagnostics outcome source.");
        using var resultReader = new StreamReader(result);
        const string marker = "namespace WinUI.DFUI.Gallery.Samples;";
        var parts = resultReader.ReadToEnd().Split(marker, StringSplitOptions.None);
        if (parts.Length != 2) throw new System.IO.InvalidDataException("Unexpected diagnostics namespace.");
        string helper = reader.ReadToEnd()
            .Replace(marker, marker + "\n" + parts[1], StringComparison.Ordinal)
            .Replace("namespace WinUI.DFUI.Gallery.Samples;", "namespace DfuiDiagnosticsExample\n{", StringComparison.Ordinal)
            .Replace("internal ", "public ", StringComparison.Ordinal);
        return "// Register AddDfuiControls() and AddDfuiDiagnosticsBundles() before building the host.\n" +
            "// The outcome keeps the UI decision separate from a committed bundle receipt.\n" +
            "using Microsoft.Extensions.DependencyInjection;\nusing Microsoft.UI.Xaml.Controls;\nusing Windows.UI.ViewManagement;\n" + helper + "\n}\n" +
            "namespace DfuiDiagnosticsExample\n{\npublic sealed class DiagnosticsExamplePage : Page\n{\n" +
            "    public async Task<GalleryDiagnosticsOutcome> ExportAsync(IServiceProvider services, CancellationToken cancellationToken)\n    {\n        " +
            GalleryWindowCode.Context.Replace("\n", "\n        ", StringComparison.Ordinal) +
            "return await GalleryDiagnosticsSample.ExportAsync(window, services.GetRequiredService<IDfuiDiagnosticsBundleService>(),\n" +
            "            () => new() { RasterizationScale = XamlRoot.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast },\n" +
            "            " + JsonSerializer.Serialize(title) + ", " + JsonSerializer.Serialize(message) + ", cancellationToken);\n    }\n}\n}\n";
    }

    internal const string Navigation = """
        using System;
        using System.Threading.Tasks;
        using Microsoft.UI.Xaml.Controls;
        using WinUI.DFUI.Hosting;

        // Register this page and your HomePage with AddDfuiPage<TPage>(route) before building the host.
        // The window owns the Frame and its factory-created navigation service until it closes.
        // Call OpenHomeAsync from the page's button; context.Navigation is the owning Frame's service.
        public sealed class NavigationExamplePage : Page, IDfuiNavigationAware
        {
            private IDfuiNavigationService? _navigation;
            public void OnNavigatedTo(DfuiNavigationContext context) => _navigation = context.Navigation;
            public void OnNavigatedFrom(DfuiNavigationContext context) => _navigation = null;
            public async Task<bool> OpenHomeAsync()
            {
                var navigation = _navigation ?? throw new InvalidOperationException("Navigate to this page before using it.");
                return await navigation.NavigateAsync("home");
            }
        }
        """;
}
