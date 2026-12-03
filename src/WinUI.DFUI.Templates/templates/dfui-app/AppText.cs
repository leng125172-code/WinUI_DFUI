using System.Globalization;
using System.Xml.Linq;

namespace DFUI_APP_NAMESPACE;

internal static class AppText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    public static string Get(string key) =>
        (CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese.Value : English.Value)[key];
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(AppText).Assembly.GetManifestResourceStream("DFUI_APP_NAMESPACE." + language + ".resw")
            ?? throw new InvalidOperationException("Application string catalog missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
}
