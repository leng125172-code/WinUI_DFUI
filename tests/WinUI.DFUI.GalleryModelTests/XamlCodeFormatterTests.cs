using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Code;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class XamlCodeFormatterTests
{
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

    [TestMethod]
    public void AttributeQuotesEntitiesBindingsAndLineBreaksAreNotRewritten()
    {
        const string source = "<Grid xmlns:x='urn:x' Tag='A &amp; &quot;B&quot;' DataContext=\"{Binding Path=Value, ConverterParameter='a > b'}\"><Button Content='{}{Binding Literal}&#10;甲'/></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        foreach (string value in new[] { "xmlns:x='urn:x'", "Tag='A &amp; &quot;B&quot;'", "DataContext=\"{Binding Path=Value, ConverterParameter='a > b'}\"", "Content='{}{Binding Literal}&#10;甲'" })
            StringAssert.Contains(formatted, value);
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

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

    [TestMethod]
    public void TextBlocksAsLayoutChildrenDoNotPreventFormattingTheirParent()
    {
        const string source = "<Grid><TextBlock Text='甲'/><StackPanel><TextBlock Text='乙'/><Button Content='Run'/></StackPanel></Grid>";
        string formatted = XamlCodeFormatter.Format(source);
        StringAssert.Contains(formatted, "<Grid>\n    <TextBlock Text='甲' />\n    <StackPanel>\n        <TextBlock Text='乙' />\n        <Button Content='Run' />");
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
    }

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

    [TestMethod]
    public void IncompleteInvalidAndDtdSnippetsFallBackToOriginalText()
    {
        foreach (string source in new[] { "", " \r\n", "<Grid Text=\"unfinished", "<Grid><Button/></Other>", "<!DOCTYPE Grid [<!ENTITY x 'test'>]><Grid>&x;</Grid>", new string('x', 1_000_001) })
            Assert.AreEqual(source, XamlCodeFormatter.Format(source));
    }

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

    [TestMethod]
    public void DeepDocumentsAreBoundedAndRemainValid()
    {
        string source = string.Concat(Enumerable.Repeat("<Grid>", 300)) + "<Button/>" + string.Concat(Enumerable.Repeat("</Grid>", 300));
        string formatted = XamlCodeFormatter.Format(source);
        Assert.IsTrue(XNode.DeepEquals(XElement.Parse(source), XElement.Parse(formatted)));
        Assert.AreEqual(formatted, XamlCodeFormatter.Format(formatted));
    }
}
