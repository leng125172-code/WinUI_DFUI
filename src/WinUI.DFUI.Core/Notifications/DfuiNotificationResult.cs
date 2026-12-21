// ============================================================================
// 文件名称 / File Name   : DfuiNotificationResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 将 Status, NotificationId 等关联数据传给 IDfuiNotificationService，保持同一份上下文。
//                          Groups Status, NotificationId in a single DfuiNotificationResult context for IDfuiNotificationService.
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
/// 在 NotificationService 中隔离 DfuiNotificationResult 的通知分发与显示。
/// <para>Isolates notification delivery and display for DfuiNotificationResult within NotificationService.</para>
/// </summary>
public sealed class DfuiNotificationResult
{
    internal DfuiNotificationResult(DfuiNotificationStatus status, Guid? notificationId)
    { Status = status; NotificationId = notificationId; }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public DfuiNotificationStatus Status { get; }
    /// <summary>
    /// 用于在 DfuiNotificationResult 范围内关联 Notification Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates notification id records within DfuiNotificationResult independently of display text.</para>
    /// </summary>
    public Guid? NotificationId { get; }
}
