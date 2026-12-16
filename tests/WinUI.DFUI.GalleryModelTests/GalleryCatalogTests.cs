using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryCatalogTests
{
    private static IReadOnlyDictionary<string, string> Labels(string language)
    {
        using var stream = typeof(GalleryCatalogTests).Assembly.GetManifestResourceStream("Gallery." + language + ".resw")!;
        return XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
    }
    private static string SearchText(string key) => Labels("zh-CN")[key] + " " + Labels("en-US")[key];

    [TestMethod]
    public void ExactlyEightCategoriesAndEveryEntryHasBilingualContent()
    {
        CollectionAssert.AreEquivalent(new[] { "Input", "Navigation", "Data", "Hmi", "Feedback", "Security", "Storage", "Start" }, GalleryCatalog.Categories.ToArray());
        Assert.AreEqual(GalleryCatalog.Entries.Count, GalleryCatalog.Entries.Select(e => e.Id).Distinct().Count());
        foreach (string lang in new[] { "zh-CN", "en-US" })
        {
            var labels = Labels(lang);
            foreach (string category in GalleryCatalog.Categories)
            { Assert.IsTrue(labels.ContainsKey("Category_" + category)); Assert.IsTrue(GalleryCatalog.Entries.Any(e => e.Category == category)); }
            foreach (var e in GalleryCatalog.Entries)
            {
                CollectionAssert.Contains(GalleryCatalog.Categories.ToArray(), e.Category);
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[e.TitleKey]));
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[e.DescriptionKey]));
            }
        }
    }

    [TestMethod]
    public void AllShippedPublicControlsHaveAnEntryOrAnOwningSample()
    {
        var asm = typeof(GalleryCatalogTests).Assembly;
        var bases = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Source.", StringComparison.Ordinal)))
        {
            using var stream = asm.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            foreach (Match m in Regex.Matches(reader.ReadToEnd(), @"public\s+(?:(?:sealed|partial|abstract)\s+)*class\s+(\w+)\s*:\s*(\w+)"))
                bases.Add(m.Groups[1].Value, m.Groups[2].Value);
        }
        var types = bases.Keys.Where(name =>
        {
            string root = name;
            while (bases.TryGetValue(root, out string? parent)) root = parent;
            return root is "Control" or "ContentControl" or "Button" or "ButtonBase" or "UserControl";
        }).ToArray();
        Assert.IsGreaterThan(30, types.Length);
        foreach (string type in types) Assert.IsTrue(GalleryCatalog.Search(type, null, SearchText).Count > 0, type);
    }

    [TestMethod]
    public void SearchFindsChineseEnglishAliasesAndServices()
    {
        foreach (var (query, id) in new[] { ("表格", "table"), ("DATATABLE", "table"), ("小键盘", "numpad"), ("二次复核", "reauth"), ("IndustrialLedCell", "leds"), ("dfui-workbench", "getting-started"), ("WritableOptions", "configuration") })
            Assert.AreEqual(id, GalleryCatalog.Search("  " + query + " ", null, SearchText).Single().Id, query);
        Assert.AreEqual(0, GalleryCatalog.Search("表格", "Security", SearchText).Count);
        Assert.AreEqual(0, GalleryCatalog.Search("no-such-control", null, SearchText).Count);
    }

    [TestMethod]
    public void SearchIsCultureIndependentAndDoesNotMutateCatalog()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.AreEqual("numpad", GalleryCatalog.Search("INDUSTRIALNUMPAD", null, SearchText).Single().Id);
            Assert.AreEqual(GalleryCatalog.Entries.Count, GalleryCatalog.Search(null, null, SearchText).Count);
            Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryEntry>)GalleryCatalog.Entries).Clear());
            Assert.AreEqual("communication-simulation", GalleryCatalog.Find("communication").Route);
            Assert.IsTrue(GalleryCatalog.Entries.Where(entry => entry.Id != "communication").All(entry => entry.Route == "sample"));
            Assert.ThrowsExactly<KeyNotFoundException>(() => GalleryCatalog.Find("unknown"));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
    [TestMethod]
    public void EveryServiceActionAndDialogOutcomeIsLocalized()
    {
        foreach (string language in new[] { "zh-CN", "en-US" })
        {
            var labels = Labels(language);
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["ServiceIntegerRequired"]));
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Appearance"]));
            Assert.IsFalse(string.IsNullOrWhiteSpace(labels["ThemeLabel"]));
            foreach (string id in new[] { "dialogs", "configuration", "sqlite" })
            foreach (string action in GalleryServiceActions.For(id)) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Action" + action]));
            foreach (string status in new[] { "Accepted", "Dismissed", "QueueFull", "WindowClosed" }) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Dialog" + status]));
        }
    }
}
