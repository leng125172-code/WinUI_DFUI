using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

Console.WriteLine($"DFUI runtime OS={RuntimeInformation.OSArchitecture} Process={RuntimeInformation.ProcessArchitecture} RID={RuntimeInformation.RuntimeIdentifier}");
if (args.Contains("--require-native-arm64", StringComparer.Ordinal) &&
    (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.Arm64 ||
     RuntimeInformation.ProcessArchitecture != Architecture.Arm64)) return 2;

var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Services.AddSingleton<Probe>();
builder.Services.AddScoped<Lease>();
builder.Services.AddDfuiTask<ExportTask>("export").AddDfuiTask<ExportTask>("export");
using var host = builder.Build();
var tasks = host.Services.GetRequiredService<IDfuiTaskService>();
var probe = host.Services.GetRequiredService<Probe>();
var events = new ConcurrentQueue<DfuiTaskEvent>();
using var page = host.Services.GetRequiredService<IDfuiMessageBus>().CreateScope();
page.Subscribe<DfuiTaskEvent>(events.Enqueue);
await host.StartAsync();
var first = tasks.Enqueue("export");
var failed = await first.Completion.WaitAsync(TimeSpan.FromSeconds(10));
if (failed.State != DfuiTaskState.Failed) throw new InvalidOperationException("The first packaged execution must fail.");
var retry = tasks.Retry(first.ExecutionId);
var succeeded = await retry.Completion.WaitAsync(TimeSpan.FromSeconds(10));
await host.StopAsync();
if (succeeded.State != DfuiTaskState.Succeeded || succeeded.RetryOfExecutionId != first.ExecutionId ||
    succeeded.ExecutionId == first.ExecutionId || probe.Disposed != 2 || succeeded.Progress != 1 ||
    tasks.DroppedEvents != 0 || tasks.FailedEvents != 0 ||
    !events.Any(item => item.Kind == DfuiTaskEventKind.Failed && item.Snapshot.ExecutionId == first.ExecutionId) ||
    !events.Any(item => item.Kind == DfuiTaskEventKind.Completed && item.Snapshot.ExecutionId == retry.ExecutionId))
    throw new InvalidOperationException("The packaged task service did not preserve state, scope disposal, retry identity or events.");
Console.WriteLine("PASS runtime task package: DI scopes, async progress, failure, retry identity and host-local events");
return 0;

internal sealed class Probe { public int Attempts, Disposed; }
internal sealed class Lease(Probe probe) : IAsyncDisposable
{
    public async ValueTask DisposeAsync() { await Task.Yield(); Interlocked.Increment(ref probe.Disposed); }
}
internal sealed class ExportTask(Probe probe, Lease lease) : IDfuiTask
{
    public async Task ExecuteAsync(DfuiTaskContext context)
    {
        GC.KeepAlive(lease);
        context.ReportProgress(0.25, "reading");
        await Task.Delay(10, context.CancellationToken);
        if (Interlocked.Increment(ref probe.Attempts) == 1) throw new InvalidOperationException("package retry fixture");
        context.ReportProgress(0.75, "writing");
    }
}
