// ============================================================================
// 文件名称 / File Name   : GalleryNativeInputCodeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryNativeInputCode 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryNativeInputCode.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对代码展示与格式处理。
//                          Checks source presentation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Reflection;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryNativeInputCode 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryNativeInputCode.</para>
/// </summary>
[TestClass]
public sealed class GalleryNativeInputCodeTests
{
    /// <summary>
    /// 验证 GalleryNativeInputCodeTests 的场景 BothLanguagesAreExplicitInTheCopyableInputSample，核对触发条件和可观察结果。
    /// <para>Checks that both Languages Are Explicit In The Copyable Input Sample.</para>
    /// </summary>
    [TestMethod]
    public void BothLanguagesAreExplicitInTheCopyableInputSample()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var strings = XDocument.Load(stream).Root!.Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            var toggle = ParseToggle(strings["ToggleOn"], strings["ToggleOff"]);
            Assert.AreEqual(locale == "en-US" ? "On" : "开", (string?)toggle.Attribute("OnContent"));
            Assert.AreEqual(locale == "en-US" ? "Off" : "关", (string?)toggle.Attribute("OffContent"));
        }
    }

    /// <summary>
    /// 验证 GalleryNativeInputCodeTests 的场景 TranslatedLabelsRoundTripXmlAttributeCharacters，核对触发条件和可观察结果。
    /// <para>Checks that translated Labels Round Trip Xml Attribute Characters.</para>
    /// </summary>
    [TestMethod]
    public void TranslatedLabelsRoundTripXmlAttributeCharacters()
    {
        const string on = "On & \"ready\" <enabled>", off = "Off 'paused' >";
        var toggle = ParseToggle(on, off);
        Assert.AreEqual(on, (string?)toggle.Attribute("OnContent"));
        Assert.AreEqual(off, (string?)toggle.Attribute("OffContent"));
    }

    private static XElement ParseToggle(string on, string off) =>
        XElement.Parse("<Grid xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">" + GalleryNativeInputCode.Xaml(on, off) + "</Grid>")
            .Descendants("ToggleSwitch").Single();
}
