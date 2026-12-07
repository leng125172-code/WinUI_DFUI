using System.Globalization;
using System.Xml.Linq;

namespace DFUI_APP_NAMESPACE;

internal static class WorkbenchText
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> English = new(() => Read("en-US"));
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Chinese = new(() => Read("zh-CN"));
    private static string _language = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US";
    public static string Language => _language;
    public static event Action? Changed;
    public static string Get(string key) => (Language == "zh-CN" ? Chinese.Value : English.Value)[key];
    public static void SetLanguage(string language)
    {
        if (language is not ("zh-CN" or "en-US")) throw new ArgumentException("Unsupported language.", nameof(language));
        _language = language;
        Microsoft.Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = language;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.CurrentUICulture;
        Changed?.Invoke();
    }
    private static IReadOnlyDictionary<string, string> Read(string language)
    {
        using var stream = typeof(WorkbenchText).Assembly.GetManifestResourceStream("DFUI_APP_NAMESPACE.Workbench." + language + ".resw")
            ?? throw new InvalidOperationException("Application string catalog missing.");
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
}
