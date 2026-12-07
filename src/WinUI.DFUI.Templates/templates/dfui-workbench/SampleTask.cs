using Microsoft.Extensions.Logging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE;

public sealed class SampleTask(ILogger<SampleTask> logger) : IDfuiTask
{
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 10; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress(step / 10d, WorkbenchText.Get("TaskProgress"));
            await Task.Delay(200, context.CancellationToken).ConfigureAwait(false);
        }
        logger.LogInformation("Sample task completed: {ExecutionId}", context.ExecutionId);
    }
}
