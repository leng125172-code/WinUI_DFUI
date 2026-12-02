#pragma warning disable CA2007 // The fixture deliberately observes a real Windows dispatcher.
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class SqliteBenchmarkTests
{
    [TestMethod]
    public async Task FullBenchmarkLifecycleYieldsCallerDispatcher()
    {
        var services = new ServiceCollection();
        services.AddWinUiDfui();
        using var host = services.BuildServiceProvider();
        var dispatcher = host.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        Task? writes = null;
        try
        {
            writes = await dispatcher.EnqueueAsync<Task>(async () =>
            {
                for (int run = 0; run < 3; run++)
                {
                    var result = await DfuiSqliteBenchmark.RunAsync(200_000).ConfigureAwait(false);
                    Assert.IsTrue(result.TotalElapsedMilliseconds >= result.ElapsedMilliseconds);
                    Assert.AreEqual(200_000, result.RowCount);
                }
            }).WaitAsync(TimeSpan.FromSeconds(3));
            bool active = await dispatcher.EnqueueAsync(() => !writes.IsCompleted).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.IsTrue(active, "The caller dispatcher could not process a heartbeat during real SQLite writes.");
            await writes.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            try { if (writes is not null) await writes; }
            finally { await controller.ShutdownQueueAsync(); }
        }
    }

    [TestMethod]
    public async Task CancelledBenchmarkNeverReportsSuccessfulWrites()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        try
        {
            await DfuiSqliteBenchmark.RunAsync(5_000, source.Token);
            Assert.Fail("A cancelled benchmark reported success.");
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
    }
}
