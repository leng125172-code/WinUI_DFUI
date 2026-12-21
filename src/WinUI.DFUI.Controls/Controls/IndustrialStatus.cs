// ============================================================================
// 文件名称 / File Name   : IndustrialStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialStatusBadge.cs 拆分 / Extracted from IndustrialStatusBadge.cs
// 功能说明 / Description : 区分 IndustrialStatusBadge 中的 Neutral, Ready, Attention, Fault 等取值，供调用方选择处理分支。
//                          Distinguishes Neutral, Ready, Attention, Fault in IndustrialStatusBadge for callers handling each case.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StatusBadge。
//                          Map view data and interaction results to StatusBadge.
// 关键约束 / Constraints : 文本与颜色须对应同一业务状态。
//                          Keep labels and colors consistent with the same state.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StatusBadge 的状态指示。
/// <para>Coordinates status indication for StatusBadge in Controls.</para>
/// </summary>
public enum IndustrialStatus {
    /// <summary>使用无告警含义的中性外观。 / Use neutral styling without alarm semantics.</summary>
    Neutral,
    /// <summary>当前满足使用条件，后续操作仍可能失败。 / Available now without guaranteeing future success.</summary>
    Ready,
    /// <summary>提示操作员核查当前状态。 / Indicates a condition requiring attention.</summary>
    Attention,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Fault }
