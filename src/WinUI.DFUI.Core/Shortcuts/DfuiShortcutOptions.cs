// ============================================================================
// 文件名称 / File Name   : DfuiShortcutOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 将 AllowInTextInput 等关联数据传给 IDfuiShortcutService，保持同一份上下文。
//                          Groups AllowInTextInput in a single DfuiShortcutOptions context for IDfuiShortcutService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Shortcuts 内协调调用方和 ShortcutService 的数据边界。
//                          Coordinates data exchanged with ShortcutService in Shortcuts.
// 关键约束 / Constraints : 按活动窗口和焦点匹配，避免一次按键触发多个操作。
//                          Scope dispatch to the active window and focus to prevent duplicate execution.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Windows.System;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Shortcuts;

/// <summary>
/// 在 ShortcutService 中隔离 DfuiShortcutOptions 的快捷键路由。
/// <para>Isolates shortcut dispatch for DfuiShortcutOptions within ShortcutService.</para>
/// </summary>
public sealed class DfuiShortcutOptions
{
    /// <summary>
    /// 供 DfuiShortcutOptions 在处理 Allow In Text Input 条件时选择分支，状态变化后需重新判断。
    /// <para>Allows unhandled application gestures in a text editor. Native editing gestures remain protected.</para>
    /// </summary>
    public bool AllowInTextInput { get; init; }
}
