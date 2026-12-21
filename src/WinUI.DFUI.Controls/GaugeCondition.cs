// ============================================================================
// 文件名称 / File Name   : GaugeCondition.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GaugeScale.cs 拆分 / Extracted from GaugeScale.cs
// 功能说明 / Description : 区分 GaugeScale 中的 Normal, Warning, Fault, BelowRange 等取值，供调用方选择处理分支。
//                          Distinguishes Normal, Warning, Fault, BelowRange in GaugeScale for callers handling each case.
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

internal enum GaugeCondition {
    /// <summary>按正常状态呈现。 / Normal operating indication.</summary>
    Normal,
    /// <summary>提示操作员核查当前状态。 / Indicates a condition requiring attention.</summary>
    Warning,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Fault,
    /// <summary>低于量程下界。 / Below the lower range limit.</summary>
    BelowRange,
    /// <summary>高于量程上界。 / Above the upper range limit.</summary>
    AboveRange,
    /// <summary>没有可显示的有效读数。 / No usable reading is available.</summary>
    NoReading,
    /// <summary>量程端点无法构成有效区间。 / The endpoints do not form a valid range.</summary>
    InvalidRange,
    /// <summary>阈值组合不符合范围约束。 / The threshold combination violates range constraints.</summary>
    InvalidThresholds,
    /// <summary>文本无法按预期格式解析。 / Input does not match the required format.</summary>
    InvalidFormat,
    /// <summary>显示参数不符合控件约束。 / Presentation settings violate control constraints.</summary>
    InvalidAppearance }
