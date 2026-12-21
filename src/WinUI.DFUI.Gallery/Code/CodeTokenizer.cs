// ============================================================================
// 文件名称 / File Name   : CodeTokenizer.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Code
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Code 中组织 CodeTokenizer 的代码展示与格式处理。
//                          Coordinates source presentation for CodeTokenizer in Code.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 CodeTokenizer。
//                          Map view data and interaction results to CodeTokenizer.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Code;

/// <summary>Lossless presentation lexer, not a compiler. No evaluation, reflection or markup execution.</summary>
internal static class CodeTokenizer
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "using", "namespace", "public", "private", "protected", "internal", "sealed", "partial", "class", "record",
        "struct", "interface", "enum", "static", "readonly", "const", "new", "var", "void", "string", "int", "double",
        "float", "decimal", "bool", "object", "null", "true", "false", "return", "async", "await", "if", "else", "switch",
        "case", "default", "break", "for", "foreach", "while", "in", "out", "ref", "get", "set", "init", "required",
        "this", "base", "throw", "try", "catch", "finally", "is", "not", "as", "typeof", "nameof", "with", "yield", "event"
    };

    internal static IReadOnlyList<CodeToken> Tokenize(string source, CodeLanguage language)
    {
        ArgumentNullException.ThrowIfNull(source);
        List<CodeToken> tokens = [];
        int i = 0;
        bool inTag = false, tagName = false;
        while (i < source.Length)
        {
            int start = i;
            CodeTokenKind kind;
            if (language == CodeLanguage.Xaml)
            {
                if (At("<!--")) { kind = CodeTokenKind.Comment; Through("-->", 4); }
                else if (At("<![CDATA[")) { kind = CodeTokenKind.String; Through("]]>", 9); }
                else if (source[i] == '<')
                {
                    kind = CodeTokenKind.Punctuation; i++;
                    if (i < source.Length && source[i] is '/' or '?' or '!') i++;
                    inTag = tagName = true;
                }
                else if (inTag && source[i] is '\'' or '"')
                {
                    kind = CodeTokenKind.String; char quote = source[i++];
                    while (i < source.Length && source[i] != quote) i++;
                    if (i < source.Length) i++;
                }
                else if (inTag && Name(source[i]))
                {
                    kind = tagName ? CodeTokenKind.Tag : CodeTokenKind.Attribute;
                    tagName = false; while (i < source.Length && Name(source[i])) i++;
                }
                else if (inTag && source[i] is '>' or '/' or '=' or '?')
                {
                    kind = CodeTokenKind.Punctuation;
                    if (source[i++] == '>') inTag = tagName = false;
                }
                else { kind = CodeTokenKind.Plain; i++; }
            }
            else if (At("//"))
            {
                kind = CodeTokenKind.Comment; while (i < source.Length && source[i] != '\n') i++;
            }
            else if (At("/*")) { kind = CodeTokenKind.Comment; Through("*/", 2); }
            else if (StringPrefix(source, i, out int quoteIndex, out bool verbatim))
            {
                kind = CodeTokenKind.String;
                char quote = source[quoteIndex]; int count = 1;
                if (quote == '"') while (quoteIndex + count < source.Length && source[quoteIndex + count] == '"') count++;
                if (count >= 3)
                {
                    i = quoteIndex + count;
                    int closing = source.IndexOf(new string('"', count), i, StringComparison.Ordinal);
                    i = closing < 0 ? source.Length : closing + count;
                }
                else
                {
                    i = quoteIndex + 1;
                    while (i < source.Length)
                    {
                        if (!verbatim && source[i] == '\\') { i = Math.Min(source.Length, i + 2); continue; }
                        if (source[i++] != quote) continue;
                        if (verbatim && i < source.Length && source[i] == quote) { i++; continue; }
                        break;
                    }
                }
            }
            else if (char.IsDigit(source[i]))
            {
                kind = CodeTokenKind.Number; i++;
                while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] is '.' or '_')) i++;
            }
            else if (char.IsLetter(source[i]) || source[i] is '_' or '@')
            {
                i++; while (i < source.Length && (char.IsLetterOrDigit(source[i]) || source[i] == '_')) i++;
                string word = source[start..i];
                kind = Keywords.Contains(word) ? CodeTokenKind.Keyword : char.IsUpper(word[0]) ? CodeTokenKind.Type : CodeTokenKind.Plain;
            }
            else { kind = char.IsWhiteSpace(source[i]) ? CodeTokenKind.Plain : CodeTokenKind.Punctuation; i++; }
            if (tokens.Count > 0 && tokens[^1].Kind == kind)
            {
                var previous = tokens[^1]; tokens[^1] = previous with { Length = previous.Length + i - start };
            }
            else tokens.Add(new(kind, start, i - start));
        }
        return tokens.AsReadOnly();

        bool At(string value) => source.AsSpan(i).StartsWith(value, StringComparison.Ordinal);
        void Through(string closing, int prefix)
        {
            int end = source.IndexOf(closing, i + prefix, StringComparison.Ordinal);
            i = end < 0 ? source.Length : end + closing.Length;
        }
    }

    private static bool Name(char c) => char.IsLetterOrDigit(c) || c is '_' or ':' or '.' or '-';
    private static bool StringPrefix(string text, int start, out int quote, out bool verbatim)
    {
        quote = start; verbatim = false;
        // C# permits $@ and @$ prefixes and multiple $ for raw interpolated strings.
        while (quote < text.Length && text[quote] == '$') quote++;
        if (quote < text.Length && text[quote] == '@')
        {
            verbatim = true; quote++;
            if (quote < text.Length && text[quote] == '$') quote++;
        }
        return quote < text.Length && (text[quote] == '"' || (quote == start && text[quote] == '\''));
    }
}
