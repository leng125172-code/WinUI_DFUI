// ============================================================================
// 文件名称 / File Name   : DemoTaskNotificationHandler.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoTaskNotificationHandler 的通知分发与显示。
//                          Coordinates notification delivery and display for DemoTaskNotificationHandler in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoTaskNotificationHandler。
//                          Map view data and interaction results to DemoTaskNotificationHandler.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 DemoTaskNotificationHandler 的通知分发与显示。
/// <para>Coordinates notification delivery and display for DemoTaskNotificationHandler in Demo.</para>
/// </summary>
/// <param name="notifications">接收面向操作员的通知，送达状态与报警确认分开记录。 / Notification destination for operators, separate from alarm acknowledgement.</param>
/// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
public sealed class DemoTaskNotificationHandler(IDfuiNotificationService notifications, ILogger<DemoTaskNotificationHandler> logger)
    : IDfuiMessageHandler<DfuiTaskEvent>
{
    /// <summary>
    /// 在 DemoTaskNotificationHandler 中调度 Handle，调用方需要观察异步结果及异常。
    /// <para>Coordinates handle in DemoTaskNotificationHandler. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task HandleAsync(DfuiTaskEvent message, CancellationToken cancellationToken)
    {
        if (message.Snapshot.DefinitionId != "demo.export" ||
            message.Kind is not (DfuiTaskEventKind.Completed or DfuiTaskEventKind.Failed or DfuiTaskEventKind.Canceled))
            return Task.CompletedTask;
        var result = notifications.Show(new()
        {
            Title = Localization.DemoText.Get(message.Kind switch
            {
                DfuiTaskEventKind.Completed => "ExportCompleted",
                DfuiTaskEventKind.Failed => "ExportFailed",
                _ => "ExportCanceled"
            }),
            Message = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                Localization.DemoText.Get("ExportExecution"), message.Snapshot.ExecutionId.ToString("N")[..8]),
            Severity = message.Kind switch { DfuiTaskEventKind.Completed => DfuiNotificationSeverity.Success, DfuiTaskEventKind.Failed => DfuiNotificationSeverity.Error, _ => DfuiNotificationSeverity.Warning },
            CorrelationId = message.Snapshot.ExecutionId,
            Duration = TimeSpan.FromSeconds(10)
        });
        if (result.Status != DfuiNotificationStatus.Accepted)
            logger.LogInformation("Task {ExecutionId} notification was not displayed: {Status}.", message.Snapshot.ExecutionId, result.Status);
        return Task.CompletedTask;
    }
}
