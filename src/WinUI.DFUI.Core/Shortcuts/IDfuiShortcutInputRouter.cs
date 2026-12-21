// ============================================================================
// 文件名称 / File Name   : IDfuiShortcutInputRouter.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 为 IDfuiShortcutService 提供 TryInvokeOnUi 操作，调用范围由 IDfuiShortcutInputRouter 限定。
//                          Provides TryInvokeOnUi operations for IDfuiShortcutService through IDfuiShortcutInputRouter.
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
/// 在 ShortcutService 中隔离 IDfuiShortcutInputRouter 的快捷键路由。
/// <para>Optional native input bridge. Call on the owning dispatcher; true consumes this unhandled input gesture.</para>
/// </summary>
public interface IDfuiShortcutInputRouter
{
    /// <summary>
    /// 尝试在 IDfuiShortcutInputRouter 中执行 Invoke On Ui，调用方须检查返回结果再推进状态。
    /// <para>Attempts to invoke on ui in IDfuiShortcutInputRouter. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="gesture">传给 TryInvokeOnUi 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to TryInvokeOnUi.</param>
    /// <param name="textInput">传给 TryInvokeOnUi 的 bool 输入。 / bool input to TryInvokeOnUi.</param>
    /// <param name="execution">本次调用的 execution 输入，按 Task&lt;DfuiShortcutStatus&gt; 约定处理。 / Task&lt;DfuiShortcutStatus&gt; input for execution in this operation.</param>
    /// <returns>满足 TryInvokeOnUi 判定条件时为真。 / True when the try invoke on ui condition holds.</returns>
    bool TryInvokeOnUi(DfuiShortcutGesture gesture, bool textInput, out Task<DfuiShortcutStatus> execution);
}
