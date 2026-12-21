// ============================================================================
// 文件名称 / File Name   : DfuiNotificationState.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 区分 IDfuiNotificationService 中的 Queued, Visible, ActionRunning, Dismissed 等取值，供调用方选择处理分支。
//                          Distinguishes Queued, Visible, ActionRunning, Dismissed in IDfuiNotificationService for callers handling each case.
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
/// 限定 NotificationService 可识别的 DfuiNotificationState 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Notification State cases recognized by NotificationService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiNotificationState {
    /// <summary>已排队，尚不能认定执行完毕。 / Queued without proof of completion.</summary>
    Queued,
    /// <summary>已呈现给用户，未必已阅读。 / Displayed without proof the user has read it.</summary>
    Visible,
    /// <summary>执行已开始，释放资源前仍须等待结束。 / Work has started. Await completion before release.</summary>
    ActionRunning,
    /// <summary>交互已关闭，不视作显式确认。 / Dismissed without treating closure as confirmation.</summary>
    Dismissed,
    /// <summary>已超过有效期，需要重新获取。 / Expired. Obtain a fresh value.</summary>
    Expired,
    /// <summary>动作已执行完毕。 / The action finished.</summary>
    ActionCompleted,
    /// <summary>Action 阶段失败，保留该阶段错误。 / Action failed. Retain the stage error.</summary>
    ActionFailed,
    /// <summary>当前动作已取消。 / The action was cancelled.</summary>
    ActionCanceled,
    /// <summary>目标窗口已关闭，不再向其派发操作。 / Do not dispatch to the closed window.</summary>
    WindowClosed,
    /// <summary>宿主退出，不再投递通知。 / The host stopped accepting notification delivery.</summary>
    HostStopped }
