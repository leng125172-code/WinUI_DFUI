using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryTemplateCommandTests
{
    [TestMethod]
    public void StarterDefaultAndFullOptionsProduceSupportedParameters()
    {
        var minimal = new GalleryTemplateCommand();
        Assert.AreEqual("dotnet new dfui-app -n MyApp --dfui-version 2.0.0", minimal.CreateCommand);
        Assert.AreEqual("dotnet new install WinUI.DFUI.Templates::2.0.0", minimal.InstallCommand);
        var full = minimal with { Name = "Plant.Console", WithSqlite = true, WithHmi = true, DemoAuth = true };
        Assert.AreEqual("dotnet new dfui-app -n Plant.Console --dfui-version 2.0.0 --with-sqlite --with-hmi --demo-auth", full.CreateCommand);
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
        var command = new GalleryTemplateCommand(Version: "2.1.0-preview.1+build.7");
        StringAssert.Contains(command.InstallCommand, "::2.1.0-preview.1+build.7");
        StringAssert.Contains(command.CreateCommand, "--dfui-version 2.1.0-preview.1+build.7");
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
    public void AvailabilityDoesNotAdvertiseAnUndeliveredTemplate()
    {
        Assert.IsTrue(new GalleryTemplateCommand().IsAvailable);
        Assert.IsFalse(new GalleryTemplateCommand(Template: GalleryTemplate.Workbench).IsAvailable);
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
