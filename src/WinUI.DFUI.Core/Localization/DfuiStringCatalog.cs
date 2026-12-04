using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Microsoft.Windows.ApplicationModel.Resources;
using Microsoft.Windows.Globalization;
using MrtResourceManager = Microsoft.Windows.ApplicationModel.Resources.ResourceManager;

namespace WinUI.DFUI.Localization;

internal sealed class DfuiStringCatalog
{
    public static DfuiStringCatalog Core { get; } = new(typeof(DfuiStringCatalog).Assembly);

    private readonly Lazy<(MrtResourceManager Manager, ResourceMap Map)?> _resources;
    private readonly Lazy<IReadOnlyDictionary<string, string>> _english;
    private readonly Lazy<IReadOnlyDictionary<string, string>> _chinese;

    public DfuiStringCatalog(Assembly assembly)
    {
        _resources = new(() => LoadPri(assembly.GetName().Name + "/Resources"));
        _english = new(() => ReadEmbedded(assembly, "en-US"));
        _chinese = new(() => ReadEmbedded(assembly, "zh-CN"));
    }

    public string Get(string name)
    {
        string language = LanguageOverride();
        if (_resources.Value is { } resources)
        {
            try
            {
                // ResourceLoader captures its default context when constructed. A new
                // lookup context follows runtime language changes without mutating a
                // shared context that another thread may currently be using.
                var context = resources.Manager.CreateResourceContext();
                if (language.Length != 0) context.QualifierValues["Language"] = language;
                string text = resources.Map.GetValue(name, context).ValueAsString;
                if (text.Length != 0)
                    return text;
            }
            catch (COMException)
            {
                // A host can omit the catalog or ship a subset of its entries.
            }
        }

        if (language.Length == 0) language = CultureInfo.CurrentUICulture.Name;
        bool chinese = language.Equals("zh", StringComparison.OrdinalIgnoreCase)
            || language.StartsWith("zh-", StringComparison.OrdinalIgnoreCase);
        return (chinese ? _chinese.Value : _english.Value)[name];
    }

    private static (MrtResourceManager Manager, ResourceMap Map)? LoadPri(string map)
    {
        try
        {
            string path = ResourceLoader.GetDefaultResourceFilePath();
            if (!File.Exists(path)) return null;
            var manager = new MrtResourceManager(path);
            return (manager, manager.MainResourceMap.GetSubtree(map));
        }
        catch (Exception error) when (error is COMException or FileNotFoundException)
        {
            // A managed host can run without an initialized Windows App Runtime.
        }

        return null;
    }

    private static string LanguageOverride()
    {
        try { return ApplicationLanguages.PrimaryLanguageOverride; }
        catch (Exception error) when (error is COMException or FileNotFoundException) { return ""; }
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
