// ============================================================================
// 文件名称 / File Name   : ConfirmationInput.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ConfirmationGesture.cs 拆分 / Extracted from ConfirmationGesture.cs
// 功能说明 / Description : 区分 ConfirmationGesture 中的 None, PointerHold, KeyboardHold, PointerSlide 等取值，供调用方选择处理分支。
//                          Distinguishes None, PointerHold, KeyboardHold, PointerSlide in ConfirmationGesture for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ConfirmationGesture。
//                          Map view data and interaction results to ConfirmationGesture.
// 关键约束 / Constraints : 取消或中断不得视作确认成功。
//                          Cancellation or interruption cannot count as confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

internal enum ConfirmationInput {
    /// <summary>未指定额外状态或原因。 / No additional state or reason is specified.</summary>
    None,
    /// <summary>保持按下直到达到确认时间。 / Maintain input until the confirmation interval elapses.</summary>
    PointerHold,
    /// <summary>保持按下直到达到确认时间。 / Maintain input until the confirmation interval elapses.</summary>
    KeyboardHold,
    /// <summary>达到滑动确认条件后才触发操作。 / Require the slide threshold before activation.</summary>
    PointerSlide,
    /// <summary>达到滑动确认条件后才触发操作。 / Require the slide threshold before activation.</summary>
    KeyboardSlide,
    /// <summary>通过辅助技术发起确认。 / Confirmation via assistive technology.</summary>
    Assisted }
