using WinUI.DFUI.Tasks;
namespace WinUI.DFUI.Gallery;
public sealed class GalleryTask(GallerySession session) : IDfuiTask
{
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        for (int step = 0; step <= 10; step++)
        {
            context.ReportProgress(step / 10d, session.Get("Sample_tasks"));
            await Task.Delay(150, context.CancellationToken).ConfigureAwait(false);
        }
    }
}
