// ============================================================================
// 文件名称 / File Name   : IDfuiWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiWindowManager.cs 拆分 / Extracted from IDfuiWindowManager.cs
// 功能说明 / Description : 为 IDfuiWindowManager 提供 Attach, Detach 操作，调用范围由 IDfuiWindowContribution 限定。
//                          Provides Attach, Detach operations for IDfuiWindowManager through IDfuiWindowContribution.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowManager 的数据边界。
//                          Coordinates data exchanged with WindowManager in Hosting.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 在 WindowManager 中隔离 IDfuiWindowContribution 的窗口作用域与生命周期。
/// <para>Contributes window-scoped behavior from an optional framework module.</para>
/// </summary>
public interface IDfuiWindowContribution
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    void Attach(Window window, FrameworkElement root);
    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    void Detach(Window window, FrameworkElement root);
}
