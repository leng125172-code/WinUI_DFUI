// ============================================================================
// 文件名称 / File Name   : CommunicationLoadProbe.cs
// 项目/模块 / Module      : communication-package-consumer
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 线程快照逐行写盘，仅保留首尾 / Stream thread samples and retain endpoints only
//                          2026-12-28 Codex 记录分代碎片并连续存放采样 / Capture generation fragmentation and store rows inline
// 功能说明 / Description : 执行 CommunicationLoadProbe 对应的工程核验。
//                          Runs the project checks defined by CommunicationLoadProbe.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
//                          Evaluate results against the supplied inputs and report discrepancies.
// 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
//                          Scope results to the supplied inputs and environment. Propagate failures.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;

internal static class CommunicationLoadProbe
{
    // [AI-Note] 长稳期间仅在数组中保留数值，避免每个采样时刻都新增一个长期存活的行对象。
    // [AI-Note] Retain raw numbers inline so each observation does not root a new object for the rest of the run.
    private readonly record struct ResourceRow(double Seconds, long WorkingSet, long PrivateBytes, long ManagedBytes,
        int Threads, int Handles, int Subscriptions, long ReservedBytes, int IoActive, int Commands, long PublishedSamples);
    private sealed record GcObservation(long HeapSizeBytes, long FragmentedBytes, long TotalCommittedBytes,
        int Gen0Collections, int Gen1Collections, int Gen2Collections, long Index, int Generation,
        bool Compacted, long PinnedObjectsCount, GCGenerationInfo[] Generations);

    /// <summary>
    /// 同一次回收的各代明细随采样写盘，不触发回收，也不在列表中保留分代数组。
    /// <para>Write generation data from a single collection without forcing GC or retaining the arrays in the sample list.</para>
    /// </summary>
    /// <returns>回收序号为零时没有已完成的回收。 / Index zero denotes no completed collection.</returns>
    private static GcObservation ObserveGc()
    {
        var info = GC.GetGCMemoryInfo();
        // [AI-Note] 三个累计计数分别读取，可能已发生下一次回收。分代数据只按本次快照序号关联。
        // [AI-Note] Independent counters may advance during capture. Link generation data only by the snapshot index.
        return new(info.HeapSizeBytes, info.FragmentedBytes, info.TotalCommittedBytes,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), info.Index, info.Generation,
            info.Compacted, info.PinnedObjectsCount, info.Index == 0 ? [] : info.GenerationInfo.ToArray());
    }

    private sealed record LinuxMemoryObservation(long RssBytes, long PssBytes, long PrivateCleanBytes,
        long PrivateDirtyBytes, long SharedCleanBytes, long SharedDirtyBytes, long AnonymousBytes, long SwapBytes);
    private sealed record ThreadObservation(int ProcessThreads, int PoolThreads, long PoolPending, long PoolCompleted,
        int AvailableWorkerCapacity, int MinimumWorkerCapacity, int MaximumWorkerCapacity,
        int AvailableIoCapacity, int MinimumIoCapacity, int MaximumIoCapacity,
        int ManagedEntries, int OwnedSessions, int Scopes, int Leases, int ActiveLifecycleCalls, int ActiveAbortCalls,
        int PollingLoopsStarted, int PollingReadsActive, int CommandLoopsStarted,
        int ProbeTasksTotal, int ProbeTasksIncomplete, int ProbeTasksSucceeded, int ProbeTasksFaulted, int ProbeTasksCancelled,
        bool SupervisorCompleted, bool ResourcesReleased);

    /// <summary>
    /// 在 CommunicationLoadProbe 中执行 Run，等待 StartAsync 返回后再继续后续处理。
    /// <para>Coordinates run in CommunicationLoadProbe, awaiting StartAsync before continuing.</para>
    /// </summary>
    /// <param name="architecture">传给 Equals 的 string 输入。 / string input to Equals.</param>
    /// <param name="seconds">传给 Ensure 的 int 输入。 / int input to Ensure.</param>
    /// <param name="outputDirectory">传给 GetFullPath 的 string 输入。 / string input to GetFullPath.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public static async Task RunAsync(string architecture, int seconds, string outputDirectory)
    {
        Ensure(seconds is >= 2 and <= 100_000, "Invalid duration.");
        Ensure(RuntimeInformation.ProcessArchitecture.ToString().Equals(architecture, StringComparison.OrdinalIgnoreCase), "Wrong native process architecture.");
        var output = Path.GetFullPath(outputDirectory); Directory.CreateDirectory(output);
        Ensure(!File.Exists(Path.Combine(output, "resources.jsonl")) && !File.Exists(Path.Combine(output, "report.json")), "Probe output already exists.");
        Ensure(new DriveInfo(Path.GetPathRoot(output)!).AvailableFreeSpace >= 268_435_456, "Insufficient report disk space.");
        var devices = Enumerable.Range(0, 20).Select(d => new SimulatorDevice("load-" + d,
            Enumerable.Range(0, 100).Select(p => new SimulatorPoint("P" + p, CommunicationValue.FromInt64(p), p == 0,
                signal: SimulatorSignal.Counter, cycleLength: 1000)), allowWrites: true, seed: (ulong)d)).ToArray();
        var catalog = new SimulatorCatalog(devices);
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); builder.Logging.ClearProviders();
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Services.AddSingleton(catalog);
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(o =>
        {
            o.EnableConnections = o.EnablePolling = o.EnableWrites = true;
            o.CommandQueue = new(maximumRememberedOperations: 8192);
            foreach (var device in devices)
            {
                o.AddDevice(new(device.Id, "Simulated load device", SimulatorSessionFactory.CapabilityId, null, CommunicationResourceIdentity.Named("simulation", device.Id)));
                o.AddPolling(new(device.Id, device.ReadPlan, new(TimeSpan.FromMilliseconds(100))));
            }
        });
        var host = builder.Build(); var runtime = host.Services.GetRequiredService<CommunicationSupervisor>();
        var ioBudget = host.Services.GetRequiredService<CommunicationIoBudget>();
        var capacity = host.Services.GetRequiredService<CommunicationCommandCapacity>();
        var hub = host.Services.GetRequiredService<CommunicationSampleHub>();
        var leases = host.Services.GetRequiredService<CommunicationResourceLeases>();
        var fast = new List<CommunicationSampleSubscription>(); var slow = new List<CommunicationSampleSubscription>(); var fifo = new List<CommunicationSampleSubscription>();
        var period = seconds <= 300 ? TimeSpan.FromSeconds(1) : TimeSpan.FromSeconds(30);
        // [AI-Note] 首次和排空后各有一行。定时采样间隔从上次落盘完成时算起。
        // [AI-Note] Include the initial and drained rows. Each sampling interval starts after the preceding flush.
        var resources = new List<ResourceRow>(2 + seconds / (int)period.TotalSeconds);
        var baselineReads = new Dictionary<string, long>();
        // [AI-Note] 每次采样仍写入原始文件，报告只需首尾线程快照。资源时间序列继续完整保留。
        // [AI-Note] Keep every sample in the journal. The report needs only the first and last thread snapshots.
        ThreadObservation? firstThreads = null, lastThreads = null;
        using var lifetime = new CancellationTokenSource(); var tasks = new List<Task>();
        long accepted = 0, acknowledged = 0, receipts = 0; double stopMilliseconds = 0, trafficDrainMilliseconds = 0;
        var tailWatch = new Stopwatch(); var startedUtc = DateTimeOffset.UtcNow;
        string? failure = null; bool stoppedEarly = false; var watch = new Stopwatch(); double elapsed = 0;
        await using var resourceFile = Writer(Path.Combine(output, "resources.jsonl"));
        await using var commandFile = Writer(Path.Combine(output, "command-receipts.jsonl"));
        try
        {
            await host.StartAsync(); await runtime.Ready.WaitAsync(TimeSpan.FromSeconds(15));
            foreach (var device in runtime.GetSnapshot().Devices)
            {
                fast.Add(Subscribe(device.Session, new())); slow.Add(Subscribe(device.Session, new()));
                fifo.Add(Subscribe(device.Session, new(maximumSamples: 50, overflow: CommunicationSampleOverflow.DropOldest)));
                baselineReads.Add(device.DeviceId, catalog.GetSnapshot(device.DeviceId).SuccessfulReads);
            }
            watch.Start();
            tasks.Add(Consume(fast, TimeSpan.FromMilliseconds(100))); tasks.Add(Consume(slow, TimeSpan.FromMilliseconds(500))); tasks.Add(Commands());
            await Capture();
            var next = period.TotalSeconds;
            while (watch.Elapsed.TotalSeconds < seconds)
            {
                if (File.Exists(Path.Combine(output, "stop.request"))) { stoppedEarly = true; break; }
                Ensure(tasks.All(t => !t.IsCompleted), "A fixed consumer/command worker ended early.");
                Ensure(runtime.GetSnapshot().State == CommunicationSupervisorState.Running, "A required load device left Running.");
                if (watch.Elapsed.TotalSeconds >= next) { await Capture(); next = watch.Elapsed.TotalSeconds + period.TotalSeconds; }
                await Task.Delay(100);
            }
            elapsed = watch.Elapsed.TotalSeconds;
            tailWatch.Start();
            await lifetime.CancelAsync();
            // Stop traffic generation, but join accepted commands and their receipt writes.
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
            await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(15));
            trafficDrainMilliseconds = tailWatch.Elapsed.TotalMilliseconds;
            await Capture();
        }
        catch (Exception error) { failure = error.GetType().Name; elapsed = watch.Elapsed.TotalSeconds; }
        finally
        {
            if (!tailWatch.IsRunning) tailWatch.Start();
            await lifetime.CancelAsync();
            var stop = Stopwatch.StartNew();
            try { await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(10)); }
            catch (Exception error) { failure ??= "Stop:" + error.GetType().Name; }
            stopMilliseconds = stop.Elapsed.TotalMilliseconds;
            try { await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(15)); }
            catch (Exception error) { failure ??= "Workers:" + error.GetType().Name; }
            try { await ((IAsyncDisposable)host).DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(15)); }
            catch (Exception error) { failure ??= "Dispose:" + error.GetType().Name; }
            tailWatch.Stop();
        }
        CommunicationSampleSubscription Subscribe(CommunicationSessionId session, CommunicationSampleSubscriptionOptions options)
        {
            var result = runtime.TrySubscribe(session, options); Ensure(result.Admission == CommunicationSampleSubscriptionAdmission.Created, "Subscription capacity unavailable.");
            return result.Subscription!;
        }
        async Task Consume(List<CommunicationSampleSubscription> subscriptions, TimeSpan interval)
        {
            using var timer = new PeriodicTimer(interval);
            try
            {
                while (await timer.WaitForNextTickAsync(lifetime.Token))
                    foreach (var subscription in subscriptions)
                    {
                        var read = await subscription.ReadAsync(cancellationToken: lifetime.Token);
                        Ensure(!read.Completed && read.Samples.All(s => s.Quality == CommunicationQuality.Good && s.Value is not null), "Invalid or ended simulated reading.");
                    }
            }
            catch (OperationCanceledException error) when (lifetime.IsCancellationRequested && error.CancellationToken == lifetime.Token) { }
        }
        async Task Commands()
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1)); var index = 0;
            try
            {
                while (await timer.WaitForNextTickAsync(lifetime.Token))
                {
                    var device = runtime.GetSnapshot().Devices[index++ % devices.Length];
                    var request = new CommunicationWriteRequest(device.Session, Guid.NewGuid(), "simulation-load-probe", null, [KeyValuePair.Create("P0", CommunicationValue.FromInt64(7))]);
                    var submission = runtime.TryEnqueue(request); Ensure(submission.Admission == CommunicationCommandAdmission.Accepted, "A load command was rejected.");
                    Interlocked.Increment(ref accepted);
                    var result = await submission.Ticket.Completion.WaitAsync(TimeSpan.FromSeconds(10));
                    Ensure(result.Progress["P0"].Stage == CommunicationWriteStage.Acknowledged, "Missing load command ACK."); Interlocked.Increment(ref acknowledged);
                    await commandFile.WriteLineAsync(JsonSerializer.Serialize(new { request.OperationId, device.DeviceId, Stage = "Acknowledged", Seconds = watch.Elapsed.TotalSeconds }));
                    await commandFile.FlushAsync(); Interlocked.Increment(ref receipts);
                    Ensure(commandFile.BaseStream.Length <= 67_108_864, "Command observation file budget exceeded.");
                }
            }
            catch (OperationCanceledException error) when (lifetime.IsCancellationRequested && error.CancellationToken == lifetime.Token) { }
        }
        async Task Capture()
        {
            Ensure(resources.Count < 4096, "Resource observation row budget exceeded.");
            using var process = Process.GetCurrentProcess(); process.Refresh();
            var snapshot = runtime.GetSnapshot();
            var sampleHub = hub.GetSnapshot();
            var io = ioBudget.GetSnapshot();
            var commands = capacity.GetSnapshot();
            var handles = OperatingSystem.IsLinux() ? Directory.EnumerateFileSystemEntries("/proc/self/fd").Count() : process.HandleCount;
            var row = new ResourceRow(watch.Elapsed.TotalSeconds, process.WorkingSet64, process.PrivateMemorySize64, GC.GetTotalMemory(false), process.Threads.Count,
                handles, sampleHub.Subscriptions, sampleHub.ReservedBufferBytes, io.Active, commands.Outstanding, sampleHub.AcceptedSamples);
            var gcObservation = ObserveGc();
            var linuxMemory = OperatingSystem.IsLinux() ? ReadLinuxMemory() : null;
            resources.Add(row);
            var threadObservation = ObserveThreads(snapshot, row.Threads);
            firstThreads ??= threadObservation;
            lastThreads = threadObservation;
            var stats = fast.Concat(slow).Concat(fifo).Select(s => s.GetSnapshot()).ToArray();
            foreach (var s in stats) Ensure(s.Offered == s.Delivered + s.Coalesced + s.Dropped + s.BufferedSamples, "Subscription accounting mismatch.");
            Ensure(stats.All(s => s.BufferedSamples <= 128 && s.BufferedBytes <= 65_536) && sampleHub.Subscriptions == 60, "Subscription budget changed.");
            Ensure(commands.Outstanding <= 1 && io.Waiting <= 256, "Work queue exceeded probe topology.");
            await resourceFile.WriteLineAsync(JsonSerializer.Serialize(new { Resource = row, Gc = gcObservation, LinuxMemory = linuxMemory,
                Utc = DateTimeOffset.UtcNow, CommandsAccepted = Interlocked.Read(ref accepted),
                CommandsAcknowledged = Interlocked.Read(ref acknowledged), Receipts = Interlocked.Read(ref receipts), Io = io, CommandCapacity = commands,
                SampleHub = sampleHub, ThreadObservation = threadObservation,
                Devices = snapshot.Devices.Select(d => new { d.DeviceId, d.State, d.HasScope, d.HasLease, d.Owner, d.Commands, d.Polling }), Subscriptions = stats }));
            await resourceFile.FlushAsync(); Ensure(resourceFile.BaseStream.Length <= 67_108_864, "Resource observation file budget exceeded.");
            var progress = JsonSerializer.Serialize(new { State = "Running", Mode = "software_simulation_only", RequestedSeconds = seconds,
                ElapsedSeconds = watch.Elapsed.TotalSeconds, ProcessId = Environment.ProcessId, Last = row });
            await File.WriteAllTextAsync(Path.Combine(output, "progress.json.new"), progress);
            File.Move(Path.Combine(output, "progress.json.new"), Path.Combine(output, "progress.json"), true);
        }

        ThreadObservation ObserveThreads(CommunicationSupervisorSnapshot snapshot, int processThreads)
        {
            // Independent, non-atomic context counters. Available capacity is not
            // the number of active threads; async loops are not dedicated OS threads.
            // Started flags describe loop creation, not per-loop Task completion.
            ThreadPool.GetAvailableThreads(out var availableWorkers, out var availableIo);
            ThreadPool.GetMinThreads(out var minimumWorkers, out var minimumIo);
            ThreadPool.GetMaxThreads(out var maximumWorkers, out var maximumIo);
            var statuses = tasks.Select(t => t.Status).ToArray();
            return new(processThreads, ThreadPool.ThreadCount, ThreadPool.PendingWorkItemCount, ThreadPool.CompletedWorkItemCount,
                availableWorkers, minimumWorkers, maximumWorkers, availableIo, minimumIo, maximumIo,
                snapshot.Devices.Count, snapshot.Devices.Count(d => d.Owner?.HasOwnedSession == true),
                snapshot.Devices.Count(d => d.HasScope), snapshot.Devices.Count(d => d.HasLease),
                snapshot.Devices.Sum(d => d.Owner?.ActiveLifecycleCalls ?? 0), snapshot.Devices.Sum(d => d.Owner?.ActiveAbortCalls ?? 0),
                snapshot.Devices.Count(d => d.Polling?.Started == true), snapshot.Devices.Count(d => d.Polling?.Reading == true),
                snapshot.Devices.Count(d => d.Commands?.Started == true), statuses.Length,
                statuses.Count(s => s is not (TaskStatus.RanToCompletion or TaskStatus.Faulted or TaskStatus.Canceled)),
                statuses.Count(s => s == TaskStatus.RanToCompletion), statuses.Count(s => s == TaskStatus.Faulted), statuses.Count(s => s == TaskStatus.Canceled),
                runtime.Completion.IsCompletedSuccessfully, runtime.ResourcesReleased.IsCompletedSuccessfully);
        }

        // Summary is intentionally written only after real host/worker teardown.
        using var finalProcess = Process.GetCurrentProcess(); finalProcess.Refresh();
        var afterTeardownThreads = ObserveThreads(runtime.GetSnapshot(), finalProcess.Threads.Count);
        var finalSubscriptions = fast.Concat(slow).Concat(fifo).Select(s => s.GetSnapshot()).ToArray();
        var reads = catalog.Devices.Keys.Select(id => new { DeviceId = id, Reads = catalog.GetSnapshot(id).SuccessfulReads - baselineReads.GetValueOrDefault(id),
            Active = catalog.GetSnapshot(id).ActiveSession is not null }).ToArray();
        var fullDuration = !stoppedEarly && elapsed >= seconds;
        var warm = resources.Where(r => r.Seconds >= 3600).ToArray();
        var eligible = seconds >= 28_800 && fullDuration && warm.Length >= 20;
        var first = warm.Take(10).ToArray(); var last = warm.TakeLast(10).ToArray();
        double? memoryGrowth = eligible ? Median(last.Select(r => r.WorkingSet)) / Median(first.Select(r => r.WorkingSet)) - 1 : null;
        var buckets = warm.GroupBy(r => (int)((r.Seconds - 3600) / 1800)).Where(g => g.Count() >= 5).Select(g => Median(g.Select(r => r.WorkingSet))).ToArray();
        var streak = 1; var longest = 1;
        for (var i = 1; i < buckets.Length; i++) { streak = buckets[i] > buckets[i - 1] ? streak + 1 : 1; longest = Math.Max(longest, streak); }
        var accounting = finalSubscriptions.All(s => s.Offered == s.Delivered + s.Coalesced + s.Dropped + s.BufferedSamples);
        double? maxGap = resources.Count < 2 ? null : resources.Zip(resources.Skip(1), (a, b) => b.Seconds - a.Seconds).Max();
        var finalIo = ioBudget.GetSnapshot(); var finalCapacity = capacity.GetSnapshot(); var finalHub = hub.GetSnapshot();
        var clean = runtime.ResourcesReleased.IsCompletedSuccessfully && reads.All(r => !r.Active) && finalSubscriptions.All(s => s.Disposed && s.BufferedSamples == 0) &&
            finalIo.Active == 0 && finalIo.Waiting == 0 && finalCapacity.Outstanding == 0 && finalCapacity.OutstandingBytes == 0 && leases.Count == 0 &&
            finalHub.Streams == 0 && finalHub.Subscriptions == 0 && finalHub.ReservedBufferBytes == 0 && tasks.All(t => t.IsCompletedSuccessfully);
        var integrity = failure is null && fullDuration && accepted == acknowledged && acknowledged == receipts && accounting && clean && stopMilliseconds <= 10_000;
        var stable = eligible && memoryGrowth <= .2 && longest < 6 && maxGap <= 61 && Median(last.Select(r => (long)r.Threads)) <= Median(first.Select(r => (long)r.Threads)) &&
            Median(last.Select(r => (long)r.Handles)) <= Median(first.Select(r => (long)r.Handles));
        var summary = new { Result = integrity ? "PASS" : "FAIL", Mode = "software_simulation_only_no_vendor_or_field", RequestedSeconds = seconds,
            ActualSeconds = elapsed, ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), Devices = 20, PointsPerDevice = 100,
            StartedUtc = startedUtc, EndedUtc = DateTimeOffset.UtcNow, LogicalProcessors = Environment.ProcessorCount, DotnetVersion = Environment.Version.ToString(),
            NominalPollIntervalMilliseconds = 100, ObservedDeviceReadHz = reads.Select(r => new { r.DeviceId, Hz = elapsed > 0 ? r.Reads / elapsed : 0 }),
            GlobalCommandIntervalSeconds = 1, AcceptedCommands = accepted, AcknowledgedCommands = acknowledged, CommandReceipts = receipts,
            StopMilliseconds = stopMilliseconds, ResourcesReleased = clean, SubscriptionAccountingBalanced = accounting, ResourceRows = resources.Count,
            TrafficDrainMilliseconds = trafficDrainMilliseconds, HostTeardownMilliseconds = tailWatch.Elapsed.TotalMilliseconds, MaximumResourceSampleGapSeconds = maxGap,
            FinalIo = finalIo, FinalCommandCapacity = finalCapacity, FinalSampleHub = finalHub, FinalLeases = leases.Count,
            PeakWorkingSetBytes = resources.Count == 0 ? 0 : resources.Max(r => r.WorkingSet), PeakThreads = resources.Count == 0 ? 0 : resources.Max(r => r.Threads),
            PeakHandlesOrFds = resources.Count == 0 ? 0 : resources.Max(r => r.Handles), HandlesMetric = OperatingSystem.IsLinux() ? "OpenFileDescriptors" : "ProcessHandleCount",
            InitialResource = resources.Count == 0 ? (ResourceRow?)null : resources[0],
            FinalResource = resources.Count == 0 ? (ResourceRow?)null : resources[^1],
            StableBaselineRows = first, StableEndRows = last, MemoryQualificationMetric = "WorkingSet",
            ThreadObservationSchemaVersion = 1, ThreadObservationScope = "NON_ATOMIC_CONTEXT_NOT_OS_THREAD_ATTRIBUTION",
            InitialThreadObservation = firstThreads, LastThreadObservation = lastThreads,
            AfterTeardownThreadObservation = afterTeardownThreads,
            WarmupSeconds = 3600, StableObservationSeconds = Math.Max(0, elapsed - 3600), MemoryGrowth = memoryGrowth,
            RssHalfHourMedians = buckets, LongestStrictlyIncreasingMedianRun = longest,
            EightHourResourceQualification = !eligible ? "NOT_RUN_DURATION_BELOW_8H_OR_INCOMPLETE" : integrity && stable ? "PASS" : "FAIL_OR_REQUIRES_REVIEW",
            stoppedEarly, Failure = failure, SubscriptionStatistics = finalSubscriptions };
        await File.WriteAllTextAsync(Path.Combine(output, "report.json"), JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));
        await File.WriteAllTextAsync(Path.Combine(output, "progress.json"), JsonSerializer.Serialize(new { State = "Completed", summary.Result, summary.ActualSeconds, summary.EightHourResourceQualification }));
        Ensure(integrity, "Load probe did not complete cleanly.");
        Console.WriteLine("PASS_COMMUNICATION_LOAD_PROBE " + JsonSerializer.Serialize(new { Seconds = elapsed, summary.EightHourResourceQualification, summary.StopMilliseconds }));
    }

    private static StreamWriter Writer(string path) => new(new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 4096, true));
    private static LinuxMemoryObservation ReadLinuxMemory()
    {
        var values = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var line in File.ReadLines("/proc/self/smaps_rollup"))
        {
            var colon = line.IndexOf(':');
            if (colon < 0) continue;
            var key = line[..colon];
            var parts = line[(colon + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || parts[1] != "kB") continue;
            values[key] = checked(long.Parse(parts[0], CultureInfo.InvariantCulture) * 1024);
        }
        long Required(string key) => values.TryGetValue(key, out var value) ? value : throw new InvalidDataException("Missing Linux memory observation field.");
        return new(Required("Rss"), Required("Pss"), Required("Private_Clean"), Required("Private_Dirty"),
            Required("Shared_Clean"), Required("Shared_Dirty"), Required("Anonymous"), Required("Swap"));
    }
    private static void Ensure(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
    private static double Median(IEnumerable<long> source)
    { var values = source.Order().ToArray(); return values.Length == 0 ? double.NaN : values.Length % 2 == 1 ? values[values.Length / 2] : values[values.Length / 2 - 1] / 2d + values[values.Length / 2] / 2d; }
}
