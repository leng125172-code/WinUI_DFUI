using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GallerySecurityCodeTests
{
    [TestMethod]
    public void AccessMarkupCarriesEveryPolicyCombinationAndEscapesTheLabel()
    {
        foreach (string role in GallerySecurityCode.Roles)
        foreach (string mode in GallerySecurityCode.Modes)
        foreach (bool permission in new[] { false, true })
        foreach (bool disabled in new[] { false, true })
        {
            const string label = "保护 <A> & \"B\"";
            var root = XElement.Parse(GallerySecurityCode.AccessXaml(label, role, permission, mode, disabled));
            var button = root.Elements().Single(); var controls = XNamespace.Get("using:WinUI.DFUI.Controls");
            Assert.AreEqual(label, (string?)button.Attribute("Content"));
            Assert.AreEqual(role, (string?)button.Attribute(controls + "Access.RequiredRole"));
            Assert.AreEqual(mode, (string?)button.Attribute(controls + "Access.UnauthorizedMode"));
            Assert.AreEqual(permission ? "Parameters.Write" : null, (string?)button.Attribute(controls + "Access.RequiredPermission"));
            Assert.AreEqual(disabled ? "False" : null, (string?)button.Attribute("IsEnabled"));
            var loaded = XElement.Parse(GallerySecurityCode.AccessLoaderXaml(root.ToString()));
            Assert.AreEqual(disabled ? "False" : null, (string?)loaded.Elements().Single().Attribute("IsEnabled"));
            Assert.IsFalse(loaded.Descendants().Attributes().Any(a => a.Name.Namespace == controls));
            Assert.AreEqual("Protected", (string?)loaded.Elements().Single().Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Name"));
            Assert.AreEqual(label, (string?)loaded.Elements().Single().Attribute("Content"));
            var csharp = GallerySecurityCode.AccessCSharp(root.ToString(), role, permission, mode);
            StringAssert.Contains(csharp, "IsAuthorized(DfuiRole." + role + ", " + (permission ? "\"Parameters.Write\"" : "null") + ")");
            StringAssert.Contains(csharp, "Access.SetUnauthorizedMode(action, DfuiUnauthorizedMode." + mode + ");");
        }
    }
    [TestMethod]
    public void UnknownPolicyValuesAreRejectedBeforeMarkupCanBeLoaded()
    {
        foreach (string role in new[] { "None", "engineer", "Administrator\"", "" })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessXaml("Action", role, true, "Disable", false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessXaml("Action", "Engineer", true, "Hidden", false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessCSharp("<Grid/>", "None", false, "Disable"));
    }
    [TestMethod]
    public void EveryActualReviewStatusHasDistinctTranslationsAndFormatsOptionalIdentities()
    {
        var asm = typeof(GallerySecurityCodeTests).Assembly;
        using var source = new StreamReader(asm.GetManifestResourceStream("Gallery.ReviewContract.cs")!);
        var body = Regex.Match(source.ReadToEnd(), @"enum DfuiReAuthStatus\s*\{([^}]+)\}").Groups[1].Value;
        CollectionAssert.AreEquivalent(body.Split(',').Select(s => s.Trim()).ToArray(), GallerySecurityCode.ReviewStatuses.ToArray());
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = asm.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var text = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            Assert.AreEqual(9, GallerySecurityCode.ReviewStatuses.Select(s => text["Review" + s]).Distinct().Count());
            foreach (string status in GallerySecurityCode.ReviewStatuses)
                Assert.AreEqual(text["Review" + status], GallerySecurityCode.ReviewResult(k => text[k], status, null, " "));
            var result = GallerySecurityCode.ReviewResult(k => text[k], "Approved", "gallery-operator", "gallery-engineer");
            Assert.IsTrue(result.Contains(string.Format(text["ReviewOperator"], "gallery-operator"), StringComparison.Ordinal));
            Assert.IsTrue(result.Contains(string.Format(text["ReviewReviewer"], "gallery-engineer"), StringComparison.Ordinal));
        }
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.ReviewResult(k => k, "Unknown", null, null));
    }
}
