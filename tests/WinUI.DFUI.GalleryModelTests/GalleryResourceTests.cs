using System.Xml.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryResourceTests
{
    [TestMethod]
    public void EveryFrameworkResourceReferenceExistsInShippedTheme()
    {
        var asm = typeof(GalleryResourceTests).Assembly;
        string Read(string name) { using var stream = asm.GetManifestResourceStream(name)!; using var reader = new StreamReader(stream); return reader.ReadToEnd(); }
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Theme.", StringComparison.Ordinal)))
        foreach (Match m in Regex.Matches(Read(name), "x:Key=\"([^\"]+)\"")) keys.Add(m.Groups[1].Value);
        Assert.IsGreaterThan(100, keys.Count);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Xaml.", StringComparison.Ordinal)))
        foreach (Match m in Regex.Matches(Read(name), @"\{(?:ThemeResource|StaticResource)\s+(Df\w+)\}"))
            Assert.IsTrue(keys.Contains(m.Groups[1].Value), name + ": " + m.Groups[1].Value);
    }

    [TestMethod]
    public void EveryLexerTokenHasLightAndDarkPresentationResources()
    {
        var asm = typeof(GalleryResourceTests).Assembly;
        using var stream = asm.GetManifestResourceStream("Gallery.Xaml.App.xaml")!;
        var doc = XDocument.Load(stream); XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
        foreach (string theme in new[] { "Light", "Dark" })
        {
            var dictionary = doc.Descendants().Single(e => (string?)e.Attribute(xaml + "Key") == theme);
            var keys = dictionary.Elements().Select(e => (string?)e.Attribute(xaml + "Key")).ToHashSet();
            foreach (var kind in Enum.GetValues<WinUI.DFUI.Gallery.Code.CodeTokenKind>()) Assert.IsTrue(keys.Contains("Code" + kind));
        }
    }
}
