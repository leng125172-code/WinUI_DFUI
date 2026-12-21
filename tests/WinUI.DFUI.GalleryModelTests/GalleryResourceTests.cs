// ============================================================================
// 文件名称 / File Name   : GalleryResourceTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryResource 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryResource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对资源标识与作用域。
//                          Checks resource identity and scope using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryResource 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryResource.</para>
/// </summary>
[TestClass]
public sealed class GalleryResourceTests
{
    /// <summary>
    /// 验证 GalleryResourceTests 的场景 EveryFrameworkResourceReferenceExistsInShippedTheme，核对触发条件和可观察结果。
    /// <para>Checks that every Framework Resource Reference Exists In Shipped Theme.</para>
    /// </summary>
    [TestMethod]
    public void EveryFrameworkResourceReferenceExistsInShippedTheme()
    {
        var asm = typeof(GalleryResourceTests).Assembly;
        string Read(string name) { using var stream = asm.GetManifestResourceStream(name)!; using var reader = new StreamReader(stream); return reader.ReadToEnd(); }
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Theme.", StringComparison.Ordinal)))
        foreach (Match m in Regex.Matches(Read(name), "x:Key=\"([^\"]+)\"")) keys.Add(m.Groups[1].Value);
        Assert.IsGreaterThan(100, keys.Count);
        foreach (string name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Gallery.Xaml.", StringComparison.Ordinal)))
        foreach (Match m in Regex.Matches(Read(name), @"\{(?:ThemeResource|StaticResource)\s+(Df\w+)\}"))
            Assert.IsTrue(keys.Contains(m.Groups[1].Value), name + ": " + m.Groups[1].Value);
    }

    /// <summary>
    /// 验证 GalleryResourceTests 的场景 EveryLexerTokenHasLightAndDarkPresentationResources，核对触发条件和可观察结果。
    /// <para>Checks that every Lexer Token Has Light And Dark Presentation Resources.</para>
    /// </summary>
    [TestMethod]
    public void EveryLexerTokenHasLightAndDarkPresentationResources()
    {
        var asm = typeof(GalleryResourceTests).Assembly;
        using var stream = asm.GetManifestResourceStream("Gallery.Xaml.App.xaml")!;
        var doc = XDocument.Load(stream); XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml";
        foreach (string theme in new[] { "Light", "Dark" })
        {
            var dictionary = doc.Descendants().Single(e => (string?)e.Attribute(xaml + "Key") == theme);
            var keys = dictionary.Elements().Select(e => (string?)e.Attribute(xaml + "Key")).ToHashSet();
            foreach (var kind in Enum.GetValues<WinUI.DFUI.Gallery.Code.CodeTokenKind>()) Assert.IsTrue(keys.Contains("Code" + kind));
        }
    }
}
