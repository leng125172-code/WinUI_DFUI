using System.Globalization;
using System.Security;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WinUI.DFUI.Gallery.Models;

internal sealed record GalleryTableOptions(string Filter = "", string SortKey = "Id", bool Descending = false,
    bool CanSort = true, bool CanResize = true, double IdWidth = 128, double AreaWidth = 144, double PressureWidth = 120, double StatusWidth = 128);

internal static class GalleryTableCode
{
    private static readonly Lazy<string> SharedCode = new(BuildSharedCode);
    internal static string Xaml(GalleryTableOptions options, string state, Func<string, string> label)
    {
        string Escape(string text) => SecurityElement.Escape(text) ?? "";
        string Boolean(bool value) => value ? "True" : "False";
        string viewState = state is "Empty" or "Busy" or "Error" ? state : "Content";
        string[] keys = ["Id", "Area", "Pressure", "Status"];
        double[] widths = [options.IdWidth, options.AreaWidth, options.PressureWidth, options.StatusWidth];
        var columns = new List<string>();
        for (int i = 0; i < keys.Length; i++)
        {
            if (!double.IsFinite(widths[i]) || widths[i] < 96 || widths[i] > 360) throw new ArgumentOutOfRangeException(nameof(options));
            string binding = keys[i] == "Pressure" ? "PressureText" : keys[i];
            columns.Add($"  <c:IndustrialTableColumn Key=\"{keys[i]}\" Header=\"{Escape(label("Table" + keys[i]))}\" Width=\"{widths[i].ToString("R", CultureInfo.InvariantCulture)}\" MinimumWidth=\"96\" MaximumWidth=\"360\" CanSort=\"{Boolean(options.CanSort)}\" CanResize=\"{Boolean(options.CanResize)}\">\n    <c:IndustrialTableColumn.CellTemplate><DataTemplate><TextBlock Text=\"{{Binding {binding}}}\" TextTrimming=\"CharacterEllipsis\"/></DataTemplate></c:IndustrialTableColumn.CellTemplate>\n  </c:IndustrialTableColumn>");
        }
        return "<c:IndustrialDataTable xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\"\n  Height=\"360\" State=\"" + viewState + "\" IsEnabled=\"" + Boolean(state != "Disabled") + "\" SortKey=\"" + Escape(options.SortKey) + "\" IsSortDescending=\"" + Boolean(options.Descending) + "\" Description=\"" + Escape(label("TableGuide")) + "\">\n<c:IndustrialDataTable.Columns>\n" + string.Join("\n", columns) + "\n</c:IndustrialDataTable.Columns>\n</c:IndustrialDataTable>";
    }
    private static string BuildSharedCode()
    {
        string Read(string name)
        {
            using var stream = typeof(GalleryTableCode).Assembly.GetManifestResourceStream("Dfui.Gallery." + name + ".cs")
                ?? throw new InvalidOperationException("Missing table example source.");
            using var reader = new StreamReader(stream); return reader.ReadToEnd();
        }
        string[] sources = [Read("TableData"), Read("TablePreview")];
        var imports = sources.SelectMany(source => Regex.Matches(source, @"(?m)^using [^\r\n]+;").Select(m => m.Value)).Distinct().Order(StringComparer.Ordinal);
        string Body(string source) => Regex.Replace(source, @"(?m)^using [^\r\n]+;\r?\n", "")
            .Replace("namespace WinUI.DFUI.Gallery.Models;", "namespace DfuiTableExample\n{", StringComparison.Ordinal)
            .Replace("internal sealed class GalleryTablePreview", "public sealed class GalleryTablePreview", StringComparison.Ordinal) + "\n}\n";
        return "// Use a standard DfuiHost with builder.Services.AddDfuiControls() and initialized theme resources.\n// var example = DfuiTableExample.Example.Create();\n// Your content host: host.Content = example.View; dispose example when finished.\nusing System;\nusing System.Collections.Generic;\nusing System.Linq;\n" + string.Join("\n", imports.Where(i => i is not "using System;" and not "using System.Collections.Generic;" and not "using System.Linq;")) + "\n\n" + string.Join("\n", sources.Select(Body));
    }
    internal static string CSharp(string xaml, string filter) => SharedCode.Value +
        "\nnamespace DfuiTableExample\n{\npublic static class Example\n{\n    public static GalleryTablePreview Create()\n    {\n        const string markup = \"\"\"\"\n" + xaml + "\n\"\"\"\";\n        return new GalleryTablePreview(markup, " + JsonSerializer.Serialize(filter) + ");\n    }\n}\n}\n";
}
