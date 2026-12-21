// ============================================================================
// 文件名称 / File Name   : GalleryLivePreviewCode.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryLivePreviewCode 的代码展示与格式处理。
//                          Coordinates source presentation for GalleryLivePreviewCode in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryLivePreviewCode。
//                          Map view data and interaction results to GalleryLivePreviewCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Security;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryLivePreviewCode 的代码展示与格式处理。
/// <para>One markup source for the live preview and both copyable languages.</para>
/// </summary>
public static class GalleryLivePreviewCode
{
    /// <summary>
    /// 供 GalleryLivePreviewCode 处理代码展示与格式处理时使用的 Statuses，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries statuses as IReadOnlyList&lt;string&gt; for source presentation in GalleryLivePreviewCode.</para>
    /// </summary>
    public static IReadOnlyList<string> Statuses { get; } = Array.AsReadOnly(new[] { "Neutral", "Ready", "Attention", "Fault" });
    /// <summary>
    /// 供 GalleryLivePreviewCode 处理代码展示与格式处理时使用的 Severities，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries severities as IReadOnlyList&lt;string&gt; for source presentation in GalleryLivePreviewCode.</para>
    /// </summary>
    public static IReadOnlyList<string> Severities { get; } = Array.AsReadOnly(new[] { "Informational", "Success", "Warning", "Error" });
    /// <summary>
    /// 供 GalleryLivePreviewCode 处理代码展示与格式处理时使用的 GaugeModes，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries gauge modes as IReadOnlyList&lt;string&gt; for source presentation in GalleryLivePreviewCode.</para>
    /// </summary>
    public static IReadOnlyList<string> GaugeModes { get; } = Array.AsReadOnly(new[] { "Radial", "Level" });
    /// <summary>
    /// 为 GalleryLivePreviewCode 约定 Supports 的调用边界，依据代码展示与格式处理的当前状态处理。
    /// <para>Defines the supports operation for source presentation within GalleryLivePreviewCode.</para>
    /// </summary>
    /// <param name="entry">传给 Supports 的 string 输入。 / string input to Supports.</param>
    /// <returns>满足 Supports 判定条件时为真。 / True when the supports condition holds.</returns>
    public static bool Supports(string entry) => entry is "metric" or "status" or "feedback" or "gauge";

    /// <summary>
    /// GalleryLivePreviewCode 处理 Xaml 时使用 Supports，结果受本次调用上下文约束。
    /// <para>Uses Supports in the GalleryLivePreviewCode path for xaml.</para>
    /// </summary>
    /// <param name="entry">传给 Supports 的 string 输入。 / string input to Supports.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="disabled">传给 Xaml 的 bool 输入。 / bool input to Xaml.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of xaml.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Supports(entry)</c>, <c>!double.IsFinite(options.Progress) || options.Progress is &lt; 0 or &gt; 100 || double.IsInfinity(options.GaugeValue</c>。 / Rejected when a guard holds, including <c>!Supports(entry)</c>, <c>!double.IsFinite(options.Progress) || options.Progress is &lt; 0 or &gt; 100 || double.IsInfinity(options.GaugeValue</c>.</exception>
    public static string Xaml(string entry, GalleryLivePreviewOptions options, bool disabled)
    {
        if (!Supports(entry)) throw new ArgumentOutOfRangeException(nameof(entry));
        if (!Statuses.Contains(options.Status) || !Severities.Contains(options.Severity) || !GaugeModes.Contains(options.GaugeMode))
            throw new ArgumentOutOfRangeException(nameof(options));
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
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

    /// <summary>
    /// GalleryLivePreviewCode 处理 CSharp 时使用 foreach，结果受本次调用上下文约束。
    /// <para>Uses foreach in the GalleryLivePreviewCode path for csharp.</para>
    /// </summary>
    /// <param name="xaml">传给 Load 的 string 输入。 / string input to Load.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of csharp.</returns>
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
