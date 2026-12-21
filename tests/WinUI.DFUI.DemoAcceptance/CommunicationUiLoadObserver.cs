// ============================================================================
// 文件名称 / File Name   : CommunicationUiLoadObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 CommunicationUiLoadObserver 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for CommunicationUiLoadObserver.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将 Demo 的实际输出与场景预期比对。
//                          Compare the observed Demo output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Demo;

// Opt-in Win11 acceptance: an actual 20 x 100 Host and a visible, batched UI readout.
internal static class CommunicationUiLoadObserver
{
    private const int DeviceCount = 20;
    private const int PointsPerDevice = 100;

    internal static async Task<object> ObserveAsync(string command, MainWindow window, object? current)
    {
        const string prefix = "communication-ui-load-";
        if (!command.StartsWith(prefix, StringComparison.Ordinal) ||
            !int.TryParse(command.AsSpan(prefix.Length), out int seconds) || seconds is < 2 or > 3600)
            throw new ArgumentException("Expected communication-ui-load-<2..3600 seconds>.", nameof(command));
        if (current is not CommunicationPage page || !page.IsLoaded)
            throw new InvalidOperationException("Display the actual communication page before the load run.");
        var connection = App.GetService<DemoCommunicationConnectionService>().Snapshot;
        var auth = App.GetService<IDfuiAuthService>();
        if (!connection.Connected || connection.Transitioning || connection.SupervisorState != "Running")
            throw new InvalidOperationException("Connect the real Demo button before the UI load run.");

        var devices = Enumerable.Range(0, DeviceCount).Select(d => new SimulatorDevice("ui-load-" + d,
            Enumerable.Range(0, PointsPerDevice).Select(p => new SimulatorPoint("P" + p,
                CommunicationValue.FromInt64(p), writable: p == 0, signal: SimulatorSignal.Counter, cycleLength: 1000)),
            allowWrites: true, seed: (ulong)d)).ToArray();
        var catalog = new SimulatorCatalog(devices);
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(catalog);
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "ui-acceptance-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = options.EnablePolling = options.EnableWrites = true;
            foreach (var device in devices)
            {
                options.AddDevice(new CommunicationDeviceDefinition(device.Id, "UI load simulation", SimulatorSessionFactory.CapabilityId,
                    null, CommunicationResourceIdentity.Named("ui-load-simulation", device.Id)));
                options.AddPolling(new CommunicationPollingDefinition(device.Id, device.ReadPlan,
                    new CommunicationPollingOptions(TimeSpan.FromMilliseconds(100))));
            }
        });

        var host = builder.Build();
        var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
        var hub = host.Services.GetRequiredService<CommunicationSampleHub>();
        var io = host.Services.GetRequiredService<CommunicationIoBudget>();
        var commands = host.Services.GetRequiredService<CommunicationCommandCapacity>();
        var leases = host.Services.GetRequiredService<CommunicationResourceLeases>();
        var subscriptions = new List<CommunicationSampleSubscription>(DeviceCount);
        var workers = new List<Task>(DeviceCount + 1);
        var delivered = new long[DeviceCount];
        var seen = new bool[DeviceCount, PointsPerDevice];
        using var stop = new CancellationTokenSource();
        var timer = window.DispatcherQueue.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(100);
        var watch = new Stopwatch();
        long lastUiTick = 0, uiUpdates = 0, accepted = 0, acknowledged = 0;
        double minimumUiInterval = double.PositiveInfinity;
        bool pageStayedLoaded = true;
        int lockObserved = auth.IsLocked ? 1 : 0;
        object? heartbeat = null;
        string? failure = null;
        bool stopped = false;
        double stopMilliseconds = double.NaN;
        void OnWindowClosed(object sender, WindowEventArgs args) => stop.Cancel();
        void OnLockStateChanged(object? sender, bool locked)
        {
            if (locked) Interlocked.Exchange(ref lockObserved, 1);
        }
        void OnUiTick(DispatcherQueueTimer sender, object args)
        {
            if (auth.IsLocked) Interlocked.Exchange(ref lockObserved, 1);
            if (!page.IsLoaded) { pageStayedLoaded = false; return; }
            long now = Stopwatch.GetTimestamp();
            if (lastUiTick != 0)
            {
                double interval = Stopwatch.GetElapsedTime(lastUiTick, now).TotalMilliseconds;
                if (interval < 100) return;
                minimumUiInterval = Math.Min(minimumUiInterval, interval);
            }
            lastUiTick = now;
            var text = new StringBuilder("20 devices × 100 points · managed-memory UI load\n");
            long total = 0;
            for (int d = 0; d < DeviceCount; d++)
            {
                long count = Interlocked.Read(ref delivered[d]);
                total += count;
                text.Append("D").Append(d.ToString("00")).Append(": ").Append(count).Append(" samples").AppendLine();
            }
            text.Append("Total delivered: ").Append(total);
            page.ShowAcceptanceLoadSummary(text.ToString());
            uiUpdates++;
        }
        async Task PumpDeviceAsync(int index, CommunicationSampleSubscription subscription)
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    var read = await subscription.ReadAsync(128, stop.Token).ConfigureAwait(false);
                    if (read.Completed) break;
                    foreach (var sample in read.Samples)
                    {
                        if (sample.Quality != CommunicationQuality.Good || sample.Value is null ||
                            !sample.PointId.StartsWith('P') ||
                            !int.TryParse(sample.PointId.AsSpan(1), out int point) || point is < 0 or >= PointsPerDevice)
                            throw new InvalidOperationException("The UI load received an invalid simulated point.");
                        seen[index, point] = true;
                    }
                    Interlocked.Add(ref delivered[index], read.Samples.Count);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        }
        async Task PumpCommandsAsync()
        {
            using var period = new PeriodicTimer(TimeSpan.FromSeconds(1));
            int index = 0;
            try
            {
                while (await period.WaitForNextTickAsync(stop.Token).ConfigureAwait(false))
                {
                    var device = runtime.GetSnapshot().Devices[index++ % DeviceCount];
                    var request = new CommunicationWriteRequest(device.Session, Guid.NewGuid(), "ui-load-simulation", null,
                        [KeyValuePair.Create("P0", CommunicationValue.FromInt64(7))]);
                    var submission = runtime.TryEnqueue(request);
                    if (submission.Admission != CommunicationCommandAdmission.Accepted || submission.Ticket is null)
                        throw new InvalidOperationException("The UI load command was not admitted.");
                    Interlocked.Increment(ref accepted);
                    var result = await submission.Ticket.Completion.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
                    if (result.Progress["P0"].Stage != CommunicationWriteStage.Acknowledged)
                        throw new InvalidOperationException("The UI load command did not receive an ACK.");
                    Interlocked.Increment(ref acknowledged);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        }

        window.Closed += OnWindowClosed;
        auth.LockStateChanged += OnLockStateChanged;
        timer.Tick += OnUiTick;
        try
        {
            await host.StartAsync();
            await runtime.Ready.WaitAsync(TimeSpan.FromSeconds(15));
            foreach (var device in runtime.GetSnapshot().Devices)
            {
                var registration = runtime.TrySubscribe(device.Session, new CommunicationSampleSubscriptionOptions());
                if (registration.Admission != CommunicationSampleSubscriptionAdmission.Created || registration.Subscription is null)
                    throw new InvalidOperationException("The UI load subscription was not admitted.");
                subscriptions.Add(registration.Subscription);
            }
            for (int d = 0; d < DeviceCount; d++)
                workers.Add(PumpDeviceAsync(d, subscriptions[d]));
            workers.Add(PumpCommandsAsync());
            watch.Start();
            timer.Start();
            heartbeat = await CommunicationHeartbeatObserver.ObserveAsync($"communication-heartbeat-{seconds}",
                window, page, "20 devices x 100 points at 100 ms nominal polling with visible batched UI updates; managed-memory simulation only");
        }
        catch (Exception error) { failure = error.GetType().Name + ": " + error.Message; }
        finally
        {
            timer.Stop();
            watch.Stop();
            timer.Tick -= OnUiTick;
            auth.LockStateChanged -= OnLockStateChanged;
            window.Closed -= OnWindowClosed;
            await stop.CancelAsync();
            try { await Task.WhenAll(workers); }
            catch (Exception error) { failure ??= "Workers: " + error.GetType().Name + ": " + error.Message; }
            foreach (var subscription in subscriptions)
            {
                try { await subscription.DisposeAsync(); }
                catch (Exception error) { failure ??= "Subscription: " + error.GetType().Name + ": " + error.Message; }
            }
            var stopWatch = Stopwatch.StartNew();
            try { await host.StopAsync(); stopped = true; }
            catch (Exception error) { failure ??= "HostStop: " + error.GetType().Name + ": " + error.Message; }
            stopMilliseconds = stopWatch.Elapsed.TotalMilliseconds;
            if (stopped)
            {
                try { await ((IAsyncDisposable)host).DisposeAsync(); }
                catch (Exception error) { failure ??= "HostDispose: " + error.GetType().Name + ": " + error.Message; }
            }
            if (page.IsLoaded)
                page.ShowAcceptanceLoadSummary($"UI load finished · {uiUpdates} batched refreshes · {failure ?? "clean stop"}");
        }

        double actualSeconds = watch.Elapsed.TotalSeconds;
        var reads = devices.Select((device, index) => new
        {
            device.Id,
            ReadHz = actualSeconds > 0 ? catalog.GetSnapshot(device.Id).SuccessfulReads / actualSeconds : 0,
            PointsObserved = Enumerable.Range(0, PointsPerDevice).Count(point => seen[index, point]),
            Delivered = Interlocked.Read(ref delivered[index]),
            Subscription = subscriptions.Count > index ? subscriptions[index].GetSnapshot() : null
        }).ToArray();
        var finalHub = hub.GetSnapshot();
        var finalIo = io.GetSnapshot();
        var finalCommands = commands.GetSnapshot();
        bool resourcesReleased = stopped && runtime.ResourcesReleased.IsCompletedSuccessfully && leases.Count == 0 &&
            finalHub.Streams == 0 && finalHub.Subscriptions == 0 && finalHub.ReservedBufferBytes == 0 &&
            finalIo.Active == 0 && finalIo.Waiting == 0 && finalCommands.Outstanding == 0 &&
            workers.All(task => task.IsCompletedSuccessfully);
        JsonElement? heartbeatResult = heartbeat is null ? null : JsonSerializer.SerializeToElement(heartbeat);
        bool heartbeatPassed = heartbeatResult?.GetProperty("Result").GetString() == (seconds >= 1800 ? "PASS" : "DIAGNOSTIC");
        bool wasLocked = Volatile.Read(ref lockObserved) != 0 || auth.IsLocked;
        bool loadPassed = failure is null && pageStayedLoaded && !wasLocked && reads.Length == DeviceCount &&
            reads.All(row => row.PointsObserved == PointsPerDevice && row.ReadHz >= 9 &&
                row.Subscription is { } stats && stats.Offered == stats.Delivered + stats.Coalesced + stats.Dropped + stats.BufferedSamples) &&
            accepted == acknowledged && resourcesReleased && stopMilliseconds <= 10_000 &&
            uiUpdates > 0 && uiUpdates <= actualSeconds * 10 + 1 && minimumUiInterval >= 100 && heartbeatPassed;
        return new
        {
            Result = loadPassed ? seconds >= 1800 ? "PASS" : "DIAGNOSTIC" : "FAIL",
            Qualification = seconds >= 1800 ? "20x100_10HZ_UI_AND_30_MINUTE_HEARTBEAT" : "DURATION_BELOW_30_MINUTES",
            Command = command,
            ProcessId = Environment.ProcessId,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            Devices = DeviceCount,
            PointsPerDevice,
            NominalPollMilliseconds = 100,
            ActualSeconds = actualSeconds,
            UiUpdates = uiUpdates,
            MinimumUiIntervalMilliseconds = double.IsFinite(minimumUiInterval) ? minimumUiInterval : (double?)null,
            PageStayedLoaded = pageStayedLoaded,
            LockObserved = wasLocked,
            CommandsAccepted = accepted,
            CommandsAcknowledged = acknowledged,
            StopMilliseconds = stopMilliseconds,
            ResourcesReleased = resourcesReleased,
            Failure = failure,
            Reads = reads,
            Heartbeat = heartbeatResult,
            Workload = "Managed-memory simulator only; no HSL, SDK, field endpoint, or production permission"
        };
    }
}
