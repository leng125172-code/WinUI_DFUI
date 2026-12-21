// ============================================================================
// 文件名称 / File Name   : DfuiNotificationSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 为 IDfuiNotificationService 提供 ToString 操作，调用范围由 DfuiNotificationSnapshot 限定。
//                          Provides ToString operations for IDfuiNotificationService through DfuiNotificationSnapshot.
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
/// 在 NotificationService 中隔离 DfuiNotificationSnapshot 的通知分发与显示。
/// <para>Isolates notification delivery and display for DfuiNotificationSnapshot within NotificationService.</para>
/// </summary>
public sealed class DfuiNotificationSnapshot
{
    internal DfuiNotificationSnapshot(Guid id, string windowId, DfuiNotification request, DfuiNotificationState state,
        long revision, DateTimeOffset createdAt, DateTimeOffset? displayedAt, DateTimeOffset? expiresAt, DateTimeOffset? closedAt, string? error)
    {
        Id = id; WindowId = windowId; Title = request.Title; Message = request.Message; Severity = request.Severity;
        ActionLabel = request.ActionLabel; CorrelationId = request.CorrelationId; State = state; Revision = revision;
        CreatedAt = createdAt; DisplayedAt = displayedAt; ExpiresAt = expiresAt; ClosedAt = closedAt; Error = error;
        ActionAvailable = request.Action is not null && state == DfuiNotificationState.Visible;
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public Guid Id { get; }
    /// <summary>
    /// 限定窗口级服务或事件的归属，防止跨窗口投递。
    /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
    /// </summary>
    public string WindowId { get; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiNotificationSnapshot message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 Severity，按 DfuiNotificationSeverity 契约传递。
    /// <para>Carries severity as DfuiNotificationSeverity for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public DfuiNotificationSeverity Severity { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 呈现 Action Label，不作为持久化标识。
    /// <para>Presentation text for DfuiNotificationSnapshot action label. Do not use it as a persisted key.</para>
    /// </summary>
    public string? ActionLabel { get; }
    /// <summary>
    /// 用于在 DfuiNotificationSnapshot 范围内关联 Correlation Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates correlation id records within DfuiNotificationSnapshot independently of display text.</para>
    /// </summary>
    public Guid? CorrelationId { get; }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public DfuiNotificationState State { get; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 CreatedAt，按 DateTimeOffset 契约传递。
    /// <para>Carries created at as DateTimeOffset for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public DateTimeOffset CreatedAt { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 DisplayedAt，按 DateTimeOffset? 契约传递。
    /// <para>Carries displayed at as DateTimeOffset? for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public DateTimeOffset? DisplayedAt { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 ExpiresAt，按 DateTimeOffset? 契约传递。
    /// <para>Carries expires at as DateTimeOffset? for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 ClosedAt，按 DateTimeOffset? 契约传递。
    /// <para>Carries closed at as DateTimeOffset? for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public DateTimeOffset? ClosedAt { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 处理通知分发与显示时使用的 Error，按 string? 契约传递。
    /// <para>Carries error as string? for notification delivery and display in DfuiNotificationSnapshot.</para>
    /// </summary>
    public string? Error { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 在处理 Action Available 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for action available in DfuiNotificationSnapshot. Re-evaluate after a state change.</para>
    /// </summary>
    public bool ActionAvailable { get; }
    /// <summary>
    /// 供 DfuiNotificationSnapshot 在处理 Is Open 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is open in DfuiNotificationSnapshot. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsOpen => State is DfuiNotificationState.Queued or DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning;
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiNotificationSnapshot 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiNotificationSnapshot for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Title;
}
