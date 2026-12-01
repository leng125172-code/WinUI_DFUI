using Microsoft.Extensions.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo;

public sealed class DemoTaskNotificationHandler(IDfuiNotificationService notifications, ILogger<DemoTaskNotificationHandler> logger)
    : IDfuiMessageHandler<DfuiTaskEvent>
{
    public Task HandleAsync(DfuiTaskEvent message, CancellationToken cancellationToken)
    {
        if (message.Snapshot.DefinitionId != "demo.export" ||
            message.Kind is not (DfuiTaskEventKind.Completed or DfuiTaskEventKind.Failed or DfuiTaskEventKind.Canceled))
            return Task.CompletedTask;
        var result = notifications.Show(new()
        {
            Title = message.Kind switch { DfuiTaskEventKind.Completed => "模拟导出已完成", DfuiTaskEventKind.Failed => "模拟导出失败", _ => "模拟导出已取消" },
            Message = "执行 " + message.Snapshot.ExecutionId.ToString("N")[..8],
            Severity = message.Kind switch { DfuiTaskEventKind.Completed => DfuiNotificationSeverity.Success, DfuiTaskEventKind.Failed => DfuiNotificationSeverity.Error, _ => DfuiNotificationSeverity.Warning },
            CorrelationId = message.Snapshot.ExecutionId,
            Duration = TimeSpan.FromSeconds(10)
        });
        if (result.Status != DfuiNotificationStatus.Accepted)
            logger.LogInformation("Task {ExecutionId} notification was not displayed: {Status}.", message.Snapshot.ExecutionId, result.Status);
        return Task.CompletedTask;
    }
}
