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
    private readonly Lazy<IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>> _catalogs;

    public DfuiStringCatalog(Assembly assembly)
    {
        _resources = new(() => LoadPri(assembly.GetName().Name + "/Resources"));
        _catalogs = new(() => ReadEmbedded(assembly));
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
        var catalogs = _catalogs.Value;
        if (catalogs.TryGetValue(language, out var exact) && exact.TryGetValue(name, out var value))
            return value;
        string neutral = language.Split('-')[0];
        foreach (var (tag, entries) in catalogs)
            if (tag.Split('-')[0].Equals(neutral, StringComparison.OrdinalIgnoreCase)
                && entries.TryGetValue(name, out value)) return value;
        if (catalogs.TryGetValue("en-US", out var english) && english.TryGetValue(name, out value))
            return value;
        foreach (var entries in catalogs.Values)
            if (entries.TryGetValue(name, out value)) return value;
        throw new MissingManifestResourceException($"Missing DFUI string '{name}' in {nameof(DfuiStringCatalog)}.");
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

    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> ReadEmbedded(Assembly assembly)
    {
        const string prefix = "Dfui.Strings.";
        var catalogs = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".resw", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(name => name[prefix.Length..^5], name =>
            {
                using Stream stream = assembly.GetManifestResourceStream(name)!;
                return (IReadOnlyDictionary<string, string>)XElement.Load(stream).Elements("data")
                    .ToDictionary(entry => entry.Attribute("name")!.Value, entry => entry.Element("value")!.Value);
            }, StringComparer.OrdinalIgnoreCase);
        if (catalogs.Count == 0)
            throw new MissingManifestResourceException(assembly.GetName().Name + ": " + prefix + "*.resw");
        return catalogs;
    }
}
