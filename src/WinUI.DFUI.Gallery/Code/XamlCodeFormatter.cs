// ============================================================================
// 文件名称 / File Name   : XamlCodeFormatter.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Code
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Code 中组织 XamlCodeFormatter 的表单输入与校验。
//                          Coordinates form input and validation for XamlCodeFormatter in Code.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 XamlCodeFormatter。
//                          Map view data and interaction results to XamlCodeFormatter.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace WinUI.DFUI.Gallery.Code;

/// <summary>Formats complete XAML examples without rewriting attribute values or mixed text.</summary>
internal static partial class XamlCodeFormatter
{
    private static readonly HashSet<string> TextElements = new(StringComparer.Ordinal)
        { "TextBlock", "Run", "Span", "Paragraph", "Bold", "Italic", "Underline", "Hyperlink", "LineBreak", "String" };
    private static readonly HashSet<string> InlineElements = new(StringComparer.Ordinal)
        { "Run", "Span", "Paragraph", "Bold", "Italic", "Underline", "Hyperlink", "LineBreak" };

    internal static string Format(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (string.IsNullOrWhiteSpace(source) || source.Length > 1_000_000) return source;
        try
        {
            using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings
                { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1_000_000 });
            var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
            var items = new List<object>(); var stack = new Stack<Element>(); var elements = new List<Element>();
            int i = 0;
            while (i < source.Length)
            {
                int start = i;
                if (source[i] != '<')
                {
                    int end = source.IndexOf('<', i); i = end < 0 ? source.Length : end;
                    Add(source[start..i]); continue;
                }
                string? terminator = source.AsSpan(i).StartsWith("<!--", StringComparison.Ordinal) ? "-->" :
                    source.AsSpan(i).StartsWith("<![CDATA[", StringComparison.Ordinal) ? "]]>" :
                    source.AsSpan(i).StartsWith("<?", StringComparison.Ordinal) ? "?>" : null;
                if (terminator is not null)
                {
                    i = source.IndexOf(terminator, i, StringComparison.Ordinal) + terminator.Length;
                    Add(source[start..i]); continue;
                }
                char quote = '\0';
                for (; i < source.Length; i++)
                {
                    char c = source[i];
                    if (quote != '\0') { if (c == quote) quote = '\0'; }
                    else if (c is '\'' or '"') quote = c;
                    else if (c == '>') { i++; break; }
                }
                string tag = source[start..i];
                if (tag.StartsWith("</", StringComparison.Ordinal))
                {
                    var node = stack.Pop(); node.Close = tag; node.End = i;
                }
                else
                {
                    var node = new Element(start, tag) { End = i }; Add(node); elements.Add(node);
                    if (!tag.EndsWith("/>", StringComparison.Ordinal)) stack.Push(node);
                }
            }
            var xml = document.Root!.DescendantsAndSelf().ToArray();
            if (elements.Count != xml.Length) return source;
            for (int index = 0; index < elements.Count; index++) elements[index].Xml = xml[index];
            return string.Join("\n", items.Where(Significant).Select(item => Render(item, 0, false)));

            void Add(object item) { if (stack.TryPeek(out var parent)) parent.Children.Add(item); else items.Add(item); }
            string Render(object item, int depth, bool inheritedPreserve)
            {
                string indent = new(' ', depth * 4);
                if (item is string raw) return indent + raw;
                var node = (Element)item; var element = node.Xml!;
                bool preserve = (string?)element.Attribute(XNamespace.Xml + "space") switch
                    { "preserve" => true, "default" => false, _ => inheritedPreserve };
                bool mixed = TextElements.Contains(element.Name.LocalName) ||
                    element.Elements().Any(e => InlineElements.Contains(e.Name.LocalName)) ||
                    node.Children.OfType<string>().Any(raw => raw.Length > 0 && raw[0] != '<' && !string.IsNullOrWhiteSpace(raw)) ||
                    element.Nodes().OfType<XText>().Any(t => t is XCData || !string.IsNullOrWhiteSpace(t.Value)) ||
                    (!element.HasElements && element.Nodes().OfType<XText>().Any());
                if (depth >= 64) return indent + source[node.Start..node.End];
                if (preserve || mixed) return indent + FormatTag(node.Open, depth) + source[(node.Start + node.Open.Length)..node.End];
                string opening = FormatTag(node.Open, depth);
                if (node.Close is null) return indent + opening;
                var children = node.Children.Where(Significant).ToArray();
                if (children.Length == 0) return indent + opening + node.Close;
                return indent + opening + "\n" + string.Join("\n", children.Select(c => Render(c, depth + 1, preserve))) + "\n" + indent + node.Close;
            }
        }
        catch (XmlException) { return source; }
    }

    private static bool Significant(object item) => item is not string text || !string.IsNullOrWhiteSpace(text);
    private static string FormatTag(string tag, int depth)
    {
        int endName = 1;
        while (endName < tag.Length && !char.IsWhiteSpace(tag[endName]) && tag[endName] is not ('/' or '>')) endName++;
        string name = tag[..endName];
        var attributes = Attribute().Matches(tag[endName..]).Select(m => m.Value.Trim()).ToArray();
        bool empty = tag.EndsWith("/>", StringComparison.Ordinal);
        string close = empty ? " />" : ">";
        if (attributes.Length <= 1 && tag.Length <= 100)
            return name + (attributes.Length == 0 ? "" : " " + attributes[0]) + close;
        return name + "\n" + string.Join("\n", attributes.Select(a => new string(' ', (depth + 1) * 4) + a)) + close;
    }

    [GeneratedRegex("[^\\s=/>]+\\s*=\\s*(?:\"[^\"]*\"|'[^']*')", RegexOptions.CultureInvariant)]
    private static partial Regex Attribute();
    private sealed class Element(int start, string open)
    {
        internal int Start { get; } = start;
        internal int End { get; set; }
        internal string Open { get; } = open;
        internal string? Close { get; set; }
        internal XElement? Xml { get; set; }
        internal List<object> Children { get; } = [];
    }
}
