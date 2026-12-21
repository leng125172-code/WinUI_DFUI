// ============================================================================
// 文件名称 / File Name   : IndustrialThemeContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiControlsRegistration.cs 拆分 / Extracted from DfuiControlsRegistration.cs
// 功能说明 / Description : 为 DfuiControlsRegistration 提供 ApplyResources, ApplyAccentToDictionary, SetBrushColor 操作，调用范围由 IndustrialThemeContribution 限定。
//                          Provides ApplyResources, ApplyAccentToDictionary, SetBrushColor operations for DfuiControlsRegistration through IndustrialThemeContribution.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ControlsRegistration。
//                          Map view data and interaction results to ControlsRegistration.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using Windows.UI;

namespace WinUI.DFUI.Controls;

internal sealed class IndustrialThemeContribution : IDfuiThemeContribution
{
    private static readonly Uri ThemeUri = new("ms-appx:///WinUI.DFUI.Controls/Themes/Industrial.xaml");
    private const string NotoFontPath = "Assets/Dfui/Fonts/NotoSansSC.ttf";
    private const string NotoFontFamily = "ms-appx:///" + NotoFontPath + "#Noto Sans SC";
    private const string ManropeFontFamily = "ms-appx:///WinUI.DFUI.Controls/Assets/Fonts/Manrope.ttf#Manrope";
    private const string SystemChineseFont = "Microsoft YaHei UI";
    private ResourceDictionary? _initializedDictionary;

    /// <summary>
    /// IndustrialThemeContribution 处理 Apply Resources 时使用 FirstOrDefault，结果受本次调用上下文约束。
    /// <para>Uses FirstOrDefault in the IndustrialThemeContribution path for apply resources.</para>
    /// </summary>
    /// <param name="resources">传给 ApplyResources 的 ResourceDictionary 输入。 / ResourceDictionary input to ApplyResources.</param>
    /// <param name="accent">传给 ApplyAccentToDictionary 的 Color 输入。 / Color input to ApplyAccentToDictionary.</param>
    public void ApplyResources(ResourceDictionary resources, Color accent)
    {
        var dictionary = resources.MergedDictionaries.FirstOrDefault(candidate =>
            string.Equals(candidate.Source?.AbsoluteUri, ThemeUri.AbsoluteUri, StringComparison.OrdinalIgnoreCase));
        if (dictionary is null)
        {
            dictionary = new ResourceDictionary { Source = ThemeUri };
            resources.MergedDictionaries.Add(dictionary);
        }

        if (!ReferenceEquals(dictionary, _initializedDictionary))
        {
            if (File.Exists(Path.Combine(AppContext.BaseDirectory, NotoFontPath)))
            {
                var font = NotoFontFamily + ", " + SystemChineseFont;
                var typography = dictionary.MergedDictionaries.Single(merged => merged.ContainsKey("DfUiFont"));
                typography["DfUiFont"] = new FontFamily(font);
                typography["DfMetadataFont"] = new FontFamily(ManropeFontFamily + ", " + font);
            }
            _initializedDictionary = dictionary;
        }
        ApplyAccentToDictionary(dictionary, accent);
    }

    private static void ApplyAccentToDictionary(ResourceDictionary dict, Color accent)
    {
        Color hoverLight = AdjustBrightness(accent, -0.08);
        Color hoverDark = AdjustBrightness(accent, +0.14);
        Color pressed = AdjustBrightness(accent, -0.16);
        Color onAccent = ComputeContrastForeground(accent);

        if (dict.ThemeDictionaries.TryGetValue("Default", out var defObj) && defObj is ResourceDictionary defDict)
        {
            SetBrushColor(defDict, "DfAccent", accent);
            SetBrushColor(defDict, "DfAccentHover", hoverLight);
            SetBrushColor(defDict, "DfAccentPressed", pressed);
            SetBrushColor(defDict, "DfOnAccent", onAccent);
        }
        if (dict.ThemeDictionaries.TryGetValue("Dark", out var darkObj) && darkObj is ResourceDictionary darkDict)
        {
            SetBrushColor(darkDict, "DfAccent", accent);
            SetBrushColor(darkDict, "DfAccentHover", hoverDark);
            SetBrushColor(darkDict, "DfAccentPressed", pressed);
            SetBrushColor(darkDict, "DfOnAccent", onAccent);
            SetBrushColor(darkDict, "DfRailSelectedIcon", accent);
            SetBrushColor(darkDict, "DfRailSelectionMark", accent);
        }
    }

    private static void SetBrushColor(ResourceDictionary dict, string key, Color color)
    {
        if (dict.TryGetValue(key, out var obj) && obj is SolidColorBrush brush)
            brush.Color = color;
    }

    private static Color AdjustBrightness(Color c, double delta)
    {
        byte Scale(byte channel) => (byte)Math.Clamp(Math.Round(delta >= 0
            ? channel + (255 - channel) * delta
            : channel * (1 + delta)), 0, 255);
        return Color.FromArgb(c.A, Scale(c.R), Scale(c.G), Scale(c.B));
    }

    private static Color ComputeContrastForeground(Color bg)
    {
        double luminance = (0.2126 * bg.R + 0.7152 * bg.G + 0.0722 * bg.B) / 255.0;
        return luminance > 0.56 ? Color.FromArgb(255, 20, 21, 23) : Colors.White;
    }
}
