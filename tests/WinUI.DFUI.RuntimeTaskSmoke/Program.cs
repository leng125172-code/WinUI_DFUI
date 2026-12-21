// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : WinUI.DFUI.RuntimeTaskSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WinUI.DFUI.RuntimeTaskSmoke 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WinUI.DFUI.RuntimeTaskSmoke.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 通过独立用例核对后台任务与进度。
//                          Checks background tasks and progress using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Hosting;
using Microsoft.UI.Dispatching;

Console.WriteLine($"DFUI runtime OS={RuntimeInformation.OSArchitecture} Process={RuntimeInformation.ProcessArchitecture} RID={RuntimeInformation.RuntimeIdentifier}");
if (args.Contains("--require-native-arm64", StringComparer.Ordinal) &&
    (!OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.Arm64 ||
     RuntimeInformation.ProcessArchitecture != Architecture.Arm64)) return 2;

var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Services.AddSingleton<Probe>();
builder.Services.AddScoped<Lease>();
builder.Services.AddDfuiTask<ExportTask>("export").AddDfuiTask<ExportTask>("export");
builder.Services.AddDfuiNotifications(options =>
{
    options.MaxVisible = 16; options.QueueCapacity = 48; options.HistoryCapacity = 32;
    options.ExpiryScanInterval = TimeSpan.FromMilliseconds(5);
}).AddDfuiNotifications();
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
var notificationService = host.Services.GetRequiredService<IDfuiNotificationService>();
if (notificationService.Show(new() { Title = "no window" }).Status != DfuiNotificationStatus.NoActiveWindow)
    throw new InvalidOperationException("A notification without a window must be explicitly rejected.");
var controller = DispatcherQueueController.CreateOnDedicatedThread();
var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
dispatcher.Attach(controller.DispatcherQueue);
using (var notificationWindow = notificationService.AttachWindow("package-window", dispatcher))
{
    notificationWindow.SetActive(true);
    int expectedThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
    int actionThread = 0;
    var notification = notificationService.Show(new() { Title = "Package action", Duration = null, ActionLabel = "Open",
        CorrelationId = retry.ExecutionId, Action = _ => { actionThread = Environment.CurrentManagedThreadId; return Task.CompletedTask; } });
    if (notification.Status != DfuiNotificationStatus.Accepted ||
        await notificationWindow.InvokeActionAsync(notification.NotificationId!.Value) != DfuiNotificationActionResult.Completed ||
        actionThread != expectedThread || notificationWindow.GetSnapshots().Single().CorrelationId != retry.ExecutionId)
        throw new InvalidOperationException("The packaged notification did not execute on its owning dispatcher.");
    notificationWindow.Dispose();
    if (notificationService.Show(new() { Title = "closed window" }, "package-window").Status != DfuiNotificationStatus.WindowUnavailable)
        throw new InvalidOperationException("The packaged notification forwarded a closed window's message.");
}
await NotificationSoakChecks.RunAsync(notificationService, dispatcher);
await host.StopAsync();
await controller.ShutdownQueueAsync();
if (succeeded.State != DfuiTaskState.Succeeded || succeeded.RetryOfExecutionId != first.ExecutionId ||
    succeeded.ExecutionId == first.ExecutionId || probe.Disposed != 2 || succeeded.Progress != 1 ||
    tasks.DroppedEvents != 0 || tasks.FailedEvents != 0 ||
    !events.Any(item => item.Kind == DfuiTaskEventKind.Failed && item.Snapshot.ExecutionId == first.ExecutionId) ||
    !events.Any(item => item.Kind == DfuiTaskEventKind.Completed && item.Snapshot.ExecutionId == retry.ExecutionId))
    throw new InvalidOperationException("The packaged task service did not preserve state, scope disposal, retry identity or events.");
Console.WriteLine("PASS runtime task package: DI scopes, async progress, failure, retry identity and host-local events");
Console.WriteLine("PASS window notification package: owner dispatcher, action, snapshot and window closure");
return 0;
