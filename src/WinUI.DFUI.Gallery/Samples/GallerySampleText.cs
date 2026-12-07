using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Gallery.Samples;

internal static class GallerySampleText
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
        using var stream = typeof(GallerySampleText).Assembly.GetManifestResourceStream("Dfui.GallerySamples." + language + ".resw")
            ?? throw new InvalidOperationException("The Gallery sample string catalog is missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
    }
}
