// ============================================================================
// 文件名称 / File Name   : ControlLabCatalogTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ControlLabCatalog 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ControlLabCatalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对日志记录与显示。
//                          Checks log capture and display using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.ControlLab;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ControlLabCatalog 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ControlLabCatalog.</para>
/// </summary>
[TestClass]
public sealed class ControlLabCatalogTests
{
    /// <summary>
    /// 验证 ControlLabCatalogTests 的场景 LabCoverageMatchesEveryPublicControlAndItsTemplateParts，核对触发条件和可观察结果。
    /// <para>Checks that lab Coverage Matches Every Public Control And Its Template Parts.</para>
    /// </summary>
    [TestMethod]
    public void LabCoverageMatchesEveryPublicControlAndItsTemplateParts()
    {
        var assembly = typeof(ControlLabCatalogTests).Assembly;
        var bases = new Dictionary<string, string>();
        foreach (var name in assembly.GetManifestResourceNames().Where(x => x.StartsWith("Dfui.LabSource.", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            foreach (Match match in Regex.Matches(reader.ReadToEnd(), @"public (?:sealed |abstract |partial )*class (\w+)\s*:\s*(\w+)"))
                bases.Add(match.Groups[1].Value, match.Groups[2].Value);
        }
        var controls = new List<string>();
        foreach (string name in bases.Keys)
        {
            string root = name;
            while (bases.TryGetValue(root, out string? parent)) root = parent;
            if (root is "Control" or "ContentControl" or "Button" or "ButtonBase" or "UserControl") controls.Add(name);
        }
        Assert.IsTrue(controls.Count > 30, "Control source fixture was not embedded.");
        var coverage = ControlLabCatalog.Examples.SelectMany(x => x.ControlTypes).ToArray();
        Assert.AreEqual(coverage.Length, coverage.Distinct(StringComparer.Ordinal).Count());
        CollectionAssert.AreEquivalent(controls, coverage);
    }

    /// <summary>
    /// 验证 ControlLabCatalogTests 拒绝不符合约束的输入，预期抛出 NotSupportedException。
    /// <para>Checks that Lab Collections Cannot Be Mutated By Consumers by requiring NotSupportedException.</para>
    /// </summary>
    [TestMethod]
    public void LabCollectionsCannotBeMutatedByConsumers()
    {
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<ControlLabExample>)ControlLabCatalog.Examples).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)ControlLabCatalog.Find("table").ControlTypes).Add("unexpected"));
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)ControlLabCatalog.Find("gauge").States).Clear());
        Assert.ThrowsExactly<NotSupportedException>(() => ((IList<string>)ControlLabCatalog.Utilities).Add("unexpected"));
    }

    /// <summary>
    /// 验证 ControlLabCatalogTests 的场景 LabSearchFindsNestedPartsIndependentlyOfCurrentCulture，核对触发条件和可观察结果。
    /// <para>Checks that lab Search Finds Nested Parts Independently Of Current Culture.</para>
    /// </summary>
    [TestMethod]
    public void LabSearchFindsNestedPartsIndependentlyOfCurrentCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.AreEqual("table", ControlLabCatalog.Search("  industrialcolumnresizegrip  ").Single().Id);
            Assert.AreEqual("leds", ControlLabCatalog.Search("industrialledcell", "Hmi").Single().Id);
            Assert.AreEqual(0, ControlLabCatalog.Search("industrialledcell", "Data").Count);
            Assert.AreEqual(0, ControlLabCatalog.Search("not-a-dfui-control").Count);
        }
        finally { CultureInfo.CurrentCulture = original; }
    }

    /// <summary>
    /// 验证 ControlLabCatalogTests 的场景 LabSnippetMetadataHasUniqueIdentityAndParsableMarkup，核对触发条件和可观察结果。
    /// <para>Checks that lab Snippet Metadata Has Unique Identity And Parsable Markup.</para>
    /// </summary>
    [TestMethod]
    public void LabSnippetMetadataHasUniqueIdentityAndParsableMarkup()
    {
        Assert.AreEqual(ControlLabCatalog.Examples.Count, ControlLabCatalog.Examples.Select(x => x.Id).Distinct().Count());
        foreach (var example in ControlLabCatalog.Examples)
        {
            Assert.IsTrue(ControlLabCatalog.Categories.Contains(example.Category));
            Assert.IsFalse(string.IsNullOrWhiteSpace(example.Route));
            Assert.IsTrue(example.ControlTypes.Contains(example.PrimaryType));
            Assert.AreEqual(example.PrimaryType, XElement.Parse(example.Xaml).Name.LocalName);
            Assert.Contains("WinUI.DFUI.Controls." + example.PrimaryType, example.CSharp);
        }
        Assert.AreEqual(ControlLabCatalog.Examples.Count, ControlLabCatalog.Search("  ").Count);
    }

    /// <summary>
    /// 验证 ControlLabCatalogTests 拒绝不符合约束的输入，预期抛出 KeyNotFoundException。
    /// <para>Checks that Lab Only Offers Declared Preview States by requiring KeyNotFoundException.</para>
    /// </summary>
    [TestMethod]
    public void LabOnlyOffersDeclaredPreviewStates()
    {
        foreach (var example in ControlLabCatalog.Examples)
        {
            Assert.AreEqual("Default", example.States[0]);
            Assert.IsTrue(example.Supports("Disabled"));
            Assert.IsFalse(example.Supports("unrecognized-state"));
            Assert.AreEqual(example.States.Count, example.States.Distinct().Count());
        }
        Assert.ThrowsExactly<KeyNotFoundException>(() => ControlLabCatalog.Find("missing-example"));
    }

    /// <summary>
    /// 验证 ControlLabCatalogTests 的场景 LabTopicLabelsExistInBothLanguages，核对触发条件和可观察结果。
    /// <para>Checks that lab Topic Labels Exist In Both Languages.</para>
    /// </summary>
    [TestMethod]
    public void LabTopicLabelsExistInBothLanguages()
    {
        foreach (string language in new[] { "en-US", "zh-CN" })
        {
            using var stream = typeof(ControlLabCatalogTests).Assembly.GetManifestResourceStream("Dfui.LabLabels." + language + ".resw")!;
            var labels = XElement.Load(stream).Elements("data").ToDictionary(x => x.Attribute("name")!.Value, x => x.Element("value")!.Value);
            foreach (var example in ControlLabCatalog.Examples)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[example.TitleKey]));
                foreach (string state in example.States) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["LabState" + state]));
            }
            foreach (string category in ControlLabCatalog.Categories) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["LabCategory" + category]));
            foreach (string key in new[] { "LabTitle", "LabSubtitle", "LabSearch", "LabSearchHint", "LabCategory", "LabExample", "LabState", "LabTheme", "LabAccent", "LabRole", "LabRoleHint", "LabProtectedAction", "LabOpenTopic", "LabCopyXaml", "LabCopyCSharp", "LabCopied", "LabCopyFailed", "LabPreviewFailed", "LabNoResults", "LabRoleChanged", "LabRoleFailed", "LabPermissionGranted", "LabPermissionDenied" })
                Assert.IsFalse(string.IsNullOrWhiteSpace(labels[key]), key);
            foreach (string mode in new[] { "System", "Light", "Dark" }) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["LabTheme" + mode]));
            foreach (string accent in new[] { "Yellow", "Orange", "Cyan", "Green", "Blue" }) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["LabAccent" + accent]));
            foreach (string role in new[] { "Operator", "Engineer", "Administrator" }) Assert.IsFalse(string.IsNullOrWhiteSpace(labels["LabRole" + role]));
        }
    }
}
