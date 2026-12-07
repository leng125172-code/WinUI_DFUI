using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryPresentationTests
{
    [TestMethod]
    public void EveryCardHasACategoryIconAndEveryNativePresetIsExplicit()
    {
        Assert.AreEqual(8, GalleryCatalog.Entries.Select(e => e.Glyph).Distinct().Count());
        Assert.IsTrue(GalleryCatalog.Entries.All(e => e.Glyph.Length == 1));
        string input = "<Grid xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" + GalleryNativeInputCode.Xaml("On", "Off") + "</Grid>";
        foreach (var control in XElement.Parse(input).Descendants().Where(e => e.Name.LocalName is "TextBox" or "NumberBox" or "ToggleSwitch" or "CheckBox" or "ComboBox"))
            Assert.AreEqual("{StaticResource Df" + control.Name.LocalName + "}", (string?)control.Attribute("Style"));
        var feedback = XElement.Parse(GalleryLivePreviewCode.Xaml("feedback", new(), false));
        foreach (var control in feedback.Descendants().Where(e => e.Name.LocalName is "ProgressBar" or "InfoBar"))
            Assert.AreEqual("{StaticResource Df" + control.Name.LocalName + "}", (string?)control.Attribute("Style"));
    }

    [TestMethod]
    public void CopyableParameterExampleIncludesSharedAdapterAndEveryLocalizedLabel()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = typeof(GalleryPresentationTests).Assembly.GetManifestResourceStream("Gallery.Samples." + locale + ".resw")!;
            var text = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            foreach (string key in GalleryParameterCode.LabelKeys) Assert.IsFalse(string.IsNullOrWhiteSpace(text[key]));
            string code = GalleryParameterCode.CSharp(k => text[k]);
            StringAssert.Contains(code, "namespace DfuiParameterExample;");
            StringAssert.Contains(code, "key => Labels[key]");
            StringAssert.Contains(code, "session.ReadAsync().WaitAsync(token)");
            StringAssert.Contains(code, "session.Dispose()");
            foreach (string key in GalleryParameterCode.LabelKeys) StringAssert.Contains(code, System.Text.Json.JsonSerializer.Serialize(text[key]));
        }
    }
}
