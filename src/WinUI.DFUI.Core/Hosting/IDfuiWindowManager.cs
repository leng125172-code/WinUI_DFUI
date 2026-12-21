// ============================================================================
// 文件名称 / File Name   : IDfuiWindowManager.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 WindowManager 中的窗口作用域与生命周期。
//                          Handles window scope and lifetime in WindowManager.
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
/// 处理 WindowManager 中的窗口作用域与生命周期。
/// <para>Tracks the workbench and its secondary windows on the host's WinUI dispatcher.</para>
/// </summary>
public interface IDfuiWindowManager
{
    /// <summary>
    /// 供 IDfuiWindowManager 处理窗口作用域与生命周期时使用的 PrimaryWindow，按 Window? 契约传递。
    /// <para>Carries primary window as Window? for window scope and lifetime in IDfuiWindowManager.</para>
    /// </summary>
    Window? PrimaryWindow { get; }
    /// <summary>
    /// 供 IDfuiWindowManager 处理窗口作用域与生命周期时使用的 Windows，按 IReadOnlyList&lt;Window&gt; 契约传递。
    /// <para>Carries windows as IReadOnlyList&lt;Window&gt; for window scope and lifetime in IDfuiWindowManager.</para>
    /// </summary>
    IReadOnlyList<Window> Windows { get; }

    /// <summary>
    /// 为 IDfuiWindowManager 约定 Open Secondary 的调用边界，依据窗口作用域与生命周期的当前状态处理。
    /// <para>Resolves and activates a registered window. Register repeatable windows as transient.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 OpenSecondary 所用的 TWindow 类型。 / Type used for the TWindow contract in OpenSecondary.</typeparam>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of open secondary.</returns>
    TWindow OpenSecondary<TWindow>() where TWindow : Window;

    /// <summary>
    /// 为 IDfuiWindowManager 约定 Open Secondary 的调用边界，依据窗口作用域与生命周期的当前状态处理。
    /// <para>Attaches an existing window to the same host and activates it.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    void OpenSecondary(Window window);

    /// <summary>
    /// 在 IDfuiWindowManager 中调度 Load Placements，调用方需要观察异步结果及异常。
    /// <para>Loads saved placements off the UI thread. Await before creating/activating windows.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task LoadPlacementsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>
    /// 在 IDfuiWindowManager 中调度 Save Placements，调用方需要观察异步结果及异常。
    /// <para>Captures attached windows on the UI thread and waits for accepted background writes.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task SavePlacementsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>
    /// 为 IDfuiWindowManager 约定 Open Secondary 的调用边界，依据窗口作用域与生命周期的当前状态处理。
    /// <para>Reactivates the same keyed window, or resolves a new window with that persistent identity.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 OpenSecondary 所用的 TWindow 类型。 / Type used for the TWindow contract in OpenSecondary.</typeparam>
    /// <param name="key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of open secondary.</returns>
    /// <exception cref="NotSupportedException">当前状态无法完成 OpenSecondary 所要求的操作。 / The current state prevents completion of open secondary.</exception>
    TWindow OpenSecondary<TWindow>(string key) where TWindow : Window => throw new NotSupportedException("This window manager does not support persistent window keys.");

    /// <summary>
    /// 为 IDfuiWindowManager 约定 Open Secondary 的调用边界，依据窗口作用域与生命周期的当前状态处理。
    /// <para>Tracks a stable, case-sensitive identity. A key cannot belong to another attached window.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="key">传给 OpenSecondary 的 string 输入。 / string input to OpenSecondary.</param>
    /// <exception cref="NotSupportedException">当前状态无法完成 OpenSecondary 所要求的操作。 / The current state prevents completion of open secondary.</exception>
    void OpenSecondary(Window window, string key) => throw new NotSupportedException("This window manager does not support persistent window keys.");
}
