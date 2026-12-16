using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Demo.Localization;

internal static class DemoText
{
    private const string Prefix = "Dfui.Demo.";
    private static readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> Catalogs = new(ReadCatalogs);
    public static string Get(string key)
    {
        if (TryGet(key, out var value)) return value;
        throw new KeyNotFoundException($"The Demo string '{key}' is not present in any language catalog.");
    }
    public static string GetOrFallback(string key, string fallback)
    {
        return TryGet(key, out var value) ? value : fallback;
    }
    private static bool TryGet(string key, out string value)
    {
        var catalogs = Catalogs.Value;
        var language = ApplicationLanguages.PrimaryLanguageOverride;
        if (string.IsNullOrEmpty(language)) language = CultureInfo.CurrentUICulture.Name;
        if (catalogs.TryGetValue(language, out var exact) && exact.TryGetValue(key, out value!)) return true;
        var neutral = language.Split('-')[0];
        foreach (var (tag, entries) in catalogs)
            if (tag.Split('-')[0].Equals(neutral, StringComparison.OrdinalIgnoreCase)
                && entries.TryGetValue(key, out value!)) return true;
        if (catalogs.TryGetValue("en-US", out var english) && english.TryGetValue(key, out value!)) return true;
        foreach (var entries in catalogs.Values)
            if (entries.TryGetValue(key, out value!)) return true;
        value = "";
        return false;
    }

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ReadCatalogs()
    {
        var assembly = typeof(DemoText).Assembly;
        return assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name[Prefix.Length..^5], name =>
            {
                using var stream = assembly.GetManifestResourceStream(name)!;
                return (IReadOnlyDictionary<string, string>)XElement.Load(stream).Elements("data")
                    .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
            }, StringComparer.OrdinalIgnoreCase);
    }
}
