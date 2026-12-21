// ============================================================================
// 文件名称 / File Name   : IDfuiNavigationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 NavigationService 中的页面导航与选中状态。
//                          Handles page navigation and selection in NavigationService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 NavigationService 的数据边界。
//                          Coordinates data exchanged with NavigationService in Hosting.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 NavigationService 中的页面导航与选中状态。
/// <para>Manages a Frame with dependency-injected views and a bounded, in-memory history.</para>
/// </summary>
public interface IDfuiNavigationService : IDisposable
{
    /// <summary>
    /// 供 IDfuiNavigationService 处理页面导航与选中状态时使用的 Current，按 DfuiNavigationContext? 契约传递。
    /// <para>Carries current as DfuiNavigationContext? for page navigation and selection in IDfuiNavigationService.</para>
    /// </summary>
    DfuiNavigationContext? Current { get; }
    /// <summary>
    /// 供 IDfuiNavigationService 处理页面导航与选中状态时使用的 CurrentView，按 FrameworkElement? 契约传递。
    /// <para>Carries current view as FrameworkElement? for page navigation and selection in IDfuiNavigationService.</para>
    /// </summary>
    FrameworkElement? CurrentView { get; }
    /// <summary>
    /// 供 IDfuiNavigationService 在处理 Can Go Back 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can go back in IDfuiNavigationService. Re-evaluate after a state change.</para>
    /// </summary>
    bool CanGoBack { get; }
    /// <summary>
    /// 在 IDfuiNavigationService 的 Navigated 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiNavigationService subscribers of Navigated. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<DfuiNavigationContext>? Navigated;

    /// <summary>
    /// 在 IDfuiNavigationService 中调度 Navigate，调用方需要观察异步结果及异常。
    /// <para>Coordinates navigate in IDfuiNavigationService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 NavigateAsync 的 string 输入。 / string input to NavigateAsync.</param>
    /// <param name="parameter">传给 NavigateAsync 的 object? 输入。省略时为 <c>null</c>。 / object? input to NavigateAsync. Defaults to <c>null</c>.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>异步完成后提供 NavigateAsync 的处理结果。 / Await for the result of navigate.</returns>
    Task<bool> NavigateAsync(string key, object? parameter = null, DfuiNavigationOptions? options = null);

    /// <summary>
    /// 为 IDfuiNavigationService 约定 Go Back 的调用边界，依据页面导航与选中状态的当前状态处理。
    /// <para>Returns to the previous entry on the Frame's UI thread.</para>
    /// </summary>
    /// <returns>满足 GoBack 判定条件时为真。 / True when the go back condition holds.</returns>
    bool GoBack();
}
