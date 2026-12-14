using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.Demo;

/// <summary>A cancelable demonstration workload. It does not write or export production data.</summary>
public sealed class DemoExportTask : IDfuiTask
{
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 20; step++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            context.ReportProgress(step / 20d, string.Format(System.Globalization.CultureInfo.CurrentCulture,
                Localization.DemoText.Get("ExportProgress"), step * 5));
            await Task.Delay(750, context.CancellationToken).ConfigureAwait(false);
        }
    }
}
