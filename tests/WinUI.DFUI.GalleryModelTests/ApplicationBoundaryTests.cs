// ============================================================================
// 文件名称 / File Name   : ApplicationBoundaryTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 分开显示操作结果和实时连接状态 / Separate action feedback from live connection status
// 功能说明 / Description : 验证 ApplicationBoundary 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ApplicationBoundary.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将 GalleryModelTests 的实际输出与场景预期比对。
//                          Compare the observed GalleryModelTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 ApplicationBoundary 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ApplicationBoundary.</para>
/// </summary>
[TestClass]
public sealed class ApplicationBoundaryTests
{
    private static string Read(string name)
    {
        using var reader = new StreamReader(typeof(ApplicationBoundaryTests).Assembly.GetManifestResourceStream("Boundaries." + name)!);
        return reader.ReadToEnd();
    }

    /// <summary>
    /// 验证 ApplicationBoundaryTests 的场景 BusinessDemoAndGalleryDoNotCompileEachOthersSourcesOrResources，核对触发条件和可观察结果。
    /// <para>Checks that business Demo And Gallery Do Not Compile Each Others Sources Or Resources.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 ApplicationBoundaryTests 的场景 GalleryCommunicationPageIsExplicitlySimulatedReadOnlyAndPackageConsumable，核对触发条件和可观察结果。
    /// <para>Checks that gallery Communication Page Is Explicitly Simulated Read Only And Package Consumable.</para>
    /// </summary>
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

    /// <summary>
    /// 验证 ApplicationBoundaryTests 的场景 BusinessDemoCommunicationPageIsExplicitOptInNoAutoConnectAndPackageConsumable，核对触发条件和可观察结果。
    /// <para>Checks that business Demo Communication Page Is Explicit Opt In No Auto Connect And Package Consumable.</para>
    /// </summary>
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
        // 刷新不得覆盖审计拒绝、超时或操作失败信息。
        // Polling must preserve audit rejection, timeout and failure messages.
        int refresh = pageCode.IndexOf("private void Refresh()", StringComparison.Ordinal);
        Assert.IsTrue(refresh >= 0);
        StringAssert.Contains(pageCode[refresh..], "LiveConnectionStatus.Text =");
        Assert.IsFalse(pageCode[refresh..].Contains("OperationStatus.Text =", StringComparison.Ordinal));
        StringAssert.Contains(page, "DemoCommunicationLiveStatus");
        StringAssert.Contains(page, "DemoCommunicationOperationStatus");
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

    /// <summary>
    /// 验证 ApplicationBoundaryTests 的场景 BusinessDemoNavigationOnlyExposesWholeMachineWorkflows，核对触发条件和可观察结果。
    /// <para>Checks that business Demo Navigation Only Exposes Whole Machine Workflows.</para>
    /// </summary>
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
