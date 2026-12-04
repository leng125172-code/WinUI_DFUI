using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Code;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class CodeTokenizerTests
{
    private static string[] Text(string source, CodeLanguage language, CodeTokenKind kind) =>
        CodeTokenizer.Tokenize(source, language).Where(t => t.Kind == kind).Select(t => source.Substring(t.Start, t.Length)).ToArray();

    [TestMethod]
    public void ScreenshotCSharpHasKeywordsTypesAndStrings()
    {
        const string source = "using Microsoft.UI.Xaml.Markup;\nvar sample = (IndustrialDataList)XamlReader.Load(\"<Grid/>\");";
        CollectionAssert.AreEqual(new[] { "using", "var" }, Text(source, CodeLanguage.CSharp, CodeTokenKind.Keyword));
        CollectionAssert.Contains(Text(source, CodeLanguage.CSharp, CodeTokenKind.Type), "IndustrialDataList");
        CollectionAssert.Contains(Text(source, CodeLanguage.CSharp, CodeTokenKind.String), "\"<Grid/>\"");
    }

    [TestMethod]
    public void XamlSeparatesTagsAttributesValuesAndComments()
    {
        const string source = "<!-- demo -->\n<c:IndustrialRadialGauge Value=\"65\" Unit='MPa' />";
        CollectionAssert.Contains(Text(source, CodeLanguage.Xaml, CodeTokenKind.Tag), "c:IndustrialRadialGauge");
        CollectionAssert.AreEqual(new[] { "Value", "Unit" }, Text(source, CodeLanguage.Xaml, CodeTokenKind.Attribute));
        CollectionAssert.AreEqual(new[] { "\"65\"", "'MPa'" }, Text(source, CodeLanguage.Xaml, CodeTokenKind.String));
        CollectionAssert.Contains(Text(source, CodeLanguage.Xaml, CodeTokenKind.Comment), "<!-- demo -->");
    }

    [TestMethod]
    public void RawStringCanContainXmlQuotesAndCommentMarkers()
    {
        string raw = "\"\"\"\n<Grid Value=\"//hello\" />\n\"\"\"";
        CollectionAssert.AreEqual(new[] { raw }, Text("var x = " + raw + ";", CodeLanguage.CSharp, CodeTokenKind.String));
    }

    [TestMethod]
    public void VerbatimEscapesAndCharacterLiteralsDoNotStartComments()
    {
        const string source = "var x = @\"C:\\folder\\\"; var y = '\\''; // actual comment";
        Assert.AreEqual(2, Text(source, CodeLanguage.CSharp, CodeTokenKind.String).Length);
        CollectionAssert.AreEqual(new[] { "// actual comment" }, Text(source, CodeLanguage.CSharp, CodeTokenKind.Comment));
    }

    [TestMethod]
    public void MarkupDelimitersInsideAttributeAreNotTags()
    {
        const string source = "<TextBlock Text=\"a > b / c\" Foreground=\"{ThemeResource DfInk}\"/>";
        Assert.AreEqual(1, Text(source, CodeLanguage.Xaml, CodeTokenKind.Tag).Length);
        Assert.AreEqual(2, Text(source, CodeLanguage.Xaml, CodeTokenKind.String).Length);
    }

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

    [TestMethod]
    public void LargeRepeatedSnippetRetainsEveryCharacter()
    {
        string source = string.Concat(Enumerable.Repeat("<Grid Name=\"data\"><TextBlock Text=\"中文\"/></Grid>\n", 5000));
        var tokens = CodeTokenizer.Tokenize(source, CodeLanguage.Xaml);
        Assert.AreEqual(source.Length, tokens.Sum(t => t.Length));
        Assert.AreEqual(15000, tokens.Count(t => t.Kind == CodeTokenKind.Tag));
    }
}
