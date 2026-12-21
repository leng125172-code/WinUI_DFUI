// ============================================================================
// 文件名称 / File Name   : IDfuiShortcutWindow.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 为 IDfuiShortcutService 提供 CreateScope, Suppress, InvokeAsync 操作，调用范围由 IDfuiShortcutWindow 限定。
//                          Provides CreateScope, Suppress, InvokeAsync operations for IDfuiShortcutService through IDfuiShortcutWindow.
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
/// 在 ShortcutService 中隔离 IDfuiShortcutWindow 的快捷键路由。
/// <para>Isolates shortcut dispatch for IDfuiShortcutWindow within ShortcutService.</para>
/// </summary>
public interface IDfuiShortcutWindow : IDisposable
{
    /// <summary>
    /// 限定窗口级服务或事件的归属，防止跨窗口投递。
    /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
    /// </summary>
    string WindowId { get; }
    /// <summary>
    /// 建立独立的依赖解析范围，关联服务使用完毕后由调用方释放。
    /// <para>Creates a dependency scope that the caller releases after its services are no longer needed.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IDfuiShortcutScope 结果。 / IDfuiShortcutScope result for the caller of create scope.</returns>
    IDfuiShortcutScope CreateScope();
    /// <summary>
    /// 为 IDfuiShortcutWindow 约定 Suppress 的调用边界，依据快捷键路由的当前状态处理。
    /// <para>Suspends this window's DFUI commands until the returned lease is disposed.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of suppress.</returns>
    IDisposable Suppress();
    /// <summary>
    /// 在 IDfuiShortcutWindow 中调度 Invoke，调用方需要观察异步结果及异常。
    /// <para>Invokes an application command on its owning dispatcher. Caller cancellation cancels the wait and command token.</para>
    /// </summary>
    /// <param name="gesture">传给 InvokeAsync 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to InvokeAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 InvokeAsync 的处理结果。 / Await for the result of invoke.</returns>
    Task<DfuiShortcutStatus> InvokeAsync(DfuiShortcutGesture gesture, CancellationToken cancellationToken = default);
}
