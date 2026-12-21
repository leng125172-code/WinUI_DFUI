// ============================================================================
// 文件名称 / File Name   : DfuiNotificationStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 区分 IDfuiNotificationService 中的 Accepted, NoActiveWindow, WindowUnavailable, QueueFull 等取值，供调用方选择处理分支。
//                          Distinguishes Accepted, NoActiveWindow, WindowUnavailable, QueueFull in IDfuiNotificationService for callers handling each case.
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
/// 限定 NotificationService 可识别的 DfuiNotificationStatus 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Notification Status cases recognized by NotificationService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiNotificationStatus {
    /// <summary>已满足当前准入条件，后续结果另行确认。 / Admission granted, subsequent outcome tracked separately.</summary>
    Accepted,
    /// <summary>没有可承接交互请求的活动窗口。 / No active window can accept interaction.</summary>
    NoActiveWindow,
    /// <summary>当前无法取得所需资源。 / The required resource is unavailable.</summary>
    WindowUnavailable,
    /// <summary>当前容量不足，拒绝本次准入。 / No capacity remains for this admission.</summary>
    QueueFull,
    /// <summary>已结束本次生命周期。 / The current lifetime has ended.</summary>
    Stopped }
