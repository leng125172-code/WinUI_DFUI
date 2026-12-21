// ============================================================================
// 文件名称 / File Name   : DfuiNotification.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 将 Title, Message, Severity, Duration 等关联数据传给 IDfuiNotificationService，保持同一份上下文。
//                          Groups Title, Message, Severity, Duration in a single DfuiNotification context for IDfuiNotificationService.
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
/// 在 NotificationService 中隔离 DfuiNotification 的通知分发与显示。
/// <para>Isolates notification delivery and display for DfuiNotification within NotificationService.</para>
/// </summary>
public sealed class DfuiNotification
{
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; init; } = "";
    /// <summary>
    /// 供 DfuiNotification 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiNotification message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; init; } = "";
    /// <summary>
    /// 供 DfuiNotification 处理通知分发与显示时使用的 Severity，按 DfuiNotificationSeverity 契约传递。
    /// <para>Carries severity as DfuiNotificationSeverity for notification delivery and display in DfuiNotification.</para>
    /// </summary>
    public DfuiNotificationSeverity Severity { get; init; }
    /// <summary>
    /// 用于 DfuiNotification 的 Duration 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for DfuiNotification duration. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan? Duration { get; init; } = TimeSpan.FromSeconds(6);
    /// <summary>
    /// 供 DfuiNotification 呈现 Action Label，不作为持久化标识。
    /// <para>Presentation text for DfuiNotification action label. Do not use it as a persisted key.</para>
    /// </summary>
    public string? ActionLabel { get; init; }
    /// <summary>
    /// 供 DfuiNotification 处理通知分发与显示时使用的 Action，按 Func&lt;CancellationToken, Task&gt;? 契约传递。
    /// <para>Carries action as Func&lt;CancellationToken, Task&gt;? for notification delivery and display in DfuiNotification.</para>
    /// </summary>
    public Func<CancellationToken, Task>? Action { get; init; }
    /// <summary>
    /// 用于在 DfuiNotification 范围内关联 Correlation Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates correlation id records within DfuiNotification independently of display text.</para>
    /// </summary>
    public Guid? CorrelationId { get; init; }
}
