// ============================================================================
// 文件名称 / File Name   : ShortcutWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiShortcuts.cs 拆分 / Extracted from DfuiShortcuts.cs
// 功能说明 / Description : 为 DfuiShortcuts 提供 Attach, Detach 操作，调用范围由 ShortcutWindowContribution 限定。
//                          Provides Attach, Detach operations for DfuiShortcuts through ShortcutWindowContribution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Shortcuts。
//                          Map view data and interaction results to Shortcuts.
// 关键约束 / Constraints : 按活动窗口和焦点匹配，避免一次按键触发多个操作。
//                          Scope dispatch to the active window and focus to prevent duplicate execution.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Input;
using DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using Windows.UI.Core;

namespace WinUI.DFUI.Controls;

internal sealed class ShortcutWindowContribution(IDfuiShortcutService shortcuts) : IDfuiWindowContribution
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Attach 所要求的操作。 / The current state prevents completion of attach.</exception>
    public void Attach(Window window, FrameworkElement root)
    {
        var dialogs = DfuiDialogs.FindWindowContext(root) ?? throw new InvalidOperationException("Attach the window's dialog context before shortcuts.");
        var dispatcher = new DfuiDispatcher(); dispatcher.Attach(window.DispatcherQueue);
        var context = shortcuts.AttachWindow(dialogs.WindowId, dispatcher);
        DfuiShortcuts.NativeBinding? binding = null;
        try { binding = new(root, context); root.SetValue(DfuiShortcuts.BindingProperty, binding); }
        catch
        {
            if (binding is null) context.Dispose();
            else binding.Dispose();
            throw;
        }
    }
    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Detach(Window window, FrameworkElement root)
        => (root.GetValue(DfuiShortcuts.BindingProperty) as DfuiShortcuts.NativeBinding)?.Dispose();
}
