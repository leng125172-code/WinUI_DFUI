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

    public static DfuiNativeAccentResources GetOrCreate(ResourceDictionary resources) =>
        Palettes.GetValue(resources, static owner => new DfuiNativeAccentResources(owner));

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

        public ResourceDictionary Resources { get; } = new();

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
