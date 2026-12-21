// ============================================================================
// 文件名称 / File Name   : CodeToken.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Code
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CodeTokenizer.cs 拆分 / Extracted from CodeTokenizer.cs
// 功能说明 / Description : 将 Kind, Start, Length 等关联数据传给 CodeTokenizer，保持同一份上下文。
//                          Groups Kind, Start, Length in a single CodeToken context for CodeTokenizer.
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

internal readonly record struct CodeToken(CodeTokenKind Kind, int Start, int Length);
