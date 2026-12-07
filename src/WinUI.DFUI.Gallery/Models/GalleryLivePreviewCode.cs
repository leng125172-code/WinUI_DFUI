using System.Globalization;
using System.Security;

namespace WinUI.DFUI.Gallery.Models;

public sealed record GalleryLivePreviewOptions(
    string Label = "LINE-A", string TextValue = "35", string Unit = "MPa",
    string Status = "Ready", bool ShowAccent = true, double Progress = 65,
    string Severity = "Informational", bool IsIndeterminate = false, bool IsOpen = true,
    string GaugeMode = "Radial", double GaugeValue = 35);

/// <summary>One markup source for the live preview and both copyable languages.</summary>
public static class GalleryLivePreviewCode
{
    public static IReadOnlyList<string> Statuses { get; } = Array.AsReadOnly(new[] { "Neutral", "Ready", "Attention", "Fault" });
    public static IReadOnlyList<string> Severities { get; } = Array.AsReadOnly(new[] { "Informational", "Success", "Warning", "Error" });
    public static IReadOnlyList<string> GaugeModes { get; } = Array.AsReadOnly(new[] { "Radial", "Level" });
    public static bool Supports(string entry) => entry is "metric" or "status" or "feedback" or "gauge";

    public static string Xaml(string entry, GalleryLivePreviewOptions options, bool disabled)
    {
        if (!Supports(entry)) throw new ArgumentOutOfRangeException(nameof(entry));
        if (!Statuses.Contains(options.Status) || !Severities.Contains(options.Severity) || !GaugeModes.Contains(options.GaugeMode))
            throw new ArgumentOutOfRangeException(nameof(options));
        if (!double.IsFinite(options.Progress) || options.Progress is < 0 or > 100 || double.IsInfinity(options.GaugeValue))
            throw new ArgumentOutOfRangeException(nameof(options));
        string enabled = disabled ? " IsEnabled=\"False\"" : "";
        string label = Escape(options.Label), unit = Escape(options.Unit);
        string body = entry switch
        {
            "metric" => $"<c:IndustrialMetricCard x:Name=\"LiveSample\" Title=\"{label}\" Value=\"{Escape(options.TextValue)}\" Unit=\"{unit}\" Status=\"{options.Status}\" ShowAccent=\"{Bool(options.ShowAccent)}\"{enabled}/>",
            "status" => $"<c:IndustrialStatusBadge x:Name=\"LiveSample\" Label=\"{label}\" Status=\"{options.Status}\"{enabled}/>",
            "feedback" => $"<StackPanel Spacing=\"12\"><ProgressBar Style=\"{{StaticResource DfProgressBar}}\" x:Name=\"LiveProgress\" Value=\"{Number(options.Progress)}\" IsIndeterminate=\"{Bool(options.IsIndeterminate)}\"{enabled}/><InfoBar Style=\"{{StaticResource DfInfoBar}}\" x:Name=\"LiveInfo\" Title=\"{label}\" IsOpen=\"{Bool(options.IsOpen)}\" IsClosable=\"False\" Severity=\"{options.Severity}\"{enabled}/></StackPanel>",
            _ => $"<c:IndustrialRadialGauge x:Name=\"LiveSample\" Label=\"{label}\" Unit=\"{unit}\" Value=\"{Number(options.GaugeValue)}\" Minimum=\"0\" Maximum=\"100\" WarningThreshold=\"60\" FaultThreshold=\"80\" Mode=\"{options.GaugeMode}\"{enabled}/>"
        };
        return "<Grid xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:c=\"using:WinUI.DFUI.Controls\">\n" + body + "\n</Grid>";
    }

    public static string CSharp(string xaml)
    {
        int longest = 0, run = 0;
        foreach (char c in xaml) { run = c == '"' ? run + 1 : 0; longest = Math.Max(longest, run); }
        string delimiter = new('"', Math.Max(3, longest + 1));
        return "using Microsoft.UI.Xaml.Controls;\nusing Microsoft.UI.Xaml.Markup;\n\nvar sample = (Grid)XamlReader.Load(\n" + delimiter + "\n" + xaml + "\n" + delimiter + ");";
    }
    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    private static string Bool(bool value) => value ? "True" : "False";
    // Numeric entities preserve whitespace in XML attributes; the leading {} prevents markup-extension parsing.
    private static string Escape(string value) => (value.StartsWith('{') ? "{}" : "") +
        (SecurityElement.Escape(value) ?? "").Replace("\r", "&#13;", StringComparison.Ordinal).Replace("\n", "&#10;", StringComparison.Ordinal).Replace("\t", "&#9;", StringComparison.Ordinal);
}
