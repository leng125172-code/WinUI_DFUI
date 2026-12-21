// ============================================================================
// 文件名称 / File Name   : IDfuiNotificationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 NotificationService 中的通知分发与显示。
//                          Handles notification delivery and display in NotificationService.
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
/// 处理 NotificationService 中的通知分发与显示。
/// <para>Handles notification delivery and display in NotificationService.</para>
/// </summary>
public interface IDfuiNotificationService
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <param name="dispatcher">传给 AttachWindow 的 IDfuiDispatcher 输入。 / IDfuiDispatcher input to AttachWindow.</param>
    /// <returns>供调用方继续处理的 IDfuiNotificationWindow 结果。 / IDfuiNotificationWindow result for the caller of attach window.</returns>
    IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher);
    /// <summary>
    /// 为 IDfuiNotificationService 约定 Show 的调用边界，依据通知分发与显示的当前状态处理。
    /// <para>Defines the show operation for notification delivery and display within IDfuiNotificationService.</para>
    /// </summary>
    /// <param name="notification">传给 Show 的 DfuiNotification 输入。 / DfuiNotification input to Show.</param>
    /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 DfuiNotificationResult 结果。 / DfuiNotificationResult result for the caller of show.</returns>
    DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null);
    /// <summary>
    /// 为 IDfuiNotificationService 约定 Get Snapshots 的调用边界，依据通知分发与显示的当前状态处理。
    /// <para>Defines the get snapshots operation for notification delivery and display within IDfuiNotificationService.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IReadOnlyList&lt;DfuiNotificationSnapshot&gt; 结果。 / IReadOnlyList&lt;DfuiNotificationSnapshot&gt; result for the caller of get snapshots.</returns>
    IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null);
}
