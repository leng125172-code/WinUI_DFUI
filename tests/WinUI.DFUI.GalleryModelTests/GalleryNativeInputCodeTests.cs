using System.Reflection;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryNativeInputCodeTests
{
    [TestMethod]
    public void BothLanguagesAreExplicitInTheCopyableInputSample()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var strings = XDocument.Load(stream).Root!.Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            var toggle = ParseToggle(strings["ToggleOn"], strings["ToggleOff"]);
            Assert.AreEqual(locale == "en-US" ? "On" : "开", (string?)toggle.Attribute("OnContent"));
            Assert.AreEqual(locale == "en-US" ? "Off" : "关", (string?)toggle.Attribute("OffContent"));
        }
    }

    [TestMethod]
    public void TranslatedLabelsRoundTripXmlAttributeCharacters()
    {
        const string on = "On & \"ready\" <enabled>", off = "Off 'paused' >";
        var toggle = ParseToggle(on, off);
        Assert.AreEqual(on, (string?)toggle.Attribute("OnContent"));
        Assert.AreEqual(off, (string?)toggle.Attribute("OffContent"));
    }

    private static XElement ParseToggle(string on, string off) =>
        XElement.Parse("<Grid xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + GalleryNativeInputCode.Xaml(on, off) + "</Grid>")
            .Descendants("ToggleSwitch").Single();
}
