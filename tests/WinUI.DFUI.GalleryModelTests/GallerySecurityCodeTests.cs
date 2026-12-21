// ============================================================================
// 文件名称 / File Name   : GallerySecurityCodeTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GallerySecurityCode 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GallerySecurityCode.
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
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GallerySecurityCode 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GallerySecurityCode.</para>
/// </summary>
[TestClass]
public sealed class GallerySecurityCodeTests
{
    /// <summary>
    /// 验证 GallerySecurityCodeTests 的场景 AccessMarkupCarriesEveryPolicyCombinationAndEscapesTheLabel，核对触发条件和可观察结果。
    /// <para>Checks that access Markup Carries Every Policy Combination And Escapes The Label.</para>
    /// </summary>
    [TestMethod]
    public void AccessMarkupCarriesEveryPolicyCombinationAndEscapesTheLabel()
    {
        foreach (string role in GallerySecurityCode.Roles)
        foreach (string mode in GallerySecurityCode.Modes)
        foreach (bool permission in new[] { false, true })
        foreach (bool disabled in new[] { false, true })
        {
            const string label = "保护 <A> & \"B\"";
            var root = XElement.Parse(GallerySecurityCode.AccessXaml(label, role, permission, mode, disabled));
            var button = root.Elements().Single(); var controls = XNamespace.Get("using:WinUI.DFUI.Controls");
            Assert.AreEqual(label, (string?)button.Attribute("Content"));
            Assert.AreEqual(role, (string?)button.Attribute(controls + "Access.RequiredRole"));
            Assert.AreEqual(mode, (string?)button.Attribute(controls + "Access.UnauthorizedMode"));
            Assert.AreEqual(permission ? "Parameters.Write" : null, (string?)button.Attribute(controls + "Access.RequiredPermission"));
            Assert.AreEqual(disabled ? "False" : null, (string?)button.Attribute("IsEnabled"));
            var loaded = XElement.Parse(GallerySecurityCode.AccessLoaderXaml(root.ToString()));
            Assert.AreEqual(disabled ? "False" : null, (string?)loaded.Elements().Single().Attribute("IsEnabled"));
            Assert.IsFalse(loaded.Descendants().Attributes().Any(a => a.Name.Namespace == controls));
            Assert.AreEqual("Protected", (string?)loaded.Elements().Single().Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Name"));
            Assert.AreEqual(label, (string?)loaded.Elements().Single().Attribute("Content"));
            var csharp = GallerySecurityCode.AccessCSharp(root.ToString(), role, permission, mode);
            StringAssert.Contains(csharp, "IsAuthorized(DfuiRole." + role + ", " + (permission ? "\"Parameters.Write\"" : "null") + ")");
            StringAssert.Contains(csharp, "Access.SetUnauthorizedMode(action, DfuiUnauthorizedMode." + mode + ");");
        }
    }
    /// <summary>
    /// 验证 GallerySecurityCodeTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Unknown Policy Values Are Rejected Before Markup Can Be Loaded by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void UnknownPolicyValuesAreRejectedBeforeMarkupCanBeLoaded()
    {
        foreach (string role in new[] { "None", "engineer", "Administrator\"", "" })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessXaml("Action", role, true, "Disable", false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessXaml("Action", "Engineer", true, "Hidden", false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.AccessCSharp("<Grid/>", "None", false, "Disable"));
    }
    /// <summary>
    /// 验证 GallerySecurityCodeTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Every Actual Review Status Has Distinct Translations And Formats Optional Identities by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void EveryActualReviewStatusHasDistinctTranslationsAndFormatsOptionalIdentities()
    {
        var asm = typeof(GallerySecurityCodeTests).Assembly;
        using var source = new StreamReader(asm.GetManifestResourceStream("Gallery.ReviewContract.cs")!);
        // [AI-Note] 双语摘要可能含逗号，按成员分割前只去除 XML 文档行。
        // [AI-Note] Bilingual summaries may contain commas. Remove only XML documentation lines before splitting members.
        var contract = Regex.Replace(source.ReadToEnd(), @"(?m)^[ \t]*///[^\r\n]*", string.Empty);
        var body = Regex.Match(contract, @"enum DfuiReAuthStatus\s*\{([^}]+)\}").Groups[1].Value;
        CollectionAssert.AreEquivalent(body.Split(',').Select(s => s.Trim()).ToArray(), GallerySecurityCode.ReviewStatuses.ToArray());
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            using var stream = asm.GetManifestResourceStream("Gallery." + locale + ".resw")!;
            var text = XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
            Assert.AreEqual(9, GallerySecurityCode.ReviewStatuses.Select(s => text["Review" + s]).Distinct().Count());
            foreach (string status in GallerySecurityCode.ReviewStatuses)
                Assert.AreEqual(text["Review" + status], GallerySecurityCode.ReviewResult(k => text[k], status, null, " "));
            var result = GallerySecurityCode.ReviewResult(k => text[k], "Approved", "gallery-operator", "gallery-engineer");
            Assert.IsTrue(result.Contains(string.Format(text["ReviewOperator"], "gallery-operator"), StringComparison.Ordinal));
            Assert.IsTrue(result.Contains(string.Format(text["ReviewReviewer"], "gallery-engineer"), StringComparison.Ordinal));
        }
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => GallerySecurityCode.ReviewResult(k => k, "Unknown", null, null));
    }
}
