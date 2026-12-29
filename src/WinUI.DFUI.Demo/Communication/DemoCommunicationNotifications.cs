// ============================================================================
// 文件名称 / File Name   : DemoCommunicationNotifications.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 将模拟告警的低频通知交给工作台显示。
//                          Forward simulator alarm transitions to the workbench.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 将模拟告警的低频通知交给工作台显示。
//                          Forward simulator alarm transitions to the workbench.
// 关键约束 / Constraints : 只使用工作台预先解析的提示，不转发设备数据或用户操作。
//                          Use text captured by the shell. Do not forward device data or actions.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 本服务仅接收模拟 Host 的告警与解除通知。窗口和通知队列属于工作台。
/// <para>Receives simulator raises and clears only. The workbench owns the windows and bounded notification queue.</para>
/// </summary>
/// <param name="target">工作台通知服务。 / Existing workbench notification service.</param>
/// <param name="text">在工作台构造时读取当前语言。 / Resolve the current language during shell composition.</param>
internal sealed class DemoCommunicationNotifications(IDfuiNotificationService target, Func<string, string> text)
    : IDfuiNotificationService
{
    private readonly string _raised = text("CommunicationAlarmRaised");
    private readonly string _details = text("CommunicationAlarmDetails");
    private readonly string _cleared = text("CommunicationAlarmCleared");
    private readonly string _clearedDetails = text("CommunicationAlarmClearedDetails");

    /// <inheritdoc />
    public DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null)
    {
        ArgumentNullException.ThrowIfNull(notification);
        // [AI-Note] 桥接器只对已解除的条件使用 Success。不要按英文标题推断状态。
        // [AI-Note] The bridge reserves Success for a cleared condition. Never parse English titles.
        bool cleared = notification.Severity == DfuiNotificationSeverity.Success;
        return target.Show(new DfuiNotification
        {
            Title = cleared ? _cleared : _raised,
            Message = cleared ? _clearedDetails : _details,
            Severity = notification.Severity,
            Duration = notification.Duration
        }, windowId);
    }

    /// <inheritdoc />
    public IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher) =>
        target.AttachWindow(windowId, dispatcher);

    /// <inheritdoc />
    public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null) => target.GetSnapshots(windowId);
}
