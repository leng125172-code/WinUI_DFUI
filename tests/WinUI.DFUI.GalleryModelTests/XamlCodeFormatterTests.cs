// ============================================================================
// 文件名称 / File Name   : XamlCodeFormatterTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 XamlCodeFormatter 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for XamlCodeFormatter.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对表单输入与校验。
//                          Checks form input and validation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Code;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 XamlCodeFormatter 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for XamlCodeFormatter.</para>
/// </summary>
[TestClass]
public sealed class XamlCodeFormatterTests
{
    /// <summary>
    /// 检查 XamlCodeFormatter 场景结束时 <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> 为真。
    /// <para>Checks that Compact Markup Gets Indented Children And Separate Attributes. The final condition <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void CompactMarkupGetsIndentedChildrenAndSeparateAttributes()
    {
        const string source = "<Grid xmlns=\"urn:test\" xmlns:c=\"urn:controls\"><StackPanel Spacing=\"12\"><c:Card Title=\"A\" Value=\"35\" Unit=\"MPa\"/></StackPanel></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        StringAssert.Contains(formatted, "<Grid\n    xmlns=\"urn:test\"\n    xmlns:c=\"urn:controls\">");
        StringAssert.Contains(formatted, "\n    <StackPanel Spacing=\"12\">\n        <c:Card\n            Title=\"A\"");
        StringAssert.EndsWith(formatted, "\n    </StackPanel>\n</Grid>");
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

    /// <summary>
    /// 检查 XamlCodeFormatter 场景结束时 <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> 为真。
    /// <para>Checks that Attribute Quotes Entities Bindings And Line Breaks Are Not Rewritten. The final condition <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void AttributeQuotesEntitiesBindingsAndLineBreaksAreNotRewritten()
    {
        const string source = "<Grid xmlns:x='urn:x' Tag='A &amp; &quot;B&quot;' DataContext=\"{Binding Path=Value, ConverterParameter='a > b'}\"><Button Content='{}{Binding Literal}&#10;甲'/></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        foreach (string value in new[] { "xmlns:x='urn:x'", "Tag='A &amp; &quot;B&quot;'", "DataContext=\"{Binding Path=Value, ConverterParameter='a > b'}\"", "Content='{}{Binding Literal}&#10;甲'" })
            StringAssert.Contains(formatted, value);
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

    /// <summary>
    /// 检查 XamlCodeFormatter 场景结束时 <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> 为真。
    /// <para>Checks that Mixed Inline Content And Whitespace Only String Keep Their Exact Content. The final condition <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void MixedInlineContentAndWhitespaceOnlyStringKeepTheirExactContent()
    {
        const string body = "<Run Text='A'/> <Run Text='B'/><LineBreak/>  tail &amp; 甲";
        const string source = "<Grid><TextBlock FontSize='12' Tag='label'>" + body + "</TextBlock><String>  \t </String></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        StringAssert.Contains(formatted, ">" + body + "</TextBlock>");
        StringAssert.Contains(formatted, "<String>  \t </String>");
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

    /// <summary>
    /// 检查 XamlCodeFormatter 场景结束时 <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> 为真。
    /// <para>Checks that Text Blocks As Layout Children Do Not Prevent Formatting Their Parent. The final condition <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void TextBlocksAsLayoutChildrenDoNotPreventFormattingTheirParent()
    {
        const string source = "<Grid><TextBlock Text='甲'/><StackPanel><TextBlock Text='乙'/><Button Content='Run'/></StackPanel></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        StringAssert.Contains(formatted, "<Grid>\n    <TextBlock Text='甲' />\n    <StackPanel>\n        <TextBlock Text='乙' />\n        <Button Content='Run' />");
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

    /// <summary>
    /// 验证 XamlCodeFormatterTests 的场景 XmlSpacePreserveAndCDataRemainLiteral，核对触发条件和可观察结果。
    /// <para>Checks that xml Space Preserve And CData Remain Literal.</para>
    /// </summary>
    [TestMethod]
    public void XmlSpacePreserveAndCDataRemainLiteral()
    {
        const string preserved = "<TextBlock>A</TextBlock>   <TextBlock>B</TextBlock>";
        const string cdata = "<![CDATA[<Grid/>  & quoted\r\ntext]]>";
        const string source = "<?xml version='1.0'?><!-- <sample> --><Grid><StackPanel xml:space='preserve'>" + preserved + "</StackPanel><TextBlock>" + cdata + "</TextBlock></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        StringAssert.StartsWith(formatted, "<?xml version='1.0'?>\n<!-- <sample> -->\n<Grid>");
        StringAssert.Contains(formatted, "xml:space='preserve'>" + preserved + "</StackPanel>");
        StringAssert.Contains(formatted, cdata);
    }

    /// <summary>
    /// 在 XamlCodeFormatter 场景下核对 <c>XamlCodeFormatter.Format(formatted)</c>，期望结果为 <c>formatted</c>。
    /// <para>Checks that Whitespace Entities Between Objects Keep Their Content And Are Idempotent by comparing <c>XamlCodeFormatter.Format(formatted)</c> with <c>formatted</c>.</para>
    /// </summary>
    [TestMethod]
    public void WhitespaceEntitiesBetweenObjectsKeepTheirContentAndAreIdempotent()
    {
        foreach (string entity in new[] { "&#32;", "&#x20;", "&#10;", "&#9;", " \n&#32;\t" })
        {
            string source = "<Custom><Part/>" + entity + "<Part/></Custom>";
            string formatted = XamlCodeFormatter.Format(source);
            Assert.AreEqual(source, formatted);
            Assert.AreEqual(formatted, XamlCodeFormatter.Format(formatted));
            Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source, LoadOptions.PreserveWhitespace), XElement.Parse(formatted, LoadOptions.PreserveWhitespace)));
        }
    }

    /// <summary>
    /// 在 XamlCodeFormatter 场景下核对 <c>XamlCodeFormatter.Format(source)</c>，期望结果为 <c>source</c>。
    /// <para>Checks that Incomplete Invalid And Dtd Snippets Fall Back To Original Text by comparing <c>XamlCodeFormatter.Format(source)</c> with <c>source</c>.</para>
    /// </summary>
    [TestMethod]
    public void IncompleteInvalidAndDtdSnippetsFallBackToOriginalText()
    {
        foreach (string source in new[] { "", " \r\n", "<Grid Text=\"unfinished", "<Grid><Button/></Other>", "<!DOCTYPE Grid [<!ENTITY x 'test'>]><Grid>&x;</Grid>", new string('x', 1_000_001) })
            Assert.AreEqual(source, XamlCodeFormatter.Format(source));
    }

    /// <summary>
    /// 检查 XamlCodeFormatter 场景结束时 <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> 为真。
    /// <para>Checks that Actual Gallery Examples Are Idempotent And Retain Their Xml Meaning. The final condition <c>XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted))</c> must be true.</para>
    /// </summary>
    [TestMethod]
    public void ActualGalleryExamplesAreIdempotentAndRetainTheirXmlMeaning()
    {
        var sources = new List<string> { "<Grid xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" + GalleryNativeInputCode.Xaml("开", "关") + "</Grid>" };
        foreach (string entry in new[] { "metric", "status", "feedback", "gauge" })
        foreach (bool disabled in new[] { false, true })
            sources.Add(GalleryLivePreviewCode.Xaml(entry, new(Label: "{}{Binding Literal}", TextValue: "42.5"), disabled));
        foreach (string source in sources)
        {
            string formatted = XamlCodeFormatter.Format(source);
            Assert.AreEqual(formatted, XamlCodeFormatter.Format(formatted));
            Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
            Assert.AreEqual(formatted, string.Concat(CodeTokenizer.Tokenize(formatted, CodeLanguage.Xaml).Select(t => formatted.Substring(t.Start, t.Length))));
        }
    }

    /// <summary>
    /// 在 XamlCodeFormatter 场景下核对 <c>XamlCodeFormatter.Format(formatted)</c>，期望结果为 <c>formatted</c>。
    /// <para>Checks that Deep Documents Are Bounded And Remain Valid by comparing <c>XamlCodeFormatter.Format(formatted)</c> with <c>formatted</c>.</para>
    /// </summary>
    [TestMethod]
    public void DeepDocumentsAreBoundedAndRemainValid()
    {
        string source = string.Concat(Enumerable.Repeat("<Grid>", 300)) + "<Button/>" + string.Concat(Enumerable.Repeat("</Grid>", 300));
        string formatted = XamlCodeFormatter.Format(source);
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
        Assert.AreEqual(formatted, XamlCodeFormatter.Format(formatted));
    }
}
