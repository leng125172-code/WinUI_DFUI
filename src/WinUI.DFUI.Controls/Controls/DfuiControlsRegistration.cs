using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using Windows.UI;

namespace WinUI.DFUI.Controls;

public static class DfuiControlsRegistration
{
    /// <summary>Registers the industrial theme and the window-scoped access behavior.</summary>
    public static IServiceCollection AddDfuiControls(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddWinUiDfui();
        services.AddDfuiNotifications();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiThemeContribution, IndustrialThemeContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, AccessWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, NotificationWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, DialogWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, ShortcutWindowContribution>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IDfuiWindowContribution, TaskPanelWindowContribution>());
        return services;
    }
}

internal sealed class IndustrialThemeContribution : IDfuiThemeContribution
{
    private static readonly Uri ThemeUri = new("ms-appx:///WinUI.DFUI.Controls/Themes/Industrial.xaml");
    private const string NotoFontPath = "Assets/Dfui/Fonts/NotoSansSC.ttf";
    private const string NotoFontFamily = "ms-appx:///" + NotoFontPath + "#Noto Sans SC";
    private const string ManropeFontFamily = "ms-appx:///WinUI.DFUI.Controls/Assets/Fonts/Manrope.ttf#Manrope";
    private const string SystemChineseFont = "Microsoft YaHei UI";
    private ResourceDictionary? _initializedDictionary;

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
