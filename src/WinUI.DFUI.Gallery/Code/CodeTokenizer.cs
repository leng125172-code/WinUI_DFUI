namespace WinUI.DFUI.Gallery.Code;

internal enum CodeLanguage { Xaml, CSharp }
internal enum CodeTokenKind { Plain, Keyword, Type, String, Comment, Number, Tag, Attribute, Punctuation }
internal readonly record struct CodeToken(CodeTokenKind Kind, int Start, int Length);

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
