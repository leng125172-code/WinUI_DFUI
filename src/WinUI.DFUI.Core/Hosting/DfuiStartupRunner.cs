// ============================================================================
// 文件名称 / File Name   : DfuiStartupRunner.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiStartupTask.cs 拆分 / Extracted from IDfuiStartupTask.cs
// 功能说明 / Description : 为 IDfuiStartupTask 提供 RunAsync, DeliverProgressAsync, report 操作，调用范围由 DfuiStartupRunner 限定。
//                          Provides RunAsync, DeliverProgressAsync, report operations for IDfuiStartupTask through DfuiStartupRunner.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 StartupTask 的数据边界。
//                          Coordinates data exchanged with StartupTask in Hosting.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiStartupRunner(
    IEnumerable<IDfuiStartupTask> tasks,
    IDfuiDispatcher dispatcher,
    ILogger<DfuiStartupRunner> logger) : IDfuiStartupRunner
{
    private readonly IDfuiStartupTask[] _tasks = OrderTasks(tasks);
    private readonly SemaphoreSlim _runGate = new(1, 1);

    /// <summary>
    /// 在 DfuiStartupRunner 中执行 Run，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates run in DfuiStartupRunner, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="reportProgress">本次调用使用的 reportProgress 委托，由调用方提供。不可为空。 / Caller-provided delegate for report progress. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task RunAsync(Action<double, string> reportProgress, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reportProgress);
        await _runGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_tasks.Length == 0)
            {
                await DeliverProgressAsync(reportProgress, 1, DfuiStringCatalog.Core.Get("StartupReady")).ConfigureAwait(false);
                return;
            }

            double largestWeight = _tasks.Max(task => task.Weight);
            double totalWeight = _tasks.Sum(task => task.Weight / largestWeight);
            double offset = 0;
            for (int index = 0; index < _tasks.Length; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var task = _tasks[index];
                double end = index == _tasks.Length - 1 ? 1 : offset + task.Weight / largestWeight / totalWeight;
                var stage = new StageProgress(offset, end, task.Name,
                    (value, status) => DeliverProgressAsync(reportProgress, value, status));
                var watch = Stopwatch.StartNew();
                logger.LogInformation("Starting DFUI startup stage {StageName} ({Index}/{Total})", task.Name, index + 1, _tasks.Length);
                try
                {
                    if (task.RequiresUiThread)
                        await dispatcher.EnqueueAsync(() => task.ExecuteAsync(stage, cancellationToken)).ConfigureAwait(false);
                    else
                        await Task.Run(() => task.ExecuteAsync(stage, cancellationToken), cancellationToken).ConfigureAwait(false);

                    cancellationToken.ThrowIfCancellationRequested();
                    await stage.FinishAsync().ConfigureAwait(false);
                    logger.LogInformation("Completed DFUI startup stage {StageName} in {ElapsedMs} ms", task.Name, watch.ElapsedMilliseconds);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    logger.LogInformation("Cancelled DFUI startup stage {StageName}", task.Name);
                    throw;
                }
                catch (Exception error)
                {
                    logger.LogError(error, "DFUI startup stage {StageName} failed after {ElapsedMs} ms", task.Name, watch.ElapsedMilliseconds);
                    throw;
                }
                finally
                {
                    stage.Stop();
                }
                offset = end;
            }
        }
        finally
        {
            _runGate.Release();
        }
    }

    private async Task DeliverProgressAsync(Action<double, string> report, double value, string status)
    {
        try
        {
            // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
            // [AI-Note] Check thread affinity before touching UI state from background work.
            if (dispatcher.IsAttached && !dispatcher.HasThreadAccess)
                await dispatcher.EnqueueAsync(() => report(value, status)).ConfigureAwait(false);
            else
                report(value, status);
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "DFUI startup progress observer failed");
        }
    }

    private static IDfuiStartupTask[] OrderTasks(IEnumerable<IDfuiStartupTask> tasks)
    {
        var pending = tasks.OrderBy(task => task.Order).ToList();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var task in pending)
        {
            if (string.IsNullOrWhiteSpace(task.Name) || !names.Add(task.Name))
                throw new InvalidOperationException($"DFUI startup stage names must be unique and nonempty: '{task.Name}'.");
            // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
            // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
            if (!double.IsFinite(task.Weight) || task.Weight <= 0)
                throw new InvalidOperationException($"DFUI startup stage '{task.Name}' requires a finite positive weight.");
        }

        foreach (var task in pending)
            foreach (var dependency in task.DependsOn)
                if (!names.Contains(dependency))
                    throw new InvalidOperationException($"DFUI startup stage '{task.Name}' depends on missing stage '{dependency}'.");

        var ordered = new List<IDfuiStartupTask>(pending.Count);
        var completed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (pending.Count > 0)
        {
            int available = pending.FindIndex(task => task.DependsOn.All(completed.Contains));
            if (available < 0)
                throw new InvalidOperationException($"DFUI startup dependency cycle: {string.Join(", ", pending.Select(task => task.Name))}.");

            var task = pending[available];
            pending.RemoveAt(available);
            ordered.Add(task);
            completed.Add(task.Name);
        }
        return [.. ordered];
    }

    private sealed class StageProgress(double start, double end, string title, Func<double, string, Task> deliver) : IProgress<DfuiStartupProgress>
    {
        private readonly object _gate = new();
        private readonly double _start = start;
        private double _highest = start;
        private string _lastStatus = title;
        private Task _lastDelivery = Task.CompletedTask;
        private bool _finished;

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// StageProgress 处理 Report 时使用 IsFinite，结果受本次调用上下文约束。
        /// <para>Uses IsFinite in the StageProgress path for report.</para>
        /// </summary>
        /// <param name="update">传给 Clamp 的 DfuiStartupProgress 输入。 / DfuiStartupProgress input to Clamp.</param>
        public void Report(DfuiStartupProgress update)
        {
            lock (_gate)
            {
                if (_finished || !double.IsFinite(update.Progress))
                    return;
                _highest = Math.Max(_highest, _start + (end - _start) * Math.Clamp(update.Progress, 0, 1));
                _lastStatus = update.Status;
                _lastDelivery = deliver(_highest, _lastStatus);
            }
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 StageProgress 中调度 Finish，调用方需要观察异步结果及异常。
        /// <para>Coordinates finish in StageProgress. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task FinishAsync()
        {
            lock (_gate)
            {
                _finished = true;
                if (_highest < end)
                    _lastDelivery = deliver(end, _lastStatus);
                return _lastDelivery;
            }
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 为 StageProgress 约定 Stop 的调用边界，依据启动过程的当前状态处理。
        /// <para>Defines the stop operation for startup sequencing within StageProgress.</para>
        /// </summary>
        public void Stop()
        {
            lock (_gate)
                _finished = true;
        }
    }
}
