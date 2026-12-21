// ============================================================================
// 文件名称 / File Name   : IDfuiShortcutService.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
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
public interface IDfuiShortcutService
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <param name="dispatcher">传给 AttachWindow 的 IDfuiDispatcher 输入。 / IDfuiDispatcher input to AttachWindow.</param>
    /// <returns>供调用方继续处理的 IDfuiShortcutWindow 结果。 / IDfuiShortcutWindow result for the caller of attach window.</returns>
    IDfuiShortcutWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher);
    /// <summary>
    /// 为 IDfuiShortcutService 约定 Find Window 的调用边界，依据快捷键路由的当前状态处理。
    /// <para>Defines the find window operation for shortcut dispatch within IDfuiShortcutService.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <returns>可用时返回 IDfuiShortcutWindow，否则为空。 / A IDfuiShortcutWindow when available, otherwise null.</returns>
    IDfuiShortcutWindow? FindWindow(string windowId);
    /// <summary>
    /// 为 IDfuiShortcutService 约定 Stop 的调用边界，依据快捷键路由的当前状态处理。
    /// <para>Stops accepting invocations and cancels active scopes before host services shut down.</para>
    /// </summary>
    void Stop();
}
