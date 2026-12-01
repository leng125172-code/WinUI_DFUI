using WinUI.DFUI.Localization;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Hosting;

/// <summary>One progress update emitted during workbench startup.</summary>
public sealed record DfuiStartupProgress(double Progress, string Status);

/// <summary>A discrete initialization stage executed before the industrial workbench is revealed.</summary>
public interface IDfuiStartupTask
{
    string Name { get; }
    int Order => 0;

    /// <summary>Relative share of overall startup progress.</summary>
    double Weight => 1;

    /// <summary>Names of stages that must complete before this stage starts.</summary>
    IReadOnlyList<string> DependsOn => [];

    /// <summary>Opt in for stages that must access a WinUI object. Other stages execute on worker threads.</summary>
    bool RequiresUiThread => false;

    Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken);
}

/// <summary>Coordinates startup stages and delivers monotonic progress.</summary>
public interface IDfuiStartupRunner
{
    Task RunAsync(Action<double, string> reportProgress, CancellationToken cancellationToken = default);
}

internal sealed class DfuiStartupRunner(
    IEnumerable<IDfuiStartupTask> tasks,
    IDfuiDispatcher dispatcher,
    ILogger<DfuiStartupRunner> logger) : IDfuiStartupRunner
{
    private readonly IDfuiStartupTask[] _tasks = OrderTasks(tasks);
    private readonly SemaphoreSlim _runGate = new(1, 1);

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

        public void Stop()
        {
            lock (_gate)
                _finished = true;
        }
    }
}
