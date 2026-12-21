// ============================================================================
// 文件名称 / File Name   : CommunicationLifecycleProbe.cs
// 项目/模块 / Module      : communication-package-consumer
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 执行 CommunicationLifecycleProbe 对应的工程核验。
//                          Runs the project checks defined by CommunicationLifecycleProbe.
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
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;

internal static class CommunicationLifecycleProbe
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(15);
    private sealed record ProcessRow(long WorkingSet, long PrivateBytes, long ManagedBytes, int Threads, int Handles,
        int ManagedMemoryRetries);
    private sealed record ReleaseCounts(int IoActive, int IoWaiting, int Commands, long CommandBytes, int Leases,
        int Streams, int Points, long PointIdentityBytes, int Subscriptions, long ReservedBytes, int ActiveSessions);
    private sealed record HostResult(bool Released, int CreatedSessions, int DisposedSessions, int ActiveOperations,
        long Writes, long AppliedWrites, int Aborts, long Accepted, long Acknowledged, long Indeterminate,
        double StopMilliseconds, double DisposeMilliseconds, bool HeldOwnershipVerified, string StopWaitOutcome, ReleaseCounts Counts, string? Failure);
    private sealed record CycleRow(int Cycle, bool UntilAbort, bool Isolated, HostResult? A, HostResult? B,
        bool QuietAfterDispose, ProcessRow? ReadyResource, ProcessRow? BusyResource, ProcessRow Process, string? Failure);

    /// <summary>
    /// 在 CommunicationLifecycleProbe 中执行 Run，等待 Cycle 返回后再继续后续处理。
    /// <para>Coordinates run in CommunicationLifecycleProbe, awaiting Cycle before continuing.</para>
    /// </summary>
    /// <param name="architecture">传给 Equals 的 string 输入。 / string input to Equals.</param>
    /// <param name="cycles">用于初始化 RequestedCycles 的 int 值。 / int value used to initialize RequestedCycles.</param>
    /// <param name="outputDirectory">传给 GetFullPath 的 string 输入。 / string input to GetFullPath.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public static async Task RunAsync(string architecture, int cycles, string outputDirectory)
    {
        Ensure(cycles is >= 2 and <= 500, "Cycles must be 2..500.");
        Ensure(RuntimeInformation.ProcessArchitecture.ToString().Equals(architecture, StringComparison.OrdinalIgnoreCase), "Wrong native process architecture.");
        var output = Path.GetFullPath(outputDirectory); Directory.CreateDirectory(output);
        Ensure(!File.Exists(Path.Combine(output, "cycles.jsonl")) && !File.Exists(Path.Combine(output, "report.json")), "Cycle evidence already exists.");
        Ensure(new DriveInfo(Path.GetPathRoot(output)!).AvailableFreeSpace >= 67_108_864, "Insufficient cycle evidence disk space.");
        var started = DateTimeOffset.UtcNow; var clock = Stopwatch.StartNew(); var initial = Resources();
        var rows = new List<CycleRow>(cycles); string? failure = null; var stoppedEarly = false; var cycleExecuting = false; var unknownRelease = false;
        await using var stream = new StreamWriter(new FileStream(Path.Combine(output, "cycles.jsonl"), FileMode.CreateNew, FileAccess.Write, FileShare.Read, 4096, true));
        try
        {
        for (var cycle = 1; cycle <= cycles; cycle++)
        {
            if (File.Exists(Path.Combine(output, "stop.request"))) { stoppedEarly = true; break; }
            cycleExecuting = true; var row = await Cycle(cycle); cycleExecuting = false; rows.Add(row);
            await stream.WriteLineAsync(JsonSerializer.Serialize(row)); await stream.FlushAsync();
            Ensure(stream.BaseStream.Length <= 16_777_216, "Cycle evidence file budget exceeded.");
            await File.WriteAllTextAsync(Path.Combine(output, "progress.json.new"), JsonSerializer.Serialize(new
                { State = "Running", RequestedCycles = cycles, RecordedCycles = rows.Count,
                    CompletedCycles = rows.Count(r => r.Failure is null && r.QuietAfterDispose), ProcessId = Environment.ProcessId, ElapsedSeconds = clock.Elapsed.TotalSeconds }));
            File.Move(Path.Combine(output, "progress.json.new"), Path.Combine(output, "progress.json"), true);
            if (row.Failure is not null) { failure = row.Failure; break; }
        }
        }
        catch (Exception error) { unknownRelease = cycleExecuting; failure = (cycleExecuting ? "UnrecordedCycle:" : "Observer:") + error.GetType().Name; }
        clock.Stop();
        var complete = !stoppedEarly && failure is null && rows.Count == cycles;
        var released = !unknownRelease && rows.Count != 0 && rows.All(r => r.A?.Released == true && r.B?.Released == true);
        var balanced = rows.All(r => r.A is { } a && r.B is { } b && a.Accepted == a.Acknowledged + a.Indeterminate && b.Accepted == b.Acknowledged + b.Indeterminate);
        var pass = complete && released && balanced && rows.All(r => r.Isolated && r.QuietAfterDispose);
        var final = Resources();
        var observed = rows.SelectMany(r => new[] { r.ReadyResource, r.BusyResource, r.Process }).OfType<ProcessRow>().Append(initial).Append(final).ToArray();
        var report = new { Result = pass ? "PASS" : "FAIL", Mode = "software_simulation_only_no_vendor_or_field", RequestedCycles = cycles,
            CompletedCycles = rows.Count(r => r.Failure is null && r.QuietAfterDispose), RecordedCycles = rows.Count,
            HostsPerCycle = 2, DevicesPerHost = 20, PointsPerDevice = 100,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(), StartedUtc = started, EndedUtc = DateTimeOffset.UtcNow,
            ActualSeconds = clock.Elapsed.TotalSeconds, ResourcesReleased = released, CommandsBalanced = balanced,
            StopGraceMilliseconds = 100, QuietObservationMillisecondsPerCycle = 250, ReleaseStateUnknown = unknownRelease,
            HeldWriteCycles = rows.Count(r => r.UntilAbort), CreatedSessions = rows.Sum(r => (r.A?.CreatedSessions ?? 0) + (r.B?.CreatedSessions ?? 0)),
            DisposedSessions = rows.Sum(r => (r.A?.DisposedSessions ?? 0) + (r.B?.DisposedSessions ?? 0)),
            AcceptedCommands = rows.Sum(r => (r.A?.Accepted ?? 0) + (r.B?.Accepted ?? 0)),
            AcknowledgedCommands = rows.Sum(r => (r.A?.Acknowledged ?? 0) + (r.B?.Acknowledged ?? 0)),
            IndeterminateCommands = rows.Sum(r => (r.A?.Indeterminate ?? 0) + (r.B?.Indeterminate ?? 0)),
            InitialResource = initial, FinalResource = final,
            ObservedPeakWorkingSet = observed.Max(r => r.WorkingSet), ObservedPeakThreads = observed.Max(r => r.Threads), ObservedPeakHandles = observed.Max(r => r.Handles),
            HandlesMetric = OperatingSystem.IsLinux() ? "OpenFileDescriptors" : "ProcessHandleCount",
            ProcessMemoryQualification = "OBSERVATION_ONLY_NOT_EIGHT_HOUR_QUALIFICATION", stoppedEarly, Failure = failure };
        await File.WriteAllTextAsync(Path.Combine(output, "report.json"), JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        await File.WriteAllTextAsync(Path.Combine(output, "progress.json"), JsonSerializer.Serialize(new { State = "Completed", report.Result, report.CompletedCycles }));
        Console.WriteLine((pass ? "PASS" : "FAIL") + "_COMMUNICATION_LIFECYCLE_PROBE " + JsonSerializer.Serialize(new { report.CompletedCycles, report.CreatedSessions, report.DisposedSessions }));
        if (!pass) Environment.ExitCode = 1;
    }

    private static async Task<CycleRow> Cycle(int number)
    {
        Bundle? a = null, b = null; HostResult? resultA = null, resultB = null; string? failure = null;
        ProcessRow? readyResource = null, busyResource = null;
        var held = number % 2 == 0; var isolated = false; var quiet = false; var stage = "CreateHosts";
        try
        {
            a = new Bundle(held); b = new Bundle(false);
            stage = "StartHosts"; await Task.WhenAll(a.Start(), b.Start());
            readyResource = Resources();
            Ensure(a.Sessions.Values.Select(s => s.ConnectionId).Concat(b.Sessions.Values.Select(s => s.ConnectionId)).Distinct().Count() == 40, "Hosts reused connection identities.");
            stage = "WriteAndObserve"; await Task.WhenAll(a.WriteAndObserveAll(100_000 + number), b.WriteAndObserveAll(200_000 + number));
            if (held)
            {
                stage = "HoldSentWrite"; a.Held = a.Submit("cycle-0", -1);
                await Until(() => a.Held.Ticket.GetSnapshot()["P0"].Stage == CommunicationWriteStage.Sent);
                var owner = a.Runtime.GetSnapshot().Devices.Single(d => d.DeviceId == "cycle-0");
                Ensure(!a.Held.Ticket.Completion.IsCompleted && a.Io.GetSnapshot().Active != 0 && owner.HasScope && owner.HasLease &&
                    owner.Owner?.HasOwnedSession == true && a.Catalog.GetSnapshot("cycle-0").ActiveSession == a.Sessions["cycle-0"], "Held IO lost ownership before stopping.");
                a.HeldOwnershipVerified = true;
            }
            busyResource = Resources();
            stage = "CloseFirstHost"; resultA = await a.Close(cancelWait: held);
            Ensure(resultA.Released && resultA.CreatedSessions == 20 && resultA.DisposedSessions == 20 && resultA.Failure is null, "First host did not actually close.");
            stage = "SiblingIsolation"; Ensure(b.Runtime.GetSnapshot().State == CommunicationSupervisorState.Running, "Closing A stopped B.");
            await b.WriteAndObserve("cycle-0", 300_000 + number);
            isolated = true; stage = "CloseSecondHost"; resultB = await b.Close();
            Ensure(resultB.Released && resultB.CreatedSessions == 20 && resultB.DisposedSessions == 20 && resultB.Failure is null, "Second host did not actually close.");
            stage = "QuietAfterDispose"; var beforeA = a.Counters(); var beforeB = b.Counters();
            await Task.Delay(250);
            quiet = beforeA.SequenceEqual(a.Counters()) && beforeB.SequenceEqual(b.Counters()) && a.Released() && b.Released();
            Ensure(quiet, "Device calls or resources changed after disposal.");
        }
        catch (Exception error) { failure = stage + ":" + error.GetType().Name; }
        finally
        {
            try { if (a is not null && resultA is null) resultA = await a.Close(); }
            finally { if (b is not null && resultB is null) resultB = await b.Close(); }
        }
        failure ??= resultA?.Failure ?? resultB?.Failure;
        return new(number, held, isolated, resultA, resultB, quiet, readyResource, busyResource, Resources(), failure);
    }

    private sealed class Registry
    {
        private readonly object _gate = new(); private readonly List<SimulatorSession> _sessions = [];
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Registry 处理 Add 时使用 Ensure，结果受本次调用上下文约束。
        /// <para>Uses Ensure in the Registry path for add.</para>
        /// </summary>
        /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
        public void Add(SimulatorSession session) { lock (_gate) { Ensure(_sessions.Count < 20, "Unexpected extra session."); _sessions.Add(session); } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 供使用方核对当前观测结果，不能用于推断后续变化。
        /// <para>Exposes the observed state without predicting later transitions.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 SimulatorSessionSnapshot[] 结果。 / SimulatorSessionSnapshot[] result for the caller of snapshot.</returns>
        public SimulatorSessionSnapshot[] Snapshot() { lock (_gate) return _sessions.Select(s => s.GetSnapshot()).ToArray(); }
    }
    private sealed class TrackedFactory(SimulatorCatalog catalog, Registry registry) : ICommunicationSessionFactory
    {
        /// <inheritdoc />
        /// <remarks>
        /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
        /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
        /// </remarks>
        public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId identity)
        { var session = (SimulatorSession)new SimulatorSessionFactory(catalog).Create(definition, identity); registry.Add(session); return session; }
    }
    private sealed class Bundle
    {
        private readonly IHost _host; private readonly Registry _registry; private bool _started, _closed;
        private readonly List<CommunicationSampleSubscription> _subscriptions = [];
        private readonly CommunicationCommandCapacity _capacity; private readonly CommunicationSampleHub _hub;
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Catalog，按 SimulatorCatalog 契约传递。
        /// <para>Carries catalog as SimulatorCatalog for component calls and data flow in Bundle.</para>
        /// </summary>
        public readonly SimulatorCatalog Catalog;
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Runtime，按 CommunicationSupervisor 契约传递。
        /// <para>Carries runtime as CommunicationSupervisor for component calls and data flow in Bundle.</para>
        /// </summary>
        public readonly CommunicationSupervisor Runtime;
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Io，按 CommunicationIoBudget 契约传递。
        /// <para>Carries io as CommunicationIoBudget for component calls and data flow in Bundle.</para>
        /// </summary>
        public readonly CommunicationIoBudget Io;
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Leases，按 CommunicationResourceLeases 契约传递。
        /// <para>Carries leases as CommunicationResourceLeases for component calls and data flow in Bundle.</para>
        /// </summary>
        public readonly CommunicationResourceLeases Leases;
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Sessions，按 Dictionary&lt;string, CommunicationSessionId&gt; 契约传递。
        /// <para>Carries sessions as Dictionary&lt;string, CommunicationSessionId&gt; for component calls and data flow in Bundle.</para>
        /// </summary>
        public readonly Dictionary<string, CommunicationSessionId> Sessions = [];
        /// <summary>
        /// 供 Bundle 处理组件调用与数据传递时使用的 Held，按 CommunicationCommandSubmission? 契约传递。
        /// <para>Carries held as CommunicationCommandSubmission? for component calls and data flow in Bundle.</para>
        /// </summary>
        public CommunicationCommandSubmission? Held;
        /// <summary>
        /// 供 Bundle 在处理 Held Ownership Verified 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for held ownership verified in Bundle. Re-evaluate after a state change.</para>
        /// </summary>
        public bool HeldOwnershipVerified; private long _accepted, _acknowledged, _indeterminate;
        /// <summary>
        /// 为 Bundle 绑定本次使用的依赖与初始条件（held）。
        /// <para>Initializes Bundle with the supplied held context.</para>
        /// </summary>
        /// <param name="held">传给 Bundle 的 bool 输入。 / bool input to Bundle.</param>
        public Bundle(bool held)
        {
            var devices = Enumerable.Range(0, 20).Select(d => new SimulatorDevice("cycle-" + d,
                Enumerable.Range(0, 100).Select(p => new SimulatorPoint("P" + p, CommunicationValue.FromInt64(p), p == 0,
                    signal: p == 0 ? SimulatorSignal.Constant : SimulatorSignal.Counter)),
                held && d == 0 ? [new SimulatorFault(SimulatorOperation.Write, 2, TimeSpan.FromSeconds(60), SimulatorDelayCancellation.UntilAbort,
                    writeDelayPosition: SimulatorWriteDelayPosition.AfterSend)] : [], allowWrites: true)).ToArray();
            Catalog = new(devices); _registry = new();
            var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); builder.Logging.ClearProviders();
            builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
            builder.Services.AddSingleton(Catalog); builder.Services.AddSingleton(_registry);
            builder.Services.AddDfuiCommunicationSessionFactory<TrackedFactory>(SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
            builder.Services.AddDfuiCommunication(o => { o.EnableConnections = o.EnablePolling = o.EnableWrites = true; o.SessionOptions = new(stopGracePeriod: TimeSpan.FromMilliseconds(100)); });
            foreach (var device in devices) builder.Services.AddDfuiCommunication(o =>
            {
                o.AddDevice(new(device.Id, "Simulated lifecycle device", SimulatorSessionFactory.CapabilityId, null, CommunicationResourceIdentity.Named("simulation", device.Id)));
                o.AddPolling(new(device.Id, device.ReadPlan, new(TimeSpan.FromMilliseconds(100))));
            });
            _host = builder.Build(); Runtime = _host.Services.GetRequiredService<CommunicationSupervisor>();
            Io = _host.Services.GetRequiredService<CommunicationIoBudget>(); Leases = _host.Services.GetRequiredService<CommunicationResourceLeases>();
            _capacity = _host.Services.GetRequiredService<CommunicationCommandCapacity>(); _hub = _host.Services.GetRequiredService<CommunicationSampleHub>();
            Ensure(Counters().All(c => c.OpenCalls == 0), "Construction connected a device.");
        }
        /// <summary>
        /// 在 Bundle 中执行 Start，等待 StartAsync 返回后再继续后续处理。
        /// <para>Coordinates start in Bundle, awaiting StartAsync before continuing.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        /// <exception cref="InvalidOperationException">当前状态无法完成 Start 所要求的操作。 / The current state prevents completion of start.</exception>
        public async Task Start()
        {
            _started = true; await _host.StartAsync().WaitAsync(Deadline); await Runtime.Ready.WaitAsync(Deadline);
            foreach (var device in Runtime.GetSnapshot().Devices)
            {
                Sessions.Add(device.DeviceId, device.Session);
                _subscriptions.Add(Runtime.TrySubscribe(device.Session).Subscription ?? throw new InvalidOperationException("Missing cycle subscription."));
            }
            Ensure(Sessions.Count == 20 && _hub.GetSnapshot().Subscriptions == 20, "Wrong cycle topology.");
        }
        /// <summary>
        /// Bundle 处理 Submit 时使用 TryEnqueue，结果受本次调用上下文约束。
        /// <para>Uses TryEnqueue in the Bundle path for submit.</para>
        /// </summary>
        /// <param name="id">传给 Submit 的 string 输入。 / string input to Submit.</param>
        /// <param name="value">传给 FromInt64 的 long 输入。 / long input to FromInt64.</param>
        /// <returns>供调用方继续处理的 CommunicationCommandSubmission 结果。 / CommunicationCommandSubmission result for the caller of submit.</returns>
        public CommunicationCommandSubmission Submit(string id, long value)
        {
            var submission = Runtime.TryEnqueue(new(Sessions[id], Guid.NewGuid(), "simulation-cycle-probe", null, [KeyValuePair.Create("P0", CommunicationValue.FromInt64(value))]));
            Ensure(submission.Admission == CommunicationCommandAdmission.Accepted, "Cycle write was rejected."); Interlocked.Increment(ref _accepted); return submission;
        }
        /// <summary>
        /// 在 Bundle 中调度 Write And Observe All，调用方需要观察异步结果及异常。
        /// <para>Coordinates write and observe all in Bundle. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="value">传给 WriteAndObserve 的 long 输入。 / long input to WriteAndObserve.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task WriteAndObserveAll(long value) => Task.WhenAll(Sessions.Keys.Select(id => WriteAndObserve(id, value)));
        /// <summary>
        /// 在 Bundle 中执行 Write And Observe，等待 WaitAsync 返回后再继续后续处理。
        /// <para>Coordinates write and observe in Bundle, awaiting WaitAsync before continuing.</para>
        /// </summary>
        /// <param name="id">传给 Submit 的 string 输入。 / string input to Submit.</param>
        /// <param name="value">传给 Submit 的 long 输入。 / long input to Submit.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task WriteAndObserve(string id, long value)
        {
            var submission = Submit(id, value); var result = await submission.Ticket.Completion.WaitAsync(Deadline);
            Ensure(result.Progress["P0"].Stage == CommunicationWriteStage.Acknowledged, "Cycle write not acknowledged."); Interlocked.Increment(ref _acknowledged);
            var subscription = _subscriptions.Single(s => s.GetSnapshot().Session.DeviceId == id);
            using var timeout = new CancellationTokenSource(Deadline);
            while (true)
            {
                var batch = await subscription.ReadAsync(cancellationToken: timeout.Token);
                Ensure(!batch.Completed && batch.Samples.All(s => s.Quality == CommunicationQuality.Good), "Cycle read failed or ended.");
                if (batch.Samples.Any(s => s.PointId == "P0" && Equals(s.Value?.ToObject(), value))) return;
            }
        }
        /// <summary>
        /// 在 Bundle 中执行 Close，等待 StopAsync 返回后再继续后续处理。
        /// <para>Coordinates close in Bundle, awaiting StopAsync before continuing.</para>
        /// </summary>
        /// <param name="cancelWait">传给 Close 的 bool 输入。省略时为 <c>false</c>。 / bool input to Close. Defaults to <c>false</c>.</param>
        /// <returns>异步完成后提供 Close 的处理结果。 / Await for the result of close.</returns>
        public async Task<HostResult> Close(bool cancelWait = false)
        {
            Ensure(!_closed, "Probe attempted duplicate host close."); _closed = true; string? failure = null;
            var waitOutcome = "NotRequested";
            var timer = Stopwatch.StartNew();
            try
            {
                if (_started)
                {
                    if (cancelWait)
                    {
                        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
                        try { await Runtime.StopAsync(cancellation.Token); Ensure(Runtime.ResourcesReleased.IsCompletedSuccessfully, "Completed wait without release."); waitOutcome = "AlreadyCompletedAndReleased"; }
                        catch (OperationCanceledException error) when (error.CancellationToken == cancellation.Token) { waitOutcome = "Canceled"; }
                    }
                    await _host.StopAsync().WaitAsync(TimeSpan.FromSeconds(10));
                }
            }
            catch (Exception error) { failure = "Stop:" + error.GetType().Name; }
            timer.Stop();
            var disposal = Stopwatch.StartNew();
            try { await ((IAsyncDisposable)_host).DisposeAsync().AsTask().WaitAsync(Deadline); }
            catch (Exception error) { failure ??= "Dispose:" + error.GetType().Name; }
            disposal.Stop();
            if (Held is not null)
                try { var result = await Held.Ticket.Completion.WaitAsync(Deadline); Ensure(result.Progress["P0"].Stage == CommunicationWriteStage.Indeterminate, "Sent held write lost uncertainty."); _indeterminate++; }
                catch (Exception error) { failure ??= "HeldWrite:" + error.GetType().Name; }
            var sessions = _registry.Snapshot();
            if (Held is not null && sessions.Sum(s => s.AbortRequests) == 0) failure ??= "HeldWriteWasNotActuallyInterrupted";
            var released = Released(); var counters = Counters(); var writes = counters.Sum(c => c.WriteCalls); var applied = counters.Sum(c => c.AppliedWrites);
            if (writes != _accepted || applied != _acknowledged || _accepted != _acknowledged + _indeterminate || timer.Elapsed.TotalMilliseconds > 10_000) failure ??= "CommandOrStopAccounting";
            var io = Io.GetSnapshot(); var capacity = _capacity.GetSnapshot(); var hub = _hub.GetSnapshot();
            var counts = new ReleaseCounts(io.Active, io.Waiting, capacity.Outstanding, capacity.OutstandingBytes, Leases.Count,
                hub.Streams, hub.Points, hub.PointIdentityBytes, hub.Subscriptions, hub.ReservedBufferBytes, counters.Count(c => c.ActiveSession is not null));
            return new(released, sessions.Length, sessions.Count(s => s.Disposed), sessions.Count(s => s.ActiveOperation), writes, applied,
                sessions.Sum(s => s.AbortRequests), _accepted, _acknowledged, _indeterminate, timer.Elapsed.TotalMilliseconds,
                disposal.Elapsed.TotalMilliseconds, HeldOwnershipVerified, waitOutcome, counts, failure);
        }
        /// <summary>
        /// Bundle 处理 Released 时使用 GetSnapshot，结果受本次调用上下文约束。
        /// <para>Uses GetSnapshot in the Bundle path for released.</para>
        /// </summary>
        /// <returns>满足 Released 判定条件时为真。 / True when the released condition holds.</returns>
        public bool Released()
        {
            var io = Io.GetSnapshot(); var commands = _capacity.GetSnapshot(); var hub = _hub.GetSnapshot(); var sessions = _registry.Snapshot();
            return Runtime.ResourcesReleased.IsCompletedSuccessfully && Runtime.Completion.IsCompletedSuccessfully &&
                io.Active == 0 && io.Waiting == 0 && commands.Outstanding == 0 && commands.OutstandingBytes == 0 && Leases.Count == 0 &&
                hub.Streams == 0 && hub.Points == 0 && hub.PointIdentityBytes == 0 && hub.Subscriptions == 0 && hub.ReservedBufferBytes == 0 &&
                sessions.All(s => s.Disposed && !s.ActiveOperation) && Counters().All(s => s.ActiveSession is null) &&
                _subscriptions.All(s => { var v = s.GetSnapshot(); return v.Disposed && v.BufferedSamples == 0 && v.BufferedBytes == 0 && v.Offered == v.Delivered + v.Coalesced + v.Dropped; });
        }
        /// <summary>
        /// Bundle 处理 Counters 时使用 Order，结果受本次调用上下文约束。
        /// <para>Uses Order in the Bundle path for counters.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 SimulatorDeviceSnapshot[] 结果。 / SimulatorDeviceSnapshot[] result for the caller of counters.</returns>
        public SimulatorDeviceSnapshot[] Counters() => Catalog.Devices.Keys.Order(StringComparer.Ordinal).Select(Catalog.GetSnapshot).ToArray();
    }
    private static async Task Until(Func<bool> condition)
    { using var timeout = new CancellationTokenSource(Deadline); while (!condition()) await Task.Delay(5, timeout.Token); }
    private static ProcessRow Resources()
    {
        using var process = Process.GetCurrentProcess(); process.Refresh();
        // GetTotalMemory(false) can race a concurrent GC and return a transient negative sample.
        // Preserve the retry count in evidence; a persistent invalid reading still fails the probe.
        var managed = GC.GetTotalMemory(false);
        var retries = 0;
        while (managed <= 0 && retries < 3)
        {
            Thread.Yield();
            managed = GC.GetTotalMemory(false);
            retries++;
        }
        Ensure(managed > 0, "Managed memory measurement remained invalid.");
        return new(process.WorkingSet64, process.PrivateMemorySize64, managed, process.Threads.Count,
            OperatingSystem.IsLinux() ? Directory.EnumerateFileSystemEntries("/proc/self/fd").Count() : process.HandleCount,
            retries);
    }
    private static void Ensure(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
}
