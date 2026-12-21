// ============================================================================
// 文件名称 / File Name   : GalleryPresentationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryPresentation 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryPresentation.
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
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryPresentation 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryPresentation.</para>
/// </summary>
[TestClass]
public sealed class GalleryPresentationTests
{
    /// <summary>
    /// 验证 GalleryPresentationTests 的场景 EveryCardHasACategoryIconAndEveryNativePresetIsExplicit，核对触发条件和可观察结果。
    /// <para>Checks that every Card Has ACategory Icon And Every Native Preset Is Explicit.</para>
    /// </summary>
    [TestMethod]
    public void EveryCardHasACategoryIconAndEveryNativePresetIsExplicit()
    {
        Assert.AreEqual(8, GalleryCatalog.Entries.Select(e => e.Glyph).Distinct().Count());
        Assert.IsTrue(GalleryCatalog.Entries.All(e => e.Glyph.Length == 1));
        string input = "<Grid xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" + GalleryNativeInputCode.Xaml("On", "Off") + "</Grid>";
        foreach (var control in XElement.Parse(input).Descendants().Where(e => e.Name.LocalName is "TextBox" or "NumberBox" or "ToggleSwitch" or "CheckBox" or "ComboBox"))
            Assert.AreEqual("{StaticResource Df" + control.Name.LocalName + "}", (string?)control.Attribute("Style"));
        var feedback = XElement.Parse(GalleryLivePreviewCode.Xaml("feedback", new(), false));
        foreach (var control in feedback.Descendants().Where(e => e.Name.LocalName is "ProgressBar" or "InfoBar"))
            Assert.AreEqual("{StaticResource Df" + control.Name.LocalName + "}", (string?)control.Attribute("Style"));
    }

    /// <summary>
    /// 验证 GalleryPresentationTests 的场景 CopyableParameterExampleIncludesSharedAdapterAndEveryLocalizedLabel，核对触发条件和可观察结果。
    /// <para>Checks that copyable Parameter Example Includes Shared Adapter And Every Localized Label.</para>
    /// </summary>
    [TestMethod]
    public void CopyableParameterExampleIncludesSharedAdapterAndEveryLocalizedLabel()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = typeof(GalleryPresentationTests).Assembly.GetManifestResourceStream("Gallery.Samples." + locale + ".resw")!;
            var text = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            foreach (string key in GalleryParameterCode.LabelKeys) Assert.IsFalse(string.IsNullOrWhiteSpace(text[key]));
            string code = GalleryParameterCode.CSharp(k => text[k]);
            StringAssert.Contains(code, "namespace DfuiParameterExample;");
            StringAssert.Contains(code, "key => Labels[key]");
            StringAssert.Contains(code, "session.ReadAsync().WaitAsync(token)");
            StringAssert.Contains(code, "session.Dispose()");
            foreach (string key in GalleryParameterCode.LabelKeys) StringAssert.Contains(code, System.Text.Json.JsonSerializer.Serialize(text[key]));
        }
    }
}
