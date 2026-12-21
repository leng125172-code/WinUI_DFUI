// ============================================================================
// 文件名称 / File Name   : CodeTokenizerTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CodeTokenizer 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CodeTokenizer.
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
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Code;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 CodeTokenizer 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for CodeTokenizer.</para>
/// </summary>
[TestClass]
public sealed class CodeTokenizerTests
{
    private static string[] Text(string source, CodeLanguage language, CodeTokenKind kind) =>
        CodeTokenizer.Tokenize(source, language).Where(t => t.Kind == kind).Select(t => source.Substring(t.Start, t.Length)).ToArray();

    /// <summary>
    /// 验证 CodeTokenizerTests 的场景 ScreenshotCSharpHasKeywordsTypesAndStrings，核对触发条件和可观察结果。
    /// <para>Checks that screenshot CSharp Has Keywords Types And Strings.</para>
    /// </summary>
    [TestMethod]
    public void ScreenshotCSharpHasKeywordsTypesAndStrings()
    {
        const string source = "using Microsoft.UI.Xaml.Markup;\nvar sample = (IndustrialDataList)XamlReader.Load(\"<Grid/>\");";
        CollectionAssert.AreEqual(new[] { "using", "var" }, Text(source, CodeLanguage.CSharp, CodeTokenKind.Keyword));
        CollectionAssert.Contains(Text(source, CodeLanguage.CSharp, CodeTokenKind.Type), "IndustrialDataList");
        CollectionAssert.Contains(Text(source, CodeLanguage.CSharp, CodeTokenKind.String), "\"<Grid/>\"");
    }

    /// <summary>
    /// 验证 CodeTokenizerTests 的场景 XamlSeparatesTagsAttributesValuesAndComments，核对触发条件和可观察结果。
    /// <para>Checks that xaml Separates Tags Attributes Values And Comments.</para>
    /// </summary>
    [TestMethod]
    public void XamlSeparatesTagsAttributesValuesAndComments()
    {
        const string source = "<!-- demo -->\n<c:IndustrialRadialGauge Value=\"65\" Unit='MPa' />";
        CollectionAssert.Contains(Text(source, CodeLanguage.Xaml, CodeTokenKind.Tag), "c:IndustrialRadialGauge");
        CollectionAssert.AreEqual(new[] { "Value", "Unit" }, Text(source, CodeLanguage.Xaml, CodeTokenKind.Attribute));
        CollectionAssert.AreEqual(new[] { "\"65\"", "'MPa'" }, Text(source, CodeLanguage.Xaml, CodeTokenKind.String));
        CollectionAssert.Contains(Text(source, CodeLanguage.Xaml, CodeTokenKind.Comment), "<!-- demo -->");
    }

    /// <summary>
    /// 验证 CodeTokenizerTests 的场景 RawStringCanContainXmlQuotesAndCommentMarkers，核对触发条件和可观察结果。
    /// <para>Checks that raw String Can Contain Xml Quotes And Comment Markers.</para>
    /// </summary>
    [TestMethod]
    public void RawStringCanContainXmlQuotesAndCommentMarkers()
    {
        string raw = "\"\"\"\n<Grid Value=\"//hello\" />\n\"\"\"";
        CollectionAssert.AreEqual(new[] { raw }, Text("var x = " + raw + ";", CodeLanguage.CSharp, CodeTokenKind.String));
    }

    /// <summary>
    /// 验证 CodeTokenizerTests 的场景 VerbatimEscapesAndCharacterLiteralsDoNotStartComments，核对触发条件和可观察结果。
    /// <para>Checks that verbatim Escapes And Character Literals Do Not Start Comments.</para>
    /// </summary>
    [TestMethod]
    public void VerbatimEscapesAndCharacterLiteralsDoNotStartComments()
    {
        const string source = "var x = @\"C:\\folder\\\"; var y = '\\''; // actual comment";
        Assert.AreEqual(2, Text(source, CodeLanguage.CSharp, CodeTokenKind.String).Length);
        CollectionAssert.AreEqual(new[] { "// actual comment" }, Text(source, CodeLanguage.CSharp, CodeTokenKind.Comment));
    }

    /// <summary>
    /// 验证 CodeTokenizerTests 的场景 MarkupDelimitersInsideAttributeAreNotTags，核对触发条件和可观察结果。
    /// <para>Checks that markup Delimiters Inside Attribute Are Not Tags.</para>
    /// </summary>
    [TestMethod]
    public void MarkupDelimitersInsideAttributeAreNotTags()
    {
        const string source = "<TextBlock Text=\"a > b / c\" Foreground=\"{ThemeResource DfInk}\"/>";
        Assert.AreEqual(1, Text(source, CodeLanguage.Xaml, CodeTokenKind.Tag).Length);
        Assert.AreEqual(2, Text(source, CodeLanguage.Xaml, CodeTokenKind.String).Length);
    }

    /// <summary>
    /// 在 CodeTokenizer 场景下核对 <c>offset</c>，期望结果为 <c>snippet.Length</c>。
    /// <para>Checks that Incomplete Snippets Are Lossless In Both Languages by comparing <c>offset</c> with <c>snippet.Length</c>.</para>
    /// </summary>
    [TestMethod]
    public void IncompleteSnippetsAreLosslessInBothLanguages()
    {
        string[] snippets = ["", "\r\n\t", "/* open comment", "<!-- open", "<Grid Text=\"unterminated", "var s = \"\"\"\nunfinished", "中文🙂\r\n\"quotes\"", "<![CDATA[<Grid/>]]>", "$@\"double \"\" quote\"", "$$\"\"\"{{value}}\"\"\""];
        foreach (CodeLanguage language in Enum.GetValues<CodeLanguage>())
        foreach (string snippet in snippets)
        {
            var tokens = CodeTokenizer.Tokenize(snippet, language);
            Assert.AreEqual(snippet, string.Concat(tokens.Select(t => snippet.Substring(t.Start, t.Length))));
            int offset = 0;
            foreach (var token in tokens) { Assert.AreEqual(offset, token.Start); Assert.IsGreaterThan(0, token.Length); offset += token.Length; }
            Assert.AreEqual(snippet.Length, offset);
        }
    }

    /// <summary>
    /// 在 CodeTokenizer 场景下核对 <c>tokens.Count(t =&gt; t.Kind == CodeTokenKind.Tag)</c>，期望结果为 <c>15000</c>。
    /// <para>Checks that Large Repeated Snippet Retains Every Character by comparing <c>tokens.Count(t =&gt; t.Kind == CodeTokenKind.Tag)</c> with <c>15000</c>.</para>
    /// </summary>
    [TestMethod]
    public void LargeRepeatedSnippetRetainsEveryCharacter()
    {
        string source = string.Concat(Enumerable.Repeat("<Grid Name=\"data\"><TextBlock Text=\"中文\"/></Grid>\n", 5000));
        var tokens = CodeTokenizer.Tokenize(source, CodeLanguage.Xaml);
        Assert.AreEqual(source.Length, tokens.Sum(t => t.Length));
        Assert.AreEqual(15000, tokens.Count(t => t.Kind == CodeTokenKind.Tag));
    }
}
