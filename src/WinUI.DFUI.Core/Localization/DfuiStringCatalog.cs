using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Microsoft.Windows.ApplicationModel.Resources;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Localization;

internal sealed class DfuiStringCatalog
{
    public static DfuiStringCatalog Core { get; } = new(typeof(DfuiStringCatalog).Assembly);

    private readonly Lazy<ResourceLoader?> _loader;
    private readonly Lazy<IReadOnlyDictionary<string, string>> _english;
    private readonly Lazy<IReadOnlyDictionary<string, string>> _chinese;

    public DfuiStringCatalog(Assembly assembly)
    {
        _loader = new(() => LoadPri(assembly.GetName().Name + "/Resources"));
        _english = new(() => ReadEmbedded(assembly, "en-US"));
        _chinese = new(() => ReadEmbedded(assembly, "zh-CN"));
    }

    public string Get(string name)
    {
        if (_loader.Value is { } loader)
        {
            try
            {
                string text = loader.GetString(name);
                if (text.Length != 0)
                    return text;
            }
            catch (COMException)
            {
                // A host can omit the catalog or ship a subset of its entries.
            }
        }

        return (IsChinese() ? _chinese.Value : _english.Value)[name];
    }

    private static ResourceLoader? LoadPri(string map)
    {
        try
        {
            string path = ResourceLoader.GetDefaultResourceFilePath();
            return File.Exists(path) ? new ResourceLoader(path, map) : null;
        }
        catch (Exception error) when (error is COMException or FileNotFoundException)
        {
            // A managed host can run without an initialized Windows App Runtime.
        }

        return null;
    }

    private static bool IsChinese()
    {
        string language;
        try { language = ApplicationLanguages.PrimaryLanguageOverride; }
        catch (Exception error) when (error is COMException or FileNotFoundException) { language = ""; }
        if (language.Length == 0)
            language = CultureInfo.CurrentUICulture.Name;
        return language.Equals("zh", StringComparison.OrdinalIgnoreCase)
            || language.StartsWith("zh-", StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyDictionary<string, string> ReadEmbedded(Assembly assembly, string language)
    {
        string resource = $"Dfui.Strings.{language}.resw";
        using Stream stream = assembly.GetManifestResourceStream(resource)
            ?? throw new MissingManifestResourceException(assembly.GetName().Name + ": " + resource);
        return XElement.Load(stream).Elements("data")
            .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
    }
}
