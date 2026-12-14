using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Demo;

/// <summary>Adjusts the Demo's existing surface brushes while a window material is active.</summary>
internal sealed class DemoMaterialPalette
{
    private static readonly (string Key, byte LightAlpha, byte DarkAlpha)[] Surfaces =
    [
        ("DfCanvas", 0x00, 0x00),
        ("DfSurface", 0xC8, 0xF4),
        ("DfSubtleSurface", 0xB8, 0xF0),
        ("DfCardHover", 0xD0, 0xF4),
        ("DfCardPressed", 0xDC, 0xF6),
        ("DfRailTools", 0xA8, 0xD8),
        ("DfRailSelection", 0xD0, 0xF4),
        ("DfTagSurface", 0xC8, 0xF4),
        ("DfRoundBg", 0xD0, 0xF4)
    ];

    private readonly Dictionary<SolidColorBrush, Color> _originalColors = new(ReferenceEqualityComparer.Instance);

    internal void Apply(FrameworkElement root, bool materialActive)
    {
        if (!materialActive)
        {
            Restore();
            return;
        }

        var dark = root.ActualTheme == ElementTheme.Dark;
        foreach (var (key, lightAlpha, darkAlpha) in Surfaces)
        {
            if (DfuiThemeResources.GetBrush(root, key) is not SolidColorBrush brush)
                continue;
            if (!_originalColors.TryGetValue(brush, out var original))
            {
                original = brush.Color;
                _originalColors.Add(brush, original);
            }

            brush.Color = Color.FromArgb(dark ? darkAlpha : lightAlpha, original.R, original.G, original.B);
        }
    }

    internal void Restore()
    {
        foreach (var (brush, original) in _originalColors)
            brush.Color = original;
        _originalColors.Clear();
    }
}
