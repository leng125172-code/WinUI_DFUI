// ============================================================================
// 文件名称 / File Name   : NumPadError.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 NumPadDraft.cs 拆分 / Extracted from NumPadDraft.cs
// 功能说明 / Description : 区分 NumPadDraft 中的 None, Incomplete, Range, Integer 等取值，供调用方选择处理分支。
//                          Distinguishes None, Incomplete, Range, Integer in NumPadDraft for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NumPadDraft。
//                          Map view data and interaction results to NumPadDraft.
// 关键约束 / Constraints : 输入确认前不写回原值。
//                          Commit only on confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;

namespace WinUI.DFUI.Controls;

internal enum NumPadError {
    /// <summary>未指定额外状态或原因。 / No additional state or reason is specified.</summary>
    None,
    /// <summary>当前信息不足以确认最终结果。 / Available evidence cannot establish the final outcome.</summary>
    Incomplete,
    /// <summary>数值超出允许范围。 / The value lies outside the allowed range.</summary>
    Range,
    /// <summary>仅允许整数输入。 / Restrict input to whole numbers.</summary>
    Integer,
    /// <summary>输入策略不允许负值。 / The input policy excludes negative values.</summary>
    Negative,
    /// <summary>超出当前表示范围或可用容量。 / Outside the available range or capacity.</summary>
    Overflow,
    /// <summary>当前输入不满足已配置的录入规则。 / Input violates the configured entry policy.</summary>
    Policy }
