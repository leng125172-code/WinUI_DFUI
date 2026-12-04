using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryTableTests
{
    [TestMethod]
    public void PressureUsesNumericOrderAndStableIdsForTies()
    {
        CollectionAssert.AreEqual(new double[] { 5, 9, 12, 28, 35, 42, 75, 100 }, GalleryTableData.Query("", "Pressure", false).Select(r => r.Pressure).ToArray());
        CollectionAssert.AreEqual(new double[] { 100, 75, 42, 35, 28, 12, 9, 5 }, GalleryTableData.Query("", "Pressure", true).Select(r => r.Pressure).ToArray());
        var same = new[] { new GalleryTableItem("B", "TEST", 35, "READY"), new GalleryTableItem("A", "TEST", 35, "READY") };
        foreach (bool descending in new[] { false, true })
            CollectionAssert.AreEqual(new[] { "A", "B" }, GalleryTableData.Query("", "Pressure", descending, same).Select(r => r.Id).ToArray());
    }
    [TestMethod]
    public void FilteringIsCultureIndependentAndDoesNotMutateSamples()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.AreEqual("LINE-A", GalleryTableData.Query("  line-a ", "Id", false).Single().Id);
            Assert.AreEqual(3, GalleryTableData.Query("assembly", "Id", false).Count);
            Assert.AreEqual(2, GalleryTableData.Query("offline", "Id", false).Count);
            Assert.AreEqual(0, GalleryTableData.Query("no-such-device", "Id", false).Count);
            Assert.AreEqual(8, GalleryTableData.Query(" ", "Id", false).Count);
            Assert.ThrowsExactly<NotSupportedException>(() => ((IList<GalleryTableItem>)GalleryTableData.Rows).Clear());
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }
    [TestMethod]
    public void FourColumnsCarryCurrentWidthsPermissionsAndBindingPaths()
    {
        var options = new GalleryTableOptions(CanSort: false, CanResize: false, IdWidth: 193.5, SortKey: "Pressure", Descending: true);
        var root = XElement.Parse(GalleryTableCode.Xaml(options, "Busy", key => key + " & \"label\""));
        var columns = root.Descendants().Where(e => e.Name.LocalName == "IndustrialTableColumn").ToArray();
        CollectionAssert.AreEqual(new[] { "Id", "Area", "Pressure", "Status" }, columns.Select(e => (string)e.Attribute("Key")!).ToArray());
        Assert.AreEqual("193.5", (string?)columns[0].Attribute("Width"));
        Assert.IsTrue(columns.All(c => (string?)c.Attribute("CanSort") == "False" && (string?)c.Attribute("CanResize") == "False"));
        Assert.IsTrue(root.Descendants().Any(e => (string?)e.Attribute("Text") == "{Binding PressureText}"));
        Assert.AreEqual("Busy", (string?)root.Attribute("State"));
        Assert.AreEqual("Pressure", (string?)root.Attribute("SortKey"));
        Assert.AreEqual("True", (string?)root.Attribute("IsSortDescending"));
    }
    [TestMethod]
    public void BothLanguagesProvideAllActualTableLabels()
    {
        foreach (string language in new[] { "en-US", "zh-CN" })
        {
            using var stream = typeof(GalleryTableTests).Assembly.GetManifestResourceStream("Gallery." + language + ".resw")!;
            var labels = XElement.Load(stream).Elements("data").ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")!.Value);
            var markup = XElement.Parse(GalleryTableCode.Xaml(new(), "Default", key => labels[key]));
            foreach (string key in new[] { "TableFilter", "TableSorting", "TableResizing", "TableWidth", "TableHint", "TableCount" })
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[key]));
            Assert.AreEqual(labels["TableGuide"], (string?)markup.Attribute("Description"));
            Assert.AreEqual(4, markup.Descendants().Count(e => e.Name.LocalName == "IndustrialTableColumn"));
        }
    }
    [TestMethod]
    public void InvalidWidthsCannotCreateAnUnrunnableExample()
    {
        foreach (double width in new[] { double.NaN, double.PositiveInfinity, 95, 361 })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryTableCode.Xaml(new(IdWidth: width), "Default", x => x));
        Assert.AreEqual("False", (string?)XElement.Parse(GalleryTableCode.Xaml(new(), "Disabled", x => x)).Attribute("IsEnabled"));
    }
    [TestMethod]
    public void CopyContainsTheActualQueryAndLifetimeCodeAndEscapesFilter()
    {
        const string filter = "A\"\\\n测试";
        string code = GalleryTableCode.CSharp(GalleryTableCode.Xaml(new(), "Default", x => x), filter);
        StringAssert.Contains(code, "GalleryTableData.Query(Filter, View.SortKey, View.IsSortDescending)");
        StringAssert.Contains(code, "View.SortRequested -= OnSort;");
        StringAssert.Contains(code, "[Microsoft.UI.Xaml.Data.Bindable]");
        StringAssert.Contains(code, "public sealed class GalleryTablePreview");
        StringAssert.Contains(code, "new GalleryTablePreview(markup, " + JsonSerializer.Serialize(filter) + ")");
        Assert.IsFalse(code.Contains("namespace WinUI.DFUI.Gallery.Models", StringComparison.Ordinal));
    }
}
