// ============================================================================
// 文件名称 / File Name   : IndustrialConfirmationMode.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialConfirmAction.cs 拆分 / Extracted from IndustrialConfirmAction.cs
// 功能说明 / Description : 区分 IndustrialConfirmAction 中的 Hold, Slide 等取值，供调用方选择处理分支。
//                          Distinguishes Hold, Slide in IndustrialConfirmAction for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ConfirmAction。
//                          Map view data and interaction results to ConfirmAction.
// 关键约束 / Constraints : 取消或中断不得视作确认成功。
//                          Cancellation or interruption cannot count as confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ConfirmAction 的操作确认。
/// <para>Coordinates operator confirmation for ConfirmAction in Controls.</para>
/// </summary>
public enum IndustrialConfirmationMode {
    /// <summary>保持按下直到达到确认时间。 / Maintain input until the confirmation interval elapses.</summary>
    Hold,
    /// <summary>达到滑动确认条件后才触发操作。 / Require the slide threshold before activation.</summary>
    Slide }
