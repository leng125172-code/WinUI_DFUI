// ============================================================================
// 文件名称 / File Name   : IDfuiShortcutScope.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 为 IDfuiShortcutService 提供 Register 操作，调用范围由 IDfuiShortcutScope 限定。
//                          Provides Register operations for IDfuiShortcutService through IDfuiShortcutScope.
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
/// 在 ShortcutService 中隔离 IDfuiShortcutScope 的快捷键路由。
/// <para>Owns the gestures for one page activation or window feature. Dispose to unregister and cancel its work.</para>
/// </summary>
public interface IDfuiShortcutScope : IDisposable
{
    /// <summary>
    /// 为 IDfuiShortcutScope 约定 Register 的调用边界，依据快捷键路由的当前状态处理。
    /// <para>Defines the register operation for shortcut dispatch within IDfuiShortcutScope.</para>
    /// </summary>
    /// <param name="gesture">传给 Register 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to Register.</param>
    /// <param name="execute">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="canExecute">本次调用使用的 canExecute 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for can execute. Defaults to <c>null</c>.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of register.</returns>
    IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
        Func<bool>? canExecute = null, DfuiShortcutOptions? options = null);
}
