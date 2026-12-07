using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Localization;

internal static class LegacyText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    public static string Get(string key)
    {
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        return (language.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese.Value : English.Value)[key];
    }
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(LegacyText).Assembly.GetManifestResourceStream("Dfui.GalleryLegacy." + language + ".resw")
            ?? throw new InvalidOperationException("The legacy Gallery string catalog is missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
    }
}
