// ============================================================================
// 文件名称 / File Name   : DfuiShortcutStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 处理 ShortcutService 中的快捷键路由。
//                          Handles shortcut dispatch in ShortcutService.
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
/// 处理 ShortcutService 中的快捷键路由。
/// <para>Handles shortcut dispatch in ShortcutService.</para>
/// </summary>
public enum DfuiShortcutStatus {
    /// <summary>动作已执行完毕。 / The action finished.</summary>
    Executed,
    /// <summary>未匹配到当前请求的目标。 / No target matched the request.</summary>
    NotFound,
    /// <summary>未启用，不能发起该操作。 / is disabled. Do not start this operation.</summary>
    Disabled,
    /// <summary>已有操作占用当前执行槽。 / The execution slot is busy.</summary>
    Busy,
    /// <summary>按当前策略抑制本次处理。 / Suppressed by the active policy.</summary>
    Suppressed,
    /// <summary>目标窗口已关闭，不再向其派发操作。 / Do not dispatch to the closed window.</summary>
    WindowClosed,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Cancelled,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Failed }
