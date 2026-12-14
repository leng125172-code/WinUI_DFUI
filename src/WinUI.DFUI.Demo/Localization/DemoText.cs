using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Demo.Localization;

internal static class DemoText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    public static string Get(string key)
    {
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        return (language.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese.Value : English.Value)[key];
    }
    public static string GetOrFallback(string key, string fallback)
    {
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        return (language.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese.Value : English.Value)
            .TryGetValue(key, out var value) ? value : fallback;
    }
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(DemoText).Assembly.GetManifestResourceStream("Dfui.Demo." + language + ".resw")
            ?? throw new InvalidOperationException("The Demo string catalog is missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
    }
}
