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
    public void GalleryCommunicationPageIsExplicitlySimulatedReadOnlyAndPackageConsumable()
    {
        var project = XElement.Parse(Read("Gallery.csproj"));
        foreach (string id in new[]
        {
            "WinUI.DFUI.Communication.Abstractions", "WinUI.DFUI.Communication",
            "WinUI.DFUI.Communication.Simulator", "WinUI.DFUI.Communication.DfuiBridge"
        })
        {
            Assert.IsTrue(project.Descendants().Any(item => item.Name.LocalName == "PackageReference" &&
                (string?)item.Attribute("Include") == id &&
                ((string?)item.Attribute("Condition"))?.Contains("DfuiFromPackage", StringComparison.Ordinal) == true), id);
        }
        string source = Read("Gallery.CommunicationSimulation.cs");
        StringAssert.Contains(source, "allowWrites: false");
        StringAssert.Contains(source, "options.EnableWrites = false");
        StringAssert.Contains(source, "explicit-simulation");
        Assert.IsFalse(source.Contains("TcpClient(", StringComparison.Ordinal));
        Assert.IsFalse(source.Contains("SerialPort(", StringComparison.Ordinal));
        string xaml = Read("Gallery.CommunicationPage.xaml");
        StringAssert.Contains(xaml, "CommunicationSimulationNotice");
        StringAssert.Contains(xaml, "CommunicationSimulateDisconnect");
    }

    [TestMethod]
    public void BusinessDemoCommunicationPageIsExplicitOptInNoAutoConnectAndPackageConsumable()
    {
        var project = XElement.Parse(Read("Demo.csproj"));
        foreach (string id in new[]
        {
            "WinUI.DFUI.Communication.Abstractions", "WinUI.DFUI.Communication",
            "WinUI.DFUI.Communication.Simulator", "WinUI.DFUI.Communication.DfuiBridge"
        })
        {
            Assert.IsTrue(project.Descendants().Any(item => item.Name.LocalName == "PackageReference" &&
                (string?)item.Attribute("Include") == id &&
                ((string?)item.Attribute("Condition"))?.Contains("DfuiDemoCommunication", StringComparison.Ordinal) == true &&
                ((string?)item.Attribute("Condition"))?.Contains("DfuiFromPackage", StringComparison.Ordinal) == true), id);
        }
        Assert.IsTrue(project.Descendants().Any(item => item.Name.LocalName == "DefineConstants" &&
            item.Value.Contains("DFUI_DEMO_COMMUNICATION", StringComparison.Ordinal) &&
            ((string?)item.Parent?.Attribute("Condition"))?.Contains("DfuiDemoCommunication", StringComparison.Ordinal) == true));

        string source = Read("Demo.CommunicationService.cs");
        StringAssert.Contains(source, "allowWrites: false");
        StringAssert.Contains(source, "options.EnableWrites = false");
        StringAssert.Contains(source, "explicit-demo-simulation");
        StringAssert.Contains(source, "internal async Task ConnectAsync");
        string page = Read("Demo.CommunicationPage.xaml");
        string pageCode = Read("Demo.CommunicationPage.xaml.cs");
        StringAssert.Contains(pageCode, "if (!RecordAudit(action, detail))");
        Assert.IsFalse(source.Contains("TcpClient(", StringComparison.Ordinal));
        Assert.IsFalse(source.Contains("SerialPort(", StringComparison.Ordinal));
        string navigation = Read("Demo.CommunicationNavigation.cs");
        StringAssert.Contains(navigation, "NavRail.MenuItems.Insert");
        StringAssert.Contains(navigation, "WorkbenchRoutes.Communication");
        StringAssert.Contains(page, "DemoCommunicationBoundaryNotice");
        StringAssert.Contains(page, "DemoCommunicationConnect");
        StringAssert.Contains(page, "DemoCommunicationDisconnect");
        StringAssert.Contains(page, "DemoCommunicationReconnect");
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
