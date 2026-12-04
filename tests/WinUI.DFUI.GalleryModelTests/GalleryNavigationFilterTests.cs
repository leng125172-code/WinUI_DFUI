using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryNavigationFilterTests
{
    private static readonly IReadOnlyDictionary<string, string> Labels = ReadLabels();
    private static IReadOnlyDictionary<string, string> ReadLabels()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string locale in new[] { "zh-CN", "en-US" })
        {
            using var stream = typeof(GalleryNavigationFilterTests).Assembly.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            foreach (var item in XElement.Load(stream).Elements("data"))
            {
                string key = (string)item.Attribute("name")!;
                result[key] = result.GetValueOrDefault(key, "") + " " + item.Element("value")!.Value;
            }
        }
        return result;
    }

    [TestMethod]
    public void ClearingRestoresEveryEntryInTheEightOrderedSections()
    {
        foreach (string? query in new string?[] { null, "", "   " })
        {
            var sections = GalleryNavigationFilter.Create(query, key => Labels[key]);
            CollectionAssert.AreEqual(GalleryCatalog.Categories.ToArray(), sections.Select(s => s.Category).ToArray());
            CollectionAssert.AreEqual(GalleryCatalog.Entries.Select(e => e.Id).ToArray(), sections.SelectMany(s => s.Entries).Select(e => e.Id).ToArray());
        }
    }

    [TestMethod]
    public void ChineseEnglishAndAliasSearchKeepOnlyTheOwningSection()
    {
        foreach (string query in new[] { "表格", " DataTable ", "DATAGRID" })
        {
            var section = GalleryNavigationFilter.Create(query, key => Labels[key]).Single();
            Assert.AreEqual("Data", section.Category);
            Assert.AreEqual("table", section.Entries.Single().Id);
        }
        Assert.IsEmpty(GalleryNavigationFilter.Create("dfui-no-match-782", key => Labels[key]));
    }

    [TestMethod]
    public void SidebarIsNotTruncatedToTheSuggestionPopupLimit()
    {
        var sections = GalleryNavigationFilter.Create("Industrial", key => Labels[key]);
        var ids = sections.SelectMany(s => s.Entries).Select(e => e.Id).ToArray();
        Assert.IsGreaterThan(12, ids.Length);
        CollectionAssert.Contains(ids, "logs");
        Assert.IsTrue(sections.All(s => s.Entries.All(e => e.Category == s.Category)));
        CollectionAssert.AreEqual(GalleryCatalog.Search("Industrial", null, key => Labels[key]).Select(e => e.Id).ToArray(), ids);
    }

    [TestMethod]
    public void MultiCategoryMatchesRemainOrderedAndReadOnlyAcrossQueries()
    {
        var before = GalleryNavigationFilter.Create("HMI", key => Labels[key]);
        Assert.IsTrue(before.SelectMany(s => s.Entries).All(e => e.Category == "Hmi" || e.Id == "getting-started"));
        var all = GalleryNavigationFilter.Create(null, key => Labels[key]);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryNavigationSection>)all).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryEntry>)all[0].Entries).Clear());
        Assert.AreEqual("metric", before[0].Entries[0].Id);
        Assert.IsFalse(string.IsNullOrWhiteSpace(Labels["SearchNoResults"]));
    }
}
