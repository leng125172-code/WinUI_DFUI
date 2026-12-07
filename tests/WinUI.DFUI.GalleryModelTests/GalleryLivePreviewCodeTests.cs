using System.Globalization;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryLivePreviewCodeTests
{
    [TestMethod]
    public void AllSemanticStatesAndDisabledModesReachTheActualControls()
    {
        foreach (string entry in new[] { "metric", "status", "feedback", "gauge" })
        foreach (string status in GalleryLivePreviewCode.Statuses)
        foreach (bool disabled in new[] { false, true })
        {
            var root = XElement.Parse(GalleryLivePreviewCode.Xaml(entry, new(Status: status, ShowAccent: false), disabled));
            var controls = root.Descendants().Where(e => e.Name.LocalName != "StackPanel").ToList();
            Assert.AreEqual(entry == "feedback" ? 2 : 1, controls.Count);
            foreach (var control in controls) Assert.AreEqual(disabled ? "False" : null, (string?)control.Attribute("IsEnabled"));
            if (entry is "metric" or "status") Assert.AreEqual(status, (string?)controls[0].Attribute("Status"));
            if (entry == "metric") Assert.AreEqual("False", (string?)controls[0].Attribute("ShowAccent"));
            Assert.IsNull(root.Attribute("IsEnabled"), "Grid has no IsEnabled property.");
        }
    }

    [TestMethod]
    public void TextSurvivesXmlWhitespaceAndMarkupExtensionEscaping()
    {
        foreach (string text in new[] { "<A> & \"B\" 'C'", "{Binding Secret}", "{}", "{x:Null}", "甲\t乙\r\n丙", "" })
        {
            var root = XElement.Parse(GalleryLivePreviewCode.Xaml("metric", new(Label: text, TextValue: text, Unit: text), false));
            foreach (string attribute in new[] { "Title", "Value", "Unit" })
                Assert.AreEqual((text.StartsWith('{') ? "{}" : "") + text, root.Elements().Single().Attribute(attribute)!.Value);
        }
    }

    [TestMethod]
    public void FeedbackChoicesAndGaugeUnavailableReadingRemainReproducibleAcrossCultures()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (string severity in GalleryLivePreviewCode.Severities)
            foreach (bool open in new[] { false, true })
            foreach (bool indeterminate in new[] { false, true })
            {
                var root = XElement.Parse(GalleryLivePreviewCode.Xaml("feedback", new(Progress: 42.5, Severity: severity, IsOpen: open, IsIndeterminate: indeterminate), false));
                var progress = root.Descendants().Single(e => e.Name.LocalName == "ProgressBar");
                var info = root.Descendants().Single(e => e.Name.LocalName == "InfoBar");
                Assert.AreEqual("42.5", (string?)progress.Attribute("Value"));
                Assert.AreEqual(indeterminate.ToString(), (string?)progress.Attribute("IsIndeterminate"));
                Assert.AreEqual(open.ToString(), (string?)info.Attribute("IsOpen"));
                Assert.AreEqual("False", (string?)info.Attribute("IsClosable"));
                Assert.AreEqual(severity, (string?)info.Attribute("Severity"));
            }
            foreach (string mode in GalleryLivePreviewCode.GaugeModes)
            foreach (double value in new[] { 0, 35.5, 65, 90, 100, double.NaN })
            {
                var gauge = XElement.Parse(GalleryLivePreviewCode.Xaml("gauge", new(GaugeMode: mode, GaugeValue: value), false)).Elements().Single();
                Assert.AreEqual(mode, (string?)gauge.Attribute("Mode"));
                Assert.AreEqual(value.ToString("R", CultureInfo.InvariantCulture), (string?)gauge.Attribute("Value"));
                Assert.AreEqual("60", (string?)gauge.Attribute("WarningThreshold"));
                Assert.AreEqual("80", (string?)gauge.Attribute("FaultThreshold"));
            }
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    [TestMethod]
    public void InvalidOptionsAreRejectedInsteadOfSilentlyProducingBrokenCode()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryLivePreviewCode.Xaml("unknown", new(), false));
        foreach (var options in new GalleryLivePreviewOptions[] { new(Status: "Unknown"), new(Severity: "Fault"), new(GaugeMode: "Liquid"),
            new(Progress: double.NaN), new(Progress: -1), new(Progress: 101), new(GaugeValue: double.PositiveInfinity) })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryLivePreviewCode.Xaml("metric", options, false));
    }

    [TestMethod]
    public void CopyableCSharpUsesLosslessRawStringDelimiters()
    {
        foreach (string xaml in new[] { GalleryLivePreviewCode.Xaml("metric", new(Label: "中文"), false), "<Grid Tag='\"\"\"\"'/>" })
        {
            var code = GalleryLivePreviewCode.CSharp(xaml);
            string delimiter = code.Split('\n')[4];
            Assert.IsTrue(delimiter.Length >= 3 && delimiter.All(c => c == '"'));
            StringAssert.EndsWith(code, delimiter + ");");
            Assert.AreEqual(xaml, code[(code.IndexOf(delimiter, StringComparison.Ordinal) + delimiter.Length + 1)..^(delimiter.Length + 3)]);
        }
    }
}
