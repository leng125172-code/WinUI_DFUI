// ============================================================================
// 文件名称 / File Name   : IDfuiNotificationWindow.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 为 IDfuiNotificationService 提供 SetActive, GetSnapshots, Dismiss 操作，调用范围由 IDfuiNotificationWindow 限定。
//                          Provides SetActive, GetSnapshots, Dismiss operations for IDfuiNotificationService through IDfuiNotificationWindow.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Notifications 内协调调用方和 NotificationService 的数据边界。
//                          Coordinates data exchanged with NotificationService in Notifications.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Notifications;

/// <summary>
/// 在 NotificationService 中隔离 IDfuiNotificationWindow 的通知分发与显示。
/// <para>Owns a window registration. Changed is coalesced and delivered on its dispatcher.</para>
/// </summary>
public interface IDfuiNotificationWindow : IDisposable
{
    /// <summary>
    /// 限定窗口级服务或事件的归属，防止跨窗口投递。
    /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
    /// </summary>
    string WindowId { get; }
    /// <summary>
    /// 在 IDfuiNotificationWindow 的 Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiNotificationWindow subscribers of Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler? Changed;
    /// <summary>
    /// 为 IDfuiNotificationWindow 约定 Set Active 的调用边界，依据通知分发与显示的当前状态处理。
    /// <para>Defines the set active operation for notification delivery and display within IDfuiNotificationWindow.</para>
    /// </summary>
    /// <param name="active">传给 SetActive 的 bool 输入。 / bool input to SetActive.</param>
    void SetActive(bool active);
    /// <summary>
    /// 为 IDfuiNotificationWindow 约定 Get Snapshots 的调用边界，依据通知分发与显示的当前状态处理。
    /// <para>Defines the get snapshots operation for notification delivery and display within IDfuiNotificationWindow.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 IReadOnlyList&lt;DfuiNotificationSnapshot&gt; 结果。 / IReadOnlyList&lt;DfuiNotificationSnapshot&gt; result for the caller of get snapshots.</returns>
    IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots();
    /// <summary>
    /// 为 IDfuiNotificationWindow 约定 Dismiss 的调用边界，依据通知分发与显示的当前状态处理。
    /// <para>Defines the dismiss operation for notification delivery and display within IDfuiNotificationWindow.</para>
    /// </summary>
    /// <param name="notificationId">传给 Dismiss 的 Guid 输入。 / Guid input to Dismiss.</param>
    /// <returns>满足 Dismiss 判定条件时为真。 / True when the dismiss condition holds.</returns>
    bool Dismiss(Guid notificationId);
    /// <summary>
    /// 在 IDfuiNotificationWindow 中调度 Invoke Action，调用方需要观察异步结果及异常。
    /// <para>Coordinates invoke action in IDfuiNotificationWindow. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="notificationId">传给 InvokeActionAsync 的 Guid 输入。 / Guid input to InvokeActionAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 InvokeActionAsync 的处理结果。 / Await for the result of invoke action.</returns>
    Task<DfuiNotificationActionResult> InvokeActionAsync(Guid notificationId, CancellationToken cancellationToken = default);
}
