// ============================================================================
// 文件名称 / File Name   : DfuiNotificationActionResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 区分 IDfuiNotificationService 中的 NotAvailable, Completed, Failed, Canceled 等取值，供调用方选择处理分支。
//                          Distinguishes NotAvailable, Completed, Failed, Canceled in IDfuiNotificationService for callers handling each case.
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
/// 限定 NotificationService 可识别的 DfuiNotificationActionResult 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Notification Action Result cases recognized by NotificationService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiNotificationActionResult {
    /// <summary>当前无法取得所需资源。 / The required resource is unavailable.</summary>
    NotAvailable,
    /// <summary>本阶段执行成功。 / The current stage succeeded.</summary>
    Completed,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Failed,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Canceled }
