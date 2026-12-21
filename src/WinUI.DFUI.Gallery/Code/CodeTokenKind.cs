// ============================================================================
// 文件名称 / File Name   : CodeTokenKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Code
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CodeTokenizer.cs 拆分 / Extracted from CodeTokenizer.cs
// 功能说明 / Description : 区分 CodeTokenizer 中的 Plain, Keyword, Type, String 等取值，供调用方选择处理分支。
//                          Distinguishes Plain, Keyword, Type, String in CodeTokenizer for callers handling each case.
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

internal enum CodeTokenKind {
    /// <summary>无需语法着色的普通片段。 / Plain span without syntax-specific highlighting.</summary>
    Plain,
    /// <summary>由语言保留的关键字标记。 / Reserved language keyword token.</summary>
    Keyword,
    /// <summary>类型名使用独立的着色规则。 / Apply type-name highlighting.</summary>
    Type,
    /// <summary>按文本解码，保留空串与缺值的区别。 / Decode text while distinguishing empty content from a missing value.</summary>
    String,
    /// <summary>仅用于说明的源代码片段。 / Non-executable documentation span.</summary>
    Comment,
    /// <summary>按数值而非文本处理。 / Interpret the value as numeric data.</summary>
    Number,
    /// <summary>标识 XAML 元素边界。 / Marks XAML element boundaries.</summary>
    Tag,
    /// <summary>元素属性名称。 / Element attribute name.</summary>
    Attribute,
    /// <summary>分隔标记的标点符号。 / Punctuation separating tokens.</summary>
    Punctuation }
