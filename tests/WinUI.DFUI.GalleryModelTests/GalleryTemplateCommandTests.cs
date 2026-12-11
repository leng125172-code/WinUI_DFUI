using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using System.Xml.Linq;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryTemplateCommandTests
{
    [TestMethod]
    public void StarterDefaultAndFullOptionsProduceSupportedParameters()
    {
        var minimal = new GalleryTemplateCommand();
        Assert.AreEqual("dotnet new dfui-app -n MyApp -o MyApp --dfui-version 2.2.0", minimal.CreateCommand);
        Assert.AreEqual("dotnet new install \".\\packages\\WinUI.DFUI.Templates.2.2.0.nupkg\"", minimal.InstallCommand);
        var full = minimal with { Name = "Plant.Console", WithSqlite = true, WithHmi = true, DemoAuth = true };
        Assert.AreEqual("dotnet new dfui-app -n Plant.Console -o Plant.Console --dfui-version 2.2.0 --with-sqlite --with-hmi --demo-auth", full.CreateCommand);
        Assert.IsFalse(full.CreateCommand.Contains("--with-auth", StringComparison.Ordinal));
    }
    [TestMethod]
    public void WorkbenchHasExplicitAuthChoiceAndNoStarterDemoAuthFlag()
    {
        var command = new GalleryTemplateCommand(Template: GalleryTemplate.Workbench, DemoAuth: true);
        Assert.IsTrue(command.CreateCommand.EndsWith("--with-auth true", StringComparison.Ordinal));
        Assert.IsFalse(command.CreateCommand.Contains("--demo-auth", StringComparison.Ordinal));
        Assert.IsTrue((command with { WithAuth = false }).CreateCommand.EndsWith("--with-auth false", StringComparison.Ordinal));
    }
    [TestMethod]
    public void PrereleaseVersionIsPreserved()
    {
        var command = new GalleryTemplateCommand(Version: "2.2.0-preview.1+build.7");
        StringAssert.Contains(command.InstallCommand, "WinUI.DFUI.Templates.2.2.0.nupkg");
        StringAssert.Contains(command.CreateCommand, "--dfui-version 2.2.0-preview.1+build.7");
    }
    [TestMethod]
    public void InvalidNamesAndVersionsCannotProduceCopyableCommands()
    {
        foreach (string name in new[] { "", "a b", "a;echo", "a\nb", "$(process)", "../a", "-option", new string('a', 81) })
            Assert.ThrowsExactly<ArgumentException>(() => _ = new GalleryTemplateCommand(Name: name).CreateCommand);
        foreach (string version in new[] { "", "latest", "2.0", "2.0.0;echo", "2.0.0\n", "2.0.0-preview..1", "٢.٠.٠" })
        {
            Assert.ThrowsExactly<ArgumentException>(() => _ = new GalleryTemplateCommand(Version: version).InstallCommand);
        }
    }
    [TestMethod]
    public void BothDeliveredDefinitionsAreAvailable()
    {
        Assert.IsTrue(new GalleryTemplateCommand().IsAvailable);
        Assert.IsTrue(new GalleryTemplateCommand(Template: GalleryTemplate.Workbench).IsAvailable);
    }
    [TestMethod]
    public void CompatibleOldLibraryDoesNotSelectAnOldTemplatePackage()
    {
        var command = new GalleryTemplateCommand(Template: GalleryTemplate.Workbench, Version: "2.0.0");
        StringAssert.Contains(command.InstallCommand, "Templates.2.2.0.nupkg");
        StringAssert.Contains(command.CreateCommand, "dfui-workbench");
        StringAssert.Contains(command.CreateCommand, "--dfui-version 2.0.0");
    }
    [TestMethod]
    public void PackedDefinitionsAndGalleryUseTheSameDeliveryVersion()
    {
        string Read(string name)
        {
            using var stream = typeof(GalleryTemplateCommandTests).Assembly.GetManifestResourceStream("TemplateVersions." + name)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
        var version = XElement.Parse(Read("Build.props")).Descendants("DfuiPackageVersion").Single().Value;
        Assert.AreEqual(GalleryTemplateCommand.TemplatePackageVersion, version);
        Assert.AreEqual(version, new GalleryTemplateCommand().Version);
        foreach (var template in new[] { "dfui-app", "dfui-workbench" })
        {
            using var definition = JsonDocument.Parse(Read(template + ".json"));
            Assert.AreEqual(template, definition.RootElement.GetProperty("shortName").GetString());
            var symbols = definition.RootElement.GetProperty("symbols");
            Assert.AreEqual(version, symbols.GetProperty("dfui-version").GetProperty("defaultValue").GetString());
            Assert.AreEqual("false", symbols.GetProperty("with-communication").GetProperty("defaultValue").GetString());
            Assert.AreEqual("0.0.0-sdkpreview", symbols.GetProperty("communication-version").GetProperty("defaultValue").GetString());
        }
    }
    [TestMethod]
    public void ActionsAreWindowScopedAndCollectionsCannotBeMutated()
    {
        CollectionAssert.Contains(GalleryServiceActions.For("dialogs").ToArray(), "Folder");
        CollectionAssert.Contains(GalleryServiceActions.For("sqlite").ToArray(), "SqliteAudit");
        Assert.AreEqual(0, GalleryServiceActions.For("gauge").Count);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)GalleryServiceActions.For("dialogs")).Clear());
    }
}
