// ============================================================================
// 文件名称 / File Name   : DfuiNativeAccentResources.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 NativeAccentResources 中的资源标识与作用域。
//                          Handles resource identity and scope in NativeAccentResources.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 NativeAccentResources 的数据边界。
//                          Coordinates data exchanged with NativeAccentResources in Hosting.
// 关键约束 / Constraints : 资源查找和释放必须对应同一作用域。
//                          Resolve and release each resource in its original scope.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Hosting;

/// <summary>One application palette shared by all of its XAML windows.</summary>
internal sealed class DfuiNativeAccentResources
{
    private static readonly ConditionalWeakTable<ResourceDictionary, DfuiNativeAccentResources> Palettes = new();
    private readonly AccentTheme _light = new(isDark: false);
    private readonly AccentTheme _dark = new(isDark: true);
    private readonly AccentTheme _highContrast = new(isDark: false);
    private readonly UISettings _systemColors = new();

    private DfuiNativeAccentResources(ResourceDictionary resources)
    {
        var accent = new ResourceDictionary();
        accent.ThemeDictionaries.Add("Light", _light.Resources);
        accent.ThemeDictionaries.Add("Dark", _dark.Resources);
        accent.ThemeDictionaries.Add("HighContrast", _highContrast.Resources);
        resources.MergedDictionaries.Add(accent);
    }

    /// <summary>
    /// DfuiNativeAccentResources 处理 Get Or Create 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the DfuiNativeAccentResources path for get or create.</para>
    /// </summary>
    /// <param name="resources">传给 GetValue 的 ResourceDictionary 输入。 / ResourceDictionary input to GetValue.</param>
    /// <returns>供调用方继续处理的 DfuiNativeAccentResources 结果。 / DfuiNativeAccentResources result for the caller of get or create.</returns>
    public static DfuiNativeAccentResources GetOrCreate(ResourceDictionary resources) =>
        Palettes.GetValue(resources, static owner => new DfuiNativeAccentResources(owner));

    /// <summary>
    /// DfuiNativeAccentResources 处理 Update 时使用 FromArgb，结果受本次调用上下文约束。
    /// <para>Uses FromArgb in the DfuiNativeAccentResources path for update.</para>
    /// </summary>
    /// <param name="color">传给 FromArgb 的 Color 输入。 / Color input to FromArgb.</param>
    public void Update(Color color)
    {
        var opaque = Color.FromArgb(255, color.R, color.G, color.B);
        _light.Update(opaque);
        _dark.Update(opaque);
        var highlight = _systemColors.UIElementColor(UIElementType.Highlight);
        var highlightText = _systemColors.UIElementColor(UIElementType.HighlightText);
        _highContrast.UpdateHighContrast(highlight, highlightText);
        if (DfuiThemeResources.IsHighContrast)
        {
            // Realized native states retain StaticResource brush aliases. Update
            // those stable objects too, then restore the app palette on HC exit.
            _light.UpdateHighContrast(highlight, highlightText);
            _dark.UpdateHighContrast(highlight, highlightText);
        }
    }

    private sealed class AccentTheme
    {
        private readonly bool _isDark;
        private readonly SolidColorBrush _fill = new();
        private readonly SolidColorBrush _hover = new();
        private readonly SolidColorBrush _pressed = new();
        private readonly SolidColorBrush _ink = new();
        private readonly SolidColorBrush _hoverInk = new();
        private readonly SolidColorBrush _pressedInk = new();

        /// <summary>
        /// 供 AccentTheme 处理资源标识与作用域时使用的 Resources，按 ResourceDictionary 契约传递。
        /// <para>Carries resources as ResourceDictionary for resource identity and scope in AccentTheme.</para>
        /// </summary>
        public ResourceDictionary Resources { get; } = new();

        /// <summary>
        /// 为 AccentTheme 绑定本次使用的依赖与初始条件（isDark）。
        /// <para>Initializes AccentTheme with the supplied isDark context.</para>
        /// </summary>
        /// <param name="isDark">传给 AccentTheme 的 bool 输入。 / bool input to AccentTheme.</param>
        public AccentTheme(bool isDark)
        {
            _isDark = isDark;
            Add(_fill, "AccentFillColorDefaultBrush", "AccentButtonBackground", "ProgressBarForeground", "ProgressRingForegroundThemeBrush",
                "ComboBoxItemPillFillBrush");
            Add(_hover, "AccentFillColorSecondaryBrush", "AccentButtonBackgroundPointerOver");
            Add(_pressed, "AccentFillColorTertiaryBrush", "AccentButtonBackgroundPressed");
            Add(_ink, "TextOnAccentFillColorPrimaryBrush", "AccentButtonForeground");
            Add(_hoverInk, "AccentButtonForegroundPointerOver");
            Add(_pressedInk, "TextOnAccentFillColorSecondaryBrush", "AccentButtonForegroundPressed");

            // The native templates use StaticResource aliases for these roles. Keep each
            // brush instance stable so realized visual states see the new color as well.
            foreach (string key in new[]
            {
                "ToggleSwitchFillOn", "ToggleSwitchStrokeOn",
                "CheckBoxCheckBackgroundFillChecked", "CheckBoxCheckBackgroundFillIndeterminate",
                "CheckBoxCheckBackgroundStrokeChecked", "CheckBoxCheckBackgroundStrokeIndeterminate",
                "SliderTrackValueFill", "SliderThumbBackground"
            })
            {
                Add(_fill, key);
                Add(_hover, key + "PointerOver");
                Add(_pressed, key + "Pressed");
            }

            foreach (string key in new[]
            {
                "ToggleSwitchKnobFillOn", "CheckBoxCheckGlyphForegroundChecked", "CheckBoxCheckGlyphForegroundIndeterminate"
            })
            {
                Add(_ink, key);
                Add(_hoverInk, key + "PointerOver");
                Add(_pressedInk, key + "Pressed");
            }
        }

        /// <summary>
        /// AccentTheme 处理 Update 时使用 Blend，结果受本次调用上下文约束。
        /// <para>Uses Blend in the AccentTheme path for update.</para>
        /// </summary>
        /// <param name="accent">传给 Blend 的 Color 输入。 / Color input to Blend.</param>
        public void Update(Color accent)
        {
            Resources["SystemAccentColor"] = accent;
            for (int shade = 1; shade <= 3; shade++)
            {
                Resources[$"SystemAccentColorLight{shade}"] = Blend(accent, Colors.White, shade * 0.16);
                Resources[$"SystemAccentColorDark{shade}"] = Blend(accent, Colors.Black, shade * 0.16);
            }

            // Keep the active indicator visible against the standard WinUI surface in each mode.
            var midway = _isDark ? Colors.White : Colors.Black;
            var threshold = _isDark ? 0.15 : 0.30;
            var fill = accent;
            for (int step = 1; (_isDark ? Luminance(fill) < threshold : Luminance(fill) > threshold); step++)
                fill = Blend(accent, midway, step * 0.05);

            SetPair(_fill, _ink, fill);
            SetPair(_hover, _hoverInk, Blend(fill, midway, 0.12));
            SetPair(_pressed, _pressedInk, Blend(fill, midway, 0.22));
        }

        /// <summary>
        /// AccentTheme 处理 Update High Contrast 时使用 foreach，结果受本次调用上下文约束。
        /// <para>Uses foreach in the AccentTheme path for update high contrast.</para>
        /// </summary>
        /// <param name="highlight">用于初始化 Color 的 Color 值。 / Color value used to initialize Color.</param>
        /// <param name="highlightText">用于初始化 Color 的 Color 值。 / Color value used to initialize Color.</param>
        public void UpdateHighContrast(Color highlight, Color highlightText)
        {
            Resources["SystemAccentColor"] = highlight;
            for (int shade = 1; shade <= 3; shade++)
            {
                Resources[$"SystemAccentColorLight{shade}"] = highlight;
                Resources[$"SystemAccentColorDark{shade}"] = highlight;
            }
            foreach (var brush in new[] { _fill, _hover, _pressed })
                brush.Color = highlight;
            foreach (var brush in new[] { _ink, _hoverInk, _pressedInk })
                brush.Color = highlightText;
        }

        private void Add(SolidColorBrush brush, params string[] keys)
        {
            foreach (string key in keys)
                Resources[key] = brush;
        }

        private static void SetPair(SolidColorBrush fill, SolidColorBrush ink, Color color)
        {
            fill.Color = color;
            ink.Color = Luminance(color) >= 0.179 ? Colors.Black : Colors.White;
        }

        private static Color Blend(Color start, Color end, double amount)
        {
            byte Channel(byte from, byte to) => (byte)Math.Round(from + (to - from) * amount);
            return Color.FromArgb(255, Channel(start.R, end.R), Channel(start.G, end.G), Channel(start.B, end.B));
        }

        private static double Luminance(Color color)
        {
            static double Linear(byte value)
            {
                double channel = value / 255.0;
                return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
            }

            return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
        }
    }
}
