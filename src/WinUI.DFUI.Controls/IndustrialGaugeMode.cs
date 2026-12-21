// ============================================================================
// 文件名称 / File Name   : IndustrialGaugeMode.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialRadialGauge.cs 拆分 / Extracted from IndustrialRadialGauge.cs
// 功能说明 / Description : 区分 IndustrialRadialGauge 中的 Radial, Level 等取值，供调用方选择处理分支。
//                          Distinguishes Radial, Level in IndustrialRadialGauge for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 RadialGauge。
//                          Map view data and interaction results to RadialGauge.
// 关键约束 / Constraints : 换算显示位置前核对量程边界，避免零跨度。
//                          Check the range before projecting a value onto a scale.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using ShapePath = Microsoft.UI.Xaml.Shapes.Path;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 RadialGauge 的仪表量程与刻度。
/// <para>Coordinates gauge ranges and ticks for RadialGauge in Controls.</para>
/// </summary>
public enum IndustrialGaugeMode {
    /// <summary>沿圆弧投影量程与读数。 / Project the range and reading along an arc.</summary>
    Radial,
    /// <summary>以填充高度呈现当前量程占比。 / Represent the proportion of the range as a fill level.</summary>
    Level }
