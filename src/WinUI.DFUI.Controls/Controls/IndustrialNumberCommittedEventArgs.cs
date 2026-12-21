// ============================================================================
// 文件名称 / File Name   : IndustrialNumberCommittedEventArgs.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialNumPad.cs 拆分 / Extracted from IndustrialNumPad.cs
// 功能说明 / Description : 将 Value 等关联数据传给 IndustrialNumPad，保持同一份上下文。
//                          Groups Value in a single IndustrialNumberCommittedEventArgs context for IndustrialNumPad.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NumPad。
//                          Map view data and interaction results to NumPad.
// 关键约束 / Constraints : 输入确认前不写回原值。
//                          Commit only on confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 NumPad 中隔离 IndustrialNumberCommittedEventArgs 的数字键盘。
/// <para>Isolates numeric entry for IndustrialNumberCommittedEventArgs within NumPad.</para>
/// </summary>
public sealed class IndustrialNumberCommittedEventArgs : EventArgs
{
    internal IndustrialNumberCommittedEventArgs(double value) => Value = value;
    /// <summary>
    /// 供 IndustrialNumberCommittedEventArgs 处理数字键盘时使用的 Value，按 double 契约传递。
    /// <para>Carries value as double for numeric entry in IndustrialNumberCommittedEventArgs.</para>
    /// </summary>
    public double Value { get; }
}
