// ============================================================================
// 文件名称 / File Name   : GaugeReading.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GaugeScale.cs 拆分 / Extracted from GaugeScale.cs
// 功能说明 / Description : 将 Condition, HasScale, HasReading, Fraction 等关联数据传给 GaugeScale，保持同一份上下文。
//                          Groups Condition, HasScale, HasReading, Fraction in a single GaugeReading context for GaugeScale.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 GaugeScale。
//                          Map view data and interaction results to GaugeScale.
// 关键约束 / Constraints : 换算显示位置前核对量程边界，避免零跨度。
//                          Check the range before projecting a value onto a scale.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;

namespace WinUI.DFUI.Controls;

internal readonly record struct GaugeReading(GaugeCondition Condition, bool HasScale, bool HasReading, double Fraction, double NormalEnd, double WarningEnd);
