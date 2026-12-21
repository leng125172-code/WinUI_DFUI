// ============================================================================
// 文件名称 / File Name   : CommunicationHeartbeatObserver.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 记录最长采样间隔与派发延迟的起点 / Locate peak sampling and dispatch delays
// 功能说明 / Description : 在通讯页测量后台心跳投递到界面线程执行之间的延迟。
//                          Measures the time from posting a heartbeat to its execution on the communication page.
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
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Demo.Pages;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Demo;

// 仅在启用通讯功能的 Demo 验收构建中编译。
// Compiled only into the opt-in Demo acceptance build with communication enabled.
internal static class CommunicationHeartbeatObserver
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan RequiredDuration = TimeSpan.FromMinutes(30);

    internal static async Task<object> ObserveAsync(string command, MainWindow window, object? current,
        string? workload = null)
    {
        const string prefix = "communication-heartbeat-";
        if (!command.StartsWith(prefix, StringComparison.Ordinal) ||
            !int.TryParse(command.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) ||
            seconds is < 2 or > 3600)
            throw new ArgumentException("Expected communication-heartbeat-<2..3600 seconds>.", nameof(command));
        if (current is not CommunicationPage page || !page.IsLoaded)
            throw new InvalidOperationException("The actual communication page must be displayed at probe start.");

        var connection = App.GetService<DemoCommunicationConnectionService>();
        var auth = App.GetService<IDfuiAuthService>();
        var before = connection.Snapshot;
        if (!before.Connected || before.Transitioning || before.SupervisorState != "Running")
            throw new InvalidOperationException("Start the optional managed-memory profile through the real Connect button first.");

        using var closed = new CancellationTokenSource();
        void OnClosed(object sender, WindowEventArgs args) => closed.Cancel();
        int lockObserved = auth.IsLocked ? 1 : 0;
        void OnLockStateChanged(object? sender, bool locked)
        {
            if (locked) Interlocked.Exchange(ref lockObserved, 1);
        }
        window.Closed += OnClosed;
        auth.LockStateChanged += OnLockStateChanged;
        var latencies = new List<double>(seconds * 20);
        var startedUtc = DateTimeOffset.UtcNow;
        // [AI-Note] 仅保留两个峰值的位置。以启动时间对齐外部记录，耗时用单调时钟计算，避免系统校时影响结果。
        // [AI-Note] Keep only the two peak locations. Anchor external comparisons to UTC and measure durations on the monotonic clock.
        long origin = Stopwatch.GetTimestamp();
        long previousTick = origin, gapStart = origin, peakGap = 0;
        long peakPost = origin, peakDispatch = -1;
        var run = Stopwatch.StartNew();
        int pending = 0, producerFinished = 0, observedTicks = 0, skippedTicks = 0, posted = 0;
        var drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        bool completed = false;
        try
        {
            await Task.Run(async () =>
            {
                using var timer = new PeriodicTimer(Interval);
                while (run.Elapsed < TimeSpan.FromSeconds(seconds) &&
                       await timer.WaitForNextTickAsync(closed.Token).ConfigureAwait(false))
                {
                    // [AI-Note] 即使前一条心跳还在排队，也要记录本次唤醒，避免把界面排队误算为采样线程停顿。
                    // [AI-Note] Count wakeups even with a pending callback to separate dispatcher backlog from producer stalls.
                    long tick = Stopwatch.GetTimestamp();
                    if (tick - previousTick > peakGap)
                    {
                        peakGap = tick - previousTick;
                        gapStart = previousTick;
                    }
                    previousTick = tick;
                    Interlocked.Increment(ref observedTicks);
                    if (Interlocked.CompareExchange(ref pending, 1, 0) != 0)
                    {
                        Interlocked.Increment(ref skippedTicks);
                        continue;
                    }

                    long queuedAt = Stopwatch.GetTimestamp();
                    if (!window.DispatcherQueue.TryEnqueue(() =>
                    {
                        long dispatchedAt = Stopwatch.GetTimestamp();
                        latencies.Add(Stopwatch.GetElapsedTime(queuedAt, dispatchedAt).TotalMilliseconds);
                        if (dispatchedAt - queuedAt > peakDispatch)
                        {
                            peakDispatch = dispatchedAt - queuedAt;
                            peakPost = queuedAt;
                        }
                        Interlocked.Exchange(ref pending, 0);
                        if (Volatile.Read(ref producerFinished) != 0) drained.TrySetResult();
                    }))
                    {
                        Interlocked.Exchange(ref pending, 0);
                        throw new InvalidOperationException("The window dispatcher rejected a heartbeat.");
                    }
                    Interlocked.Increment(ref posted);
                }
            }, closed.Token);
            completed = !closed.IsCancellationRequested && run.Elapsed >= TimeSpan.FromSeconds(seconds);
        }
        catch (OperationCanceledException) when (closed.IsCancellationRequested)
        {
            completed = false;
        }
        finally
        {
            Volatile.Write(ref producerFinished, 1);
            if (Volatile.Read(ref pending) == 0) drained.TrySetResult();
            window.Closed -= OnClosed;
            auth.LockStateChanged -= OnLockStateChanged;
        }

        double producerSeconds = run.Elapsed.TotalSeconds;
        bool callbacksDrained = false;
        try
        {
            await drained.Task.WaitAsync(TimeSpan.FromSeconds(2));
            callbacksDrained = true;
        }
        catch (TimeoutException) { }

        var after = connection.Snapshot;
        latencies.Sort();
        double p99 = latencies.Count == 0 ? double.PositiveInfinity : latencies[(int)Math.Ceiling(latencies.Count * 0.99) - 1];
        double maximum = latencies.Count == 0 ? double.PositiveInfinity : latencies[^1];
        int expectedTicks = seconds * 20;
        int missingTicks = Math.Max(0, expectedTicks - observedTicks);
        bool wasLocked = Volatile.Read(ref lockObserved) != 0 || auth.IsLocked;
        bool sustained = completed && callbacksDrained && !wasLocked && after.Connected && !after.Transitioning &&
            after.SupervisorState == "Running" && after.Generation == before.Generation &&
            after.SamplesObserved > before.SamplesObserved &&
            latencies.Count == posted && posted >= expectedTicks * 0.95 &&
            p99 <= 100 && maximum <= 500;
        bool qualifies = seconds >= RequiredDuration.TotalSeconds;
        return new
        {
            Result = qualifies ? sustained ? "PASS" : "FAIL" : sustained ? "DIAGNOSTIC" : "FAIL",
            Qualification = qualifies ? "30_MINUTE_UI_DISPATCHER" : "DURATION_BELOW_30_MINUTES",
            Command = command,
            ProcessId = Environment.ProcessId,
            Machine = Environment.MachineName,
            OS = Environment.OSVersion.VersionString,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            StartedUtc = startedUtc,
            FinishedUtc = DateTimeOffset.UtcNow,
            RequestedSeconds = seconds,
            ActualProducerSeconds = producerSeconds,
            IntervalMilliseconds = Interval.TotalMilliseconds,
            ExpectedTicks = expectedTicks,
            ObservedTicks = observedTicks,
            MissingTicks = missingTicks,
            SkippedWhilePending = skippedTicks,
            Posted = posted,
            Executed = latencies.Count,
            CallbacksDrained = callbacksDrained,
            LockObserved = wasLocked,
            P99DelayMilliseconds = double.IsFinite(p99) ? p99 : (double?)null,
            MaximumDelayMilliseconds = double.IsFinite(maximum) ? maximum : (double?)null,
            PeakTiming = new
            {
                ProducerGapStartUtc = observedTicks == 0 ? (DateTimeOffset?)null : startedUtc + Stopwatch.GetElapsedTime(origin, gapStart),
                ProducerGapMilliseconds = observedTicks == 0 ? (double?)null : Stopwatch.GetElapsedTime(0, peakGap).TotalMilliseconds,
                DispatcherPostUtc = peakDispatch < 0 ? (DateTimeOffset?)null : startedUtc + Stopwatch.GetElapsedTime(origin, peakPost),
                DispatcherRunUtc = peakDispatch < 0 ? (DateTimeOffset?)null : startedUtc + Stopwatch.GetElapsedTime(origin, peakPost + peakDispatch)
            },
            BeforeGeneration = before.Generation,
            AfterGeneration = after.Generation,
            BeforeSamples = before.SamplesObserved,
            AfterSamples = after.SamplesObserved,
            Theme = page.ActualTheme.ToString(),
            XamlRasterizationScale = page.XamlRoot?.RasterizationScale,
            UICulture = CultureInfo.CurrentUICulture.Name,
            Workload = workload ?? "Demo optional single-device managed-memory profile; no field device and no 20x100 load"
        };
    }
}
