// ============================================================================
// 文件名称 / File Name   : GalleryTemplateCommandTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryTemplateCommand 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryTemplateCommand.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对命令执行与状态回报。
//                          Checks command execution and status using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using System.Xml.Linq;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryTemplateCommand 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryTemplateCommand.</para>
/// </summary>
[TestClass]
public sealed class GalleryTemplateCommandTests
{
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 的场景 StarterDefaultAndFullOptionsProduceSupportedParameters，核对触发条件和可观察结果。
    /// <para>Checks that starter Default And Full Options Produce Supported Parameters.</para>
    /// </summary>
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
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 的场景 WorkbenchHasExplicitAuthChoiceAndNoStarterDemoAuthFlag，核对触发条件和可观察结果。
    /// <para>Checks that workbench Has Explicit Auth Choice And No Starter Demo Auth Flag.</para>
    /// </summary>
    [TestMethod]
    public void WorkbenchHasExplicitAuthChoiceAndNoStarterDemoAuthFlag()
    {
        var command = new GalleryTemplateCommand(Template: GalleryTemplate.Workbench, DemoAuth: true);
        Assert.IsTrue(command.CreateCommand.EndsWith("--with-auth true", StringComparison.Ordinal));
        Assert.IsFalse(command.CreateCommand.Contains("--demo-auth", StringComparison.Ordinal));
        Assert.IsTrue((command with { WithAuth = false }).CreateCommand.EndsWith("--with-auth false", StringComparison.Ordinal));
    }
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 的场景 PrereleaseVersionIsPreserved，核对触发条件和可观察结果。
    /// <para>Checks that prerelease Version Is Preserved.</para>
    /// </summary>
    [TestMethod]
    public void PrereleaseVersionIsPreserved()
    {
        var command = new GalleryTemplateCommand(Version: "2.2.0-preview.1+build.7");
        StringAssert.Contains(command.InstallCommand, "WinUI.DFUI.Templates.2.2.0.nupkg");
        StringAssert.Contains(command.CreateCommand, "--dfui-version 2.2.0-preview.1+build.7");
    }
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 拒绝不符合约束的输入，预期抛出 ArgumentException。
    /// <para>Checks that Invalid Names And Versions Cannot Produce Copyable Commands by requiring ArgumentException.</para>
    /// </summary>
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
    /// <summary>
    /// 检查 GalleryTemplateCommand 场景结束时 <c>new GalleryTemplateCommand(Template: GalleryTemplate.Workbench).IsAvailable</c> 为真。
    /// <para>Checks that Both Delivered Definitions Are Available. The final condition <c>new GalleryTemplateCommand(Template: GalleryTemplate.Workbench).IsAvailable</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void BothDeliveredDefinitionsAreAvailable()
    {
        Assert.IsTrue(new GalleryTemplateCommand().IsAvailable);
        Assert.IsTrue(new GalleryTemplateCommand(Template: GalleryTemplate.Workbench).IsAvailable);
    }
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 的场景 CompatibleOldLibraryDoesNotSelectAnOldTemplatePackage，核对触发条件和可观察结果。
    /// <para>Checks that compatible Old Library Does Not Select An Old Template Package.</para>
    /// </summary>
    [TestMethod]
    public void CompatibleOldLibraryDoesNotSelectAnOldTemplatePackage()
    {
        var command = new GalleryTemplateCommand(Template: GalleryTemplate.Workbench, Version: "2.0.0");
        StringAssert.Contains(command.InstallCommand, "Templates.2.2.0.nupkg");
        StringAssert.Contains(command.CreateCommand, "dfui-workbench");
        StringAssert.Contains(command.CreateCommand, "--dfui-version 2.0.0");
    }
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 的场景 PackedDefinitionsAndGalleryUseTheSameDeliveryVersion，核对触发条件和可观察结果。
    /// <para>Checks that packed Definitions And Gallery Use The Same Delivery Version.</para>
    /// </summary>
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
    /// <summary>
    /// 验证 GalleryTemplateCommandTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Actions Are Window Scoped And Collections Cannot Be Mutated by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void ActionsAreWindowScopedAndCollectionsCannotBeMutated()
    {
        CollectionAssert.Contains(GalleryServiceActions.For("dialogs").ToArray(), "Folder");
        CollectionAssert.Contains(GalleryServiceActions.For("sqlite").ToArray(), "SqliteAudit");
        Assert.AreEqual(0, GalleryServiceActions.For("gauge").Count);
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)GalleryServiceActions.For("dialogs")).Clear());
    }
}
