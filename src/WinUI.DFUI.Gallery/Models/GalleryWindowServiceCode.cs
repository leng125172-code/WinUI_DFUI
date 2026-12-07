using System.Text.Json;

namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryWindowServiceCode
{
    internal static string Diagnostics(string title, string message)
    {
        using var stream = typeof(GalleryWindowServiceCode).Assembly.GetManifestResourceStream("Dfui.Gallery.DiagnosticsSample.cs")
            ?? throw new InvalidOperationException("Missing diagnostics example source.");
        using var reader = new StreamReader(stream);
        string helper = reader.ReadToEnd()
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
