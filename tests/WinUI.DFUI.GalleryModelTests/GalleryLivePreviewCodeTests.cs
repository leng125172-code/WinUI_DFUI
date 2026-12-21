// ============================================================================
// 文件名称 / File Name   : GalleryLivePreviewCodeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryLivePreviewCode 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryLivePreviewCode.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对代码展示与格式处理。
//                          Checks source presentation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryLivePreviewCode 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryLivePreviewCode.</para>
/// </summary>
[TestClass]
public sealed class GalleryLivePreviewCodeTests
{
    /// <summary>
    /// 验证 GalleryLivePreviewCodeTests 的场景 AllSemanticStatesAndDisabledModesReachTheActualControls，核对触发条件和可观察结果。
    /// <para>Checks that all Semantic States And Disabled Modes Reach The Actual Controls.</para>
    /// </summary>
    [TestMethod]
    public void AllSemanticStatesAndDisabledModesReachTheActualControls()
    {
        foreach (string entry in new[] { "metric", "status", "feedback", "gauge" })
        foreach (string status in GalleryLivePreviewCode.Statuses)
        foreach (bool disabled in new[] { false, true })
        {
            var root = XElement.Parse(GalleryLivePreviewCode.Xaml(entry, new(Status: status, ShowAccent: false), disabled));
            var controls = root.Descendants().Where(e => e.Name.LocalName != "StackPanel").ToList();
            Assert.AreEqual(entry == "feedback" ? 2 : 1, controls.Count);
            foreach (var control in controls) Assert.AreEqual(disabled ? "False" : null, (string?)control.Attribute("IsEnabled"));
            if (entry is "metric" or "status") Assert.AreEqual(status, (string?)controls[0].Attribute("Status"));
            if (entry == "metric") Assert.AreEqual("False", (string?)controls[0].Attribute("ShowAccent"));
            Assert.IsNull(root.Attribute("IsEnabled"), "Grid has no IsEnabled property.");
        }
    }

    /// <summary>
    /// 验证 GalleryLivePreviewCodeTests 的场景 TextSurvivesXmlWhitespaceAndMarkupExtensionEscaping，核对触发条件和可观察结果。
    /// <para>Checks that text Survives Xml Whitespace And Markup Extension Escaping.</para>
    /// </summary>
    [TestMethod]
    public void TextSurvivesXmlWhitespaceAndMarkupExtensionEscaping()
    {
        foreach (string text in new[] { "<A> & \"B\" 'C'", "{Binding Secret}", "{}", "{x:Null}", "甲\t乙\r\n丙", "" })
        {
            var root = XElement.Parse(GalleryLivePreviewCode.Xaml("metric", new(Label: text, TextValue: text, Unit: text), false));
            foreach (string attribute in new[] { "Title", "Value", "Unit" })
                Assert.AreEqual((text.StartsWith('{') ? "{}" : "") + text, root.Elements().Single().Attribute(attribute)!.Value);
        }
    }

    /// <summary>
    /// 验证 GalleryLivePreviewCodeTests 的场景 FeedbackChoicesAndGaugeUnavailableReadingRemainReproducibleAcrossCultures，核对触发条件和可观察结果。
    /// <para>Checks that feedback Choices And Gauge Unavailable Reading Remain Reproducible Across Cultures.</para>
    /// </summary>
    [TestMethod]
    public void FeedbackChoicesAndGaugeUnavailableReadingRemainReproducibleAcrossCultures()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            foreach (string severity in GalleryLivePreviewCode.Severities)
            foreach (bool open in new[] { false, true })
            foreach (bool indeterminate in new[] { false, true })
            {
                var root = XElement.Parse(GalleryLivePreviewCode.Xaml("feedback", new(Progress: 42.5, Severity: severity, IsOpen: open, IsIndeterminate: indeterminate), false));
                var progress = root.Descendants().Single(e => e.Name.LocalName == "ProgressBar");
                var info = root.Descendants().Single(e => e.Name.LocalName == "InfoBar");
                Assert.AreEqual("42.5", (string?)progress.Attribute("Value"));
                Assert.AreEqual(indeterminate.ToString(), (string?)progress.Attribute("IsIndeterminate"));
                Assert.AreEqual(open.ToString(), (string?)info.Attribute("IsOpen"));
                Assert.AreEqual("False", (string?)info.Attribute("IsClosable"));
                Assert.AreEqual(severity, (string?)info.Attribute("Severity"));
            }
            foreach (string mode in GalleryLivePreviewCode.GaugeModes)
            foreach (double value in new[] { 0, 35.5, 65, 90, 100, double.NaN })
            {
                var gauge = XElement.Parse(GalleryLivePreviewCode.Xaml("gauge", new(GaugeMode: mode, GaugeValue: value), false)).Elements().Single();
                Assert.AreEqual(mode, (string?)gauge.Attribute("Mode"));
                Assert.AreEqual(value.ToString("R", CultureInfo.InvariantCulture), (string?)gauge.Attribute("Value"));
                Assert.AreEqual("60", (string?)gauge.Attribute("WarningThreshold"));
                Assert.AreEqual("80", (string?)gauge.Attribute("FaultThreshold"));
            }
        }
        finally { CultureInfo.CurrentCulture = old; }
    }

    /// <summary>
    /// 验证 GalleryLivePreviewCodeTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Invalid Options Are Rejected Instead Of Silently Producing Broken Code by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void InvalidOptionsAreRejectedInsteadOfSilentlyProducingBrokenCode()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryLivePreviewCode.Xaml("unknown", new(), false));
        foreach (var options in new GalleryLivePreviewOptions[] { new(Status: "Unknown"), new(Severity: "Fault"), new(GaugeMode: "Liquid"),
            new(Progress: double.NaN), new(Progress: -1), new(Progress: 101), new(GaugeValue: double.PositiveInfinity) })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GalleryLivePreviewCode.Xaml("metric", options, false));
    }

    /// <summary>
    /// 验证 GalleryLivePreviewCodeTests 的场景 CopyableCSharpUsesLosslessRawStringDelimiters，核对触发条件和可观察结果。
    /// <para>Checks that copyable CSharp Uses Lossless Raw String Delimiters.</para>
    /// </summary>
    [TestMethod]
    public void CopyableCSharpUsesLosslessRawStringDelimiters()
    {
        foreach (string xaml in new[] { GalleryLivePreviewCode.Xaml("metric", new(Label: "中文"), false), "<Grid Tag='\"\"\"\"'/>" })
        {
            var code = GalleryLivePreviewCode.CSharp(xaml);
            string delimiter = code.Split('\n')[4];
            Assert.IsTrue(delimiter.Length >= 3 && delimiter.All(c => c == '"'));
            StringAssert.EndsWith(code, delimiter + ");");
            Assert.AreEqual(xaml, code[(code.IndexOf(delimiter, StringComparison.Ordinal) + delimiter.Length + 1)..^(delimiter.Length + 3)]);
        }
    }
}
