using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Resolves DFUI theme brushes respecting a <see cref="FrameworkElement"/>'s <see cref="FrameworkElement.ActualTheme"/>
/// (including per-window Light/Dark overrides and Windows High Contrast).
/// </summary>
public static class DfuiThemeResources
{
    private static readonly AccessibilitySettings Accessibility = new();
    internal static bool IsHighContrast => Accessibility.HighContrast;

    public static Brush? GetBrush(FrameworkElement element, string key)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentException.ThrowIfNullOrEmpty(key);

        string themeKey = Accessibility.HighContrast
            ? "HighContrast"
            : element.ActualTheme == ElementTheme.Dark
                ? "Dark"
                : "Light";

        if (TryFindInDictionary(element.Resources, themeKey, key, out var localBrush))
            return localBrush;

        if (Application.Current?.Resources is { } appResources &&
            TryFindInDictionary(appResources, themeKey, key, out var appBrush))
            return appBrush;

        return null;
    }

    private static bool TryFindInDictionary(ResourceDictionary dict, string themeKey, string key, out Brush? brush)
    {
        if (dict.ThemeDictionaries.TryGetValue(themeKey, out var themeObj) &&
            themeObj is ResourceDictionary themeDict &&
            themeDict.TryGetValue(key, out var val) &&
            val is Brush found)
        {
            brush = found;
            return true;
        }

        for (int i = dict.MergedDictionaries.Count - 1; i >= 0; i--)
        {
            if (TryFindInDictionary(dict.MergedDictionaries[i], themeKey, key, out brush))
                return true;
        }

        if (themeKey != "Default" &&
            dict.ThemeDictionaries.TryGetValue("Default", out var defObj) &&
            defObj is ResourceDictionary defDict &&
            defDict.TryGetValue(key, out var defVal) &&
            defVal is Brush defBrush)
        {
            brush = defBrush;
            return true;
        }

        if (dict.TryGetValue(key, out var direct) && direct is Brush directBrush)
        {
            brush = directBrush;
            return true;
        }

        brush = null;
        return false;
    }
}
