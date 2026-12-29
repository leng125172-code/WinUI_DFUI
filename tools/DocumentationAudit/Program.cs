// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : DocumentationAudit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-16
// 修改记录 / History     : 2026-12-16 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 处理模板条件参数文档 / Preserve conditional template parameter docs
//                          2026-12-29 Codex 按注释边界读取完整文件头 / Read the entire leading comment without scanning code
// 功能说明 / Description : 检查版本库中代码文件的双语文件头与 C# 文档结构。
//                          Checks bilingual source headers and C# documentation structure in tracked files.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-16
// 核心职责 / Core Duty   : 以文件和声明位置输出缺项，供逐批修改和复核。
//                          Reports gaps by file and declaration for incremental review.
// 关键约束 / Constraints : 静态解析不执行被检查代码，也不能替代业务语义审核。
//                          Static parsing neither executes inspected code nor certifies the accuracy of its documentation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

var root = Path.GetFullPath(args.FirstOrDefault() ?? ".");
var git = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true };
git.ArgumentList.Add("ls-files");
// [AI-Note] 拆分时新增文件可能尚未暂存。只检查当前工作区，排除 Git 忽略的构建产物。
// [AI-Note] Include unstaged split files while excluding ignored build products.
git.ArgumentList.Add("--cached");
git.ArgumentList.Add("--others");
git.ArgumentList.Add("--exclude-standard");
git.ArgumentList.Add("-z");
using var process = Process.Start(git) ?? throw new InvalidOperationException("Git unavailable.");
var paths = process.StandardOutput.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
process.WaitForExit();
if (process.ExitCode != 0) return 2;
var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    ".cs", ".py", ".ps1", ".psm1", ".sh", ".cmd", ".bat", ".c", ".h", ".cpp", ".xaml", ".csproj",
    ".proj", ".props", ".targets", ".yml", ".yaml", ".manifest", ".resw", ".config", ".slnx", ".svg"
};
var files = new List<object>();
int errors = 0;
foreach (string path in paths.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
{
    // [AI-Note] 对生成模板检查其目标语言，避免漏掉双扩展名的代码输入。
    // [AI-Note] Use the target language for templates so compound source extensions are covered.
    string target = path.EndsWith(".in", StringComparison.OrdinalIgnoreCase) ? path[..^3] : path;
    string extension = Path.GetExtension(target).ToLowerInvariant();
    if (!targets.Contains(extension)) continue;
    var issues = new List<string>();
    var sourceFile = new FileInfo(Path.Combine(root, path));
    if (!sourceFile.Exists || sourceFile.LinkTarget is not null) continue;
    string text = File.ReadAllText(sourceFile.FullName);
    var header = LeadingComment(text);
    foreach (string key in new[] { "文件名称 / File Name", "项目/模块 / Module", "创建人员 / Author",
        "创建时间 / Created", "修改记录 / History", "功能说明 / Description" })
        if (!header.Contains(key, StringComparison.Ordinal)) { issues.Add("header"); break; }
    if (!issues.Contains("header") && !header.Contains(Path.GetFileName(path), StringComparison.Ordinal))
        issues.Add("filename");
    if (header.Contains("[AI-Generated]", StringComparison.Ordinal))
        foreach (string key in new[] { "生成工具 / AI Tool", "生成时间 / Generated", "核心职责 / Core Duty",
            "关键约束 / Constraints", "审核状态 / Review" })
            if (!header.Contains(key, StringComparison.Ordinal)) issues.Add(key);
    if (header.Length != 0)
    {
        string prefix = extension switch
        {
            ".cs" or ".cpp" or ".c" or ".h" => "//",
            ".sh" or ".py" or ".ps1" or ".psm1" or ".yml" or ".yaml" => "#",
            ".cmd" or ".bat" => "rem ",
            _ => "<!--"
        };
        var start = header.TrimStart();
        if (start.StartsWith("<?xml", StringComparison.Ordinal) && start.Contains("?>", StringComparison.Ordinal))
            start = start[(start.IndexOf("?>", StringComparison.Ordinal) + 2)..].TrimStart();
        if (start.StartsWith("@echo off", StringComparison.OrdinalIgnoreCase)) start = start[9..].TrimStart();
        bool block = prefix == "//" && start.StartsWith("/*", StringComparison.Ordinal)
            || prefix == "#" && extension is ".ps1" or ".psm1" && start.StartsWith("<#", StringComparison.Ordinal);
        if (!block && !start.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) issues.Add("comment-syntax");
    }
    // [AI-Note] 人工签名与单测结果分开核对，避免把测试勾选误作人工批准。
    // [AI-Note] Inspect the review field independently of the test checkbox.
    if (Regex.IsMatch(header, @"审核状态 / Review\s*:\s*\[[xX]\]"))
    {
        if (!Regex.IsMatch(header, @"审核人员 / Reviewer[ \t]*:[ \t]*[^\s\[<]"))
            issues.Add("missing-reviewer");
        var reviewed = Regex.Match(header, @"审核时间 / Reviewed\s*:[ \t]*(\d{4}-\d{2}-\d{2})\b");
        if (!DateOnly.TryParseExact(reviewed.Groups[1].Value, "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            issues.Add("invalid-review-date");
    }
    int declarations = 0, incomplete = 0;
    if (extension == ".cs")
    {
        // [AI-Note] 模板指令会把构造函数文档分成两段。只合并包围参数说明的指令，保留原行号。
        // [AI-Note] Join parameter docs split by template directives without changing source line numbers.
        if (path.StartsWith("src/WinUI.DFUI.Templates/templates/", StringComparison.Ordinal))
        {
            text = Regex.Replace(text,
                @"(?m)^([ \t]*)// #if \([a-zA-Z0-9_-]+\)(\r?\n(?:[ \t]*/// <param [^\r\n]+</param>\r?\n)+)[ \t]*// #endif(?=\r?$)",
                "$1///$2$1///");
        }

        // [AI-Note] 分别解析默认和启用条件符号的源码，按源码偏移去重，避免重复计算公共声明。
        // [AI-Note] Parse default and enabled symbols separately and deduplicate declarations by source offset.
        var symbols = Regex.Matches(text, @"(?m)^\s*#(?:if|elif)\s+([^\r\n/]+)")
            .SelectMany(m => Regex.Matches(m.Groups[1].Value, @"[A-Za-z_]\w*").Select(v => v.Value))
            .Where(name => name is not ("true" or "false")).Distinct().ToArray();
        var seen = new HashSet<int>();
        var topLevelNames = new HashSet<string>(StringComparer.Ordinal);
        IEnumerable<string[]> profiles = new[] { Array.Empty<string>(), symbols }
            .Concat(symbols.Length > 1 ? symbols.Select(s => new[]{s}) : []);
        foreach (var profile in profiles.Take(symbols.Length == 0 ? 1 : int.MaxValue))
        {
            var options = new CSharpParseOptions(LanguageVersion.Preview, documentationMode: DocumentationMode.Parse,
                preprocessorSymbols: profile);
            var tree = CSharpSyntaxTree.ParseText(text, options);
            foreach (var node in tree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>())
            {
                if (node is BaseNamespaceDeclarationSyntax or GlobalStatementSyntax) continue;
                // [AI-Note] 按文件汇总各编译条件下的顶层类型，保留嵌套实现和同名分部定义。
                // [AI-Note] Count distinct top-level names across build profiles, excluding nested helpers.
                if (path.StartsWith("src/", StringComparison.Ordinal) &&
                    node.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
                {
                    if (node is BaseTypeDeclarationSyntax type) topLevelNames.Add(type.Identifier.ValueText);
                    if (node is DelegateDeclarationSyntax callback) topLevelNames.Add(callback.Identifier.ValueText);
                    if (topLevelNames.Count > 1 && !issues.Contains("multiple-top-level-types"))
                        issues.Add("multiple-top-level-types");
                }
                var modifiers = node.Modifiers;
                bool exported = modifiers.Any(SyntaxKind.PublicKeyword) || modifiers.Any(SyntaxKind.ProtectedKeyword)
                    || node is EnumMemberDeclarationSyntax || node.Parent is InterfaceDeclarationSyntax &&
                        !modifiers.Any(SyntaxKind.PrivateKeyword) && !modifiers.Any(SyntaxKind.InternalKeyword);
                if (!exported || !seen.Add(node.SpanStart)) continue;
                declarations++;
                int before = issues.Count;
                var line = tree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
                var docs = node.GetLeadingTrivia().Select(t => t.GetStructure()).OfType<DocumentationCommentTriviaSyntax>().LastOrDefault();
                if (docs == null) { incomplete++; issues.Add($"{line}:missing"); continue; }
                string source = Regex.Replace(docs.ToFullString(), @"(?m)^\s*/// ?", "");
                XElement xml;
                try { xml = XElement.Parse("<doc>" + source + "</doc>"); }
                catch (System.Xml.XmlException) { incomplete++; issues.Add($"{line}:xml"); continue; }
                bool inherit = xml.Element("inheritdoc") != null;
                if (!inherit && xml.Element("summary") == null) issues.Add($"{line}:summary");
                foreach (var item in xml.Elements().Where(e => e.Name.LocalName is "summary" or "remarks"))
                {
                    if (node is EnumMemberDeclarationSyntax && item.Name.LocalName == "summary")
                    {
                        if (!Pair(item)) issues.Add($"{line}:enum");
                    }
                    else if (!Chinese(string.Concat(item.Nodes().OfType<XText>().Select(t => t.Value))) ||
                        !item.Elements("para").Any(e => English(e.Value)))
                        issues.Add($"{line}:{item.Name.LocalName}");
                }
                foreach (var item in xml.Elements().Where(e => e.Name.LocalName is "param" or "typeparam" or "returns" or "exception"))
                    if (!Pair(item)) issues.Add($"{line}:{item.Name.LocalName}");
                if (inherit)
                {
                    if (issues.Count > before) incomplete++;
                    continue;
                }
                foreach (var parameter in node.ChildNodes().OfType<BaseParameterListSyntax>().SelectMany(l => l.Parameters))
                    Require("param", parameter.Identifier.ValueText);
                foreach (var parameter in node.ChildNodes().OfType<TypeParameterListSyntax>().SelectMany(l => l.Parameters))
                    Require("typeparam", parameter.Identifier.ValueText);
                if (node is MethodDeclarationSyntax method && method.ReturnType.ToString() != "void" && xml.Element("returns") == null)
                    issues.Add($"{line}:returns");
                if (issues.Count > before) incomplete++;
                void Require(string tag, string name)
                {
                    if (!xml.Elements(tag).Any(e => e.Attribute("name")?.Value == name)) issues.Add($"{line}:{tag}:{name}");
                }
            }
        }
    }
    files.Add(new { path, extension, declarations, incomplete, issues });
    errors += issues.Count;
}
Console.WriteLine(JsonSerializer.Serialize(new { errors, files }));
return errors == 0 ? 0 : 1;

static bool Chinese(string s) => Regex.IsMatch(s, @"[\u3400-\u9fff]");
static bool English(string s) => Regex.IsMatch(s, "[A-Za-z]{2,}");
static bool Pair(XElement element) => element.Value.Trim().Split(" / ", 2) is [var zh, var en]
    && Chinese(zh) && English(en) && !element.Value.Trim().Contains('\n');

// [AI-Note] 历史记录会超过 28 行。只检查首个连续注释，不能从代码或后续文档中补齐缺失字段。
// [AI-Note] History may exceed 28 lines. Never satisfy a missing header field from code or later documentation.
static string LeadingComment(string source)
{
    string body = source.TrimStart();
    int end = body.StartsWith("<?xml", StringComparison.Ordinal) ? body.IndexOf("?>", StringComparison.Ordinal) : -1;
    if (end >= 0)
        body = body[(end + 2)..].TrimStart();
    if (body.StartsWith("@echo off", StringComparison.OrdinalIgnoreCase))
        body = body[9..].TrimStart();
    foreach (var (open, close) in new[] { ("<!--", "-->"), ("/*", "*/"), ("<#", "#>") })
    {
        if (!body.StartsWith(open, StringComparison.Ordinal)) continue;
        int finish = body.IndexOf(close, open.Length, StringComparison.Ordinal);
        return finish < 0 ? string.Empty : body[..(finish + close.Length)];
    }
    var prefix = new[] { "//", "#", "rem " }
        .FirstOrDefault(value => body.StartsWith(value, StringComparison.OrdinalIgnoreCase));
    if (prefix is null) return string.Empty;
    int offset = 0;
    while (offset < body.Length)
    {
        int newline = body.IndexOf('\n', offset);
        int next = newline >= 0 ? newline + 1 : body.Length;
        var line = body.AsSpan(offset, next - offset).TrimStart();
        if (!line.StartsWith(prefix.AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("///", StringComparison.Ordinal)) break;
        offset = next;
    }
    return body[..offset];
}
