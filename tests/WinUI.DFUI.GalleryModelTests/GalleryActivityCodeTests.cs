using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryActivityCodeTests
{
    [TestMethod]
    public void LivePropertiesPreserveMarkupAndCanBeChangedRepeatedly()
    {
        const string markup = "<c:IndustrialNotificationCenter xmlns:c=\"using:WinUI.DFUI.Controls\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Name=\"Sample\" Height=\"300\" IsEnabled=\"False\"/>";
        var first = GalleryActivityCode.Xaml(markup, "notifications", false, 3);
        var second = GalleryActivityCode.Xaml(first, "notifications", true, 3);
        var root = XElement.Parse(second);
        Assert.AreEqual("True", (string?)root.Attribute("IncludeHistory"));
        Assert.AreEqual("False", (string?)XElement.Parse(first).Attribute("IncludeHistory"));
        Assert.AreEqual("False", (string?)root.Attribute("IsEnabled"));
        Assert.AreEqual("Sample", (string?)root.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml")));
        Assert.AreEqual("using:WinUI.DFUI.Controls", root.Name.NamespaceName);
    }

    [TestMethod]
    public void TaskLimitsUseTheSameIntegersInMarkupAndRejectInvalidInput()
    {
        foreach (int maximum in new[] { 1, 3, 10 })
            Assert.AreEqual(maximum, (int)XElement.Parse(GalleryActivityCode.Xaml("<IndustrialTaskPanel/>", "tasks", true, maximum)).Attribute("MaximumItems")!);
        foreach (int maximum in new[] { 0, -1, 11, int.MaxValue })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryActivityCode.Xaml("<IndustrialTaskPanel/>", "tasks", true, maximum));
        Assert.ThrowsExactly<ArgumentException>(() => GalleryActivityCode.Xaml("<TextBlock/>", "other", true, 3));
    }

    [TestMethod]
    public void EveryActualNotificationStatusAndTaskAdmissionHasBothTranslations()
    {
        var asm = typeof(GalleryActivityCodeTests).Assembly;
        using var source = new StreamReader(asm.GetManifestResourceStream("Gallery.NotificationContract.cs")!);
        var body = Regex.Match(source.ReadToEnd(), @"enum DfuiNotificationStatus\s*\{([^}]+)\}").Groups[1].Value;
        CollectionAssert.AreEquivalent(body.Split(',').Select(s => s.Trim()).ToArray(), GalleryActivityCode.NotificationStatuses.ToArray());
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = asm.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var labels = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            foreach (string status in GalleryActivityCode.NotificationStatuses) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["Notification" + status]));
            Assert.AreEqual(GalleryActivityCode.NotificationStatuses.Count, GalleryActivityCode.NotificationStatuses.Select(s => labels["Notification" + s]).Distinct().Count());
            Assert.IsTrue(string.Format(labels["TaskSubmitted"], "execution-42").Contains("execution-42", StringComparison.Ordinal));
        }
    }
}
