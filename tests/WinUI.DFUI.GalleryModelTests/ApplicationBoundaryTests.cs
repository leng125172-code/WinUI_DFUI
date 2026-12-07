using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class ApplicationBoundaryTests
{
    private static string Read(string name)
    {
        using var reader = new StreamReader(typeof(ApplicationBoundaryTests).Assembly.GetManifestResourceStream("Boundaries." + name)!);
        return reader.ReadToEnd();
    }

    [TestMethod]
    public void BusinessDemoAndGalleryDoNotCompileEachOthersSourcesOrResources()
    {
        foreach (var (name, other) in new[] { ("Demo", "WinUI.DFUI.Gallery"), ("Gallery", "WinUI.DFUI.Demo") })
        {
            var project = XElement.Parse(Read(name + ".csproj"));
            foreach (var item in project.Descendants().Where(x => x.Name.LocalName is "Compile" or "Page" or "EmbeddedResource" or "ProjectReference"))
                Assert.IsFalse(((string?)item.Attribute("Include"))?.Contains(other, StringComparison.Ordinal) == true, item.ToString());
        }
    }

    [TestMethod]
    public void BusinessDemoNavigationOnlyExposesWholeMachineWorkflows()
    {
        var routes = XElement.Parse(Read("Demo.xaml")).Descendants()
            .Where(x => x.Name.LocalName == "IndustrialNavigationRailItem")
            .Select(x => (string?)x.Attribute("RouteKey")).ToArray();
        CollectionAssert.AreEqual(new[] { "Overview", "Stations", "Notices", "Tasks", "Settings" }, routes);
        string module = Read("Demo.Module.cs");
        Assert.IsFalse(module.Contains("GalleryPage", StringComparison.Ordinal));
        Assert.IsFalse(module.Contains("ControlLab", StringComparison.Ordinal));
        foreach (string page in new[] { "OverviewPage", "StationsPage", "NoticesPage", "NoticeDetailPage", "TasksPage", "TaskDetailPage", "SettingsPage" })
            StringAssert.Contains(module, "AddDfuiPage<" + page);
    }
}
