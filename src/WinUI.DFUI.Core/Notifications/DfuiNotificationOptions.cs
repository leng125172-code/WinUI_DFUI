// ============================================================================
// 文件名称 / File Name   : DfuiNotificationOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 将 MaxVisible, QueueCapacity, HistoryCapacity, ExpiryScanInterval 等关联数据传给 IDfuiNotificationService，保持同一份上下文。
//                          Groups MaxVisible, QueueCapacity, HistoryCapacity, ExpiryScanInterval in a single DfuiNotificationOptions context for IDfuiNotificationService.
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
/// 在 NotificationService 中隔离 DfuiNotificationOptions 的通知分发与显示。
/// <para>Isolates notification delivery and display for DfuiNotificationOptions within NotificationService.</para>
/// </summary>
public sealed class DfuiNotificationOptions
{
    /// <summary>
    /// 供 DfuiNotificationOptions 处理通知分发与显示时使用的 MaxVisible，按 int 契约传递。
    /// <para>Carries max visible as int for notification delivery and display in DfuiNotificationOptions.</para>
    /// </summary>
    public int MaxVisible { get; set; } = 3;
    /// <summary>
    /// 用于 DfuiNotificationOptions 的 Queue Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds queue capacity in DfuiNotificationOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int QueueCapacity { get; set; } = 32;
    /// <summary>
    /// 用于 DfuiNotificationOptions 的 History Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds history capacity in DfuiNotificationOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int HistoryCapacity { get; set; } = 100;
    /// <summary>
    /// 用于 DfuiNotificationOptions 的 Expiry Scan Interval 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for DfuiNotificationOptions expiry scan interval. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan ExpiryScanInterval { get; set; } = TimeSpan.FromMilliseconds(100);
}
