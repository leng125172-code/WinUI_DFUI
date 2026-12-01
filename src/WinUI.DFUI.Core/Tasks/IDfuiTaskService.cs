using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Tasks;

public enum DfuiTaskState { Queued, Running, Succeeded, Failed, Canceled }
public enum DfuiTaskEventKind { Queued, Started, Progress, Completed, Failed, Canceled }

/// <summary>A runtime task. Each execution receives its own asynchronous DI scope.</summary>
public interface IDfuiTask
{
    Task ExecuteAsync(DfuiTaskContext context);
}

public sealed class DfuiTaskOptions
{
    public int QueueCapacity { get; set; } = 64;
    public int MaxConcurrency { get; set; } = 2;
    public int HistoryCapacity { get; set; } = 100;
    public int EventCapacity { get; set; } = 256;
}

/// <summary>An immutable execution state. Revision increases for every accepted change.</summary>
public sealed class DfuiTaskSnapshot
{
    internal DfuiTaskSnapshot(Guid executionId, string definitionId, Guid? retryOfExecutionId,
        DfuiTaskState state, long revision, double progress, string? message, bool cancellationRequested,
        string? error, DateTimeOffset queuedAt, DateTimeOffset? startedAt, DateTimeOffset? finishedAt)
    {
        ExecutionId = executionId; DefinitionId = definitionId; RetryOfExecutionId = retryOfExecutionId;
        State = state; Revision = revision; Progress = progress; Message = message;
        CancellationRequested = cancellationRequested; Error = error;
        QueuedAt = queuedAt; StartedAt = startedAt; FinishedAt = finishedAt;
    }
    public Guid ExecutionId { get; }
    public string DefinitionId { get; }
    public Guid? RetryOfExecutionId { get; }
    public DfuiTaskState State { get; }
    public long Revision { get; }
    public double Progress { get; }
    public string? Message { get; }
    public bool CancellationRequested { get; }
    public string? Error { get; }
    public DateTimeOffset QueuedAt { get; }
    public DateTimeOffset? StartedAt { get; }
    public DateTimeOffset? FinishedAt { get; }
    public override string ToString() => DefinitionId;
}

/// <summary>Best-effort host-local notification. Query snapshots to recover from event overflow.</summary>
public sealed class DfuiTaskEvent
{
    internal DfuiTaskEvent(DfuiTaskEventKind kind, DfuiTaskSnapshot snapshot) { Kind = kind; Snapshot = snapshot; }
    public DfuiTaskEventKind Kind { get; }
    public DfuiTaskSnapshot Snapshot { get; }
}

public sealed class DfuiTaskContext
{
    private readonly Func<double, string?, bool> _report;
    internal DfuiTaskContext(Guid executionId, string definitionId, CancellationToken cancellationToken,
        Func<double, string?, bool> report)
    { ExecutionId = executionId; DefinitionId = definitionId; CancellationToken = cancellationToken; _report = report; }
    public Guid ExecutionId { get; }
    public string DefinitionId { get; }
    public CancellationToken CancellationToken { get; }
    public bool ReportProgress(double progress, string? message = null) => _report(progress, message);
}

public sealed class DfuiTaskHandle
{
    private readonly Func<DfuiTaskSnapshot> _snapshot;
    internal DfuiTaskHandle(Guid executionId, Task<DfuiTaskSnapshot> completion, Func<DfuiTaskSnapshot> snapshot)
    { ExecutionId = executionId; Completion = completion; _snapshot = snapshot; }
    public Guid ExecutionId { get; }
    public Task<DfuiTaskSnapshot> Completion { get; }
    public DfuiTaskSnapshot Snapshot => _snapshot();
}

public interface IDfuiTaskService
{
    DfuiTaskHandle Enqueue(string definitionId);
    DfuiTaskHandle Retry(Guid executionId);
    bool Cancel(Guid executionId);
    DfuiTaskSnapshot? GetSnapshot(Guid executionId);
    IReadOnlyList<DfuiTaskSnapshot> GetSnapshots();
    long DroppedEvents { get; }
    long FailedEvents { get; }
}

public static class DfuiTaskRegistration
{
    public static IServiceCollection AddDfuiTasks(this IServiceCollection services, Action<DfuiTaskOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddDfuiMessaging();
        services.AddOptions<DfuiTaskOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton<DfuiTaskService>();
        services.TryAddSingleton<IDfuiTaskService>(provider => provider.GetRequiredService<DfuiTaskService>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiTaskHostedService>());
        return services;
    }

    public static IServiceCollection AddDfuiTask<TTask>(this IServiceCollection services, string definitionId,
        int maxConcurrency = 1) where TTask : class, IDfuiTask
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(definitionId);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrency, 1);
        var previous = services.Select(item => item.ImplementationInstance).OfType<TaskDefinition>()
            .FirstOrDefault(item => item.Id == definitionId);
        if (previous is not null)
        {
            if (previous.TaskType != typeof(TTask) || previous.MaxConcurrency != maxConcurrency)
                throw new InvalidOperationException($"Conflicting runtime task definition: {definitionId}.");
            return services;
        }
        services.AddDfuiTasks();
        services.TryAddTransient<TTask>();
        services.AddSingleton(new TaskDefinition(definitionId, typeof(TTask), maxConcurrency));
        return services;
    }
}

internal sealed record TaskDefinition(string Id, Type TaskType, int MaxConcurrency);

internal sealed class DfuiTaskHostedService(DfuiTaskService tasks) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => tasks.StartAsync(cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken) => tasks.StopAsync(cancellationToken);
}

internal sealed class DfuiTaskService : IDfuiTaskService, IDisposable
{
    private readonly object _gate = new();
    private readonly Dictionary<string, TaskDefinition> _definitions;
    private readonly Dictionary<Guid, Execution> _executions = [];
    private readonly List<Execution> _queue = [];
    private readonly HashSet<Execution> _running = [];
    private readonly Queue<Guid> _history = [];
    private readonly IServiceScopeFactory _services;
    private readonly IDfuiMessageBus _messages;
    private readonly ILogger<DfuiTaskService> _logger;
    private readonly DfuiTaskOptions _options;
    private readonly Channel<DfuiTaskEvent> _events;
    private readonly CancellationTokenSource _stopEvents = new();
    private Task _eventPump = Task.CompletedTask;
    private bool _started, _accepting, _stopped;
    private long _droppedEvents, _failedEvents;

    public DfuiTaskService(IEnumerable<TaskDefinition> definitions, IServiceScopeFactory services,
        IDfuiMessageBus messages, ILogger<DfuiTaskService> logger, IOptions<DfuiTaskOptions> options)
    {
        _definitions = definitions.ToDictionary(item => item.Id, StringComparer.Ordinal);
        _services = services; _messages = messages; _logger = logger;
        var value = options.Value;
        if (value.QueueCapacity < 1 || value.MaxConcurrency < 1 || value.HistoryCapacity < 0 || value.EventCapacity < 1)
            throw new ArgumentOutOfRangeException(nameof(options), "Runtime task capacities and concurrency must be positive; history may be zero.");
        _options = new DfuiTaskOptions { QueueCapacity = value.QueueCapacity, MaxConcurrency = value.MaxConcurrency,
            HistoryCapacity = value.HistoryCapacity, EventCapacity = value.EventCapacity };
        _events = Channel.CreateBounded<DfuiTaskEvent>(new BoundedChannelOptions(_options.EventCapacity)
            { SingleReader = true, FullMode = BoundedChannelFullMode.Wait, AllowSynchronousContinuations = false });
    }

    public long DroppedEvents => Interlocked.Read(ref _droppedEvents);
    public long FailedEvents => Interlocked.Read(ref _failedEvents);

    internal Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_stopped) throw new InvalidOperationException("A stopped runtime task service cannot be restarted.");
            if (_started) return Task.CompletedTask;
            _started = _accepting = true;
            _eventPump = Task.Run(PublishEventsAsync);
        }
        return Task.CompletedTask;
    }

    public DfuiTaskHandle Enqueue(string definitionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(definitionId);
        lock (_gate) return EnqueueLocked(definitionId, null);
    }

    private DfuiTaskHandle EnqueueLocked(string definitionId, Guid? retryOf)
    {
        if (!_accepting) throw new InvalidOperationException("Runtime tasks require a started, accepting host.");
        if (!_definitions.TryGetValue(definitionId, out var definition))
            throw new KeyNotFoundException($"Unknown runtime task definition: {definitionId}.");
        if (_queue.Count >= _options.QueueCapacity)
            throw new InvalidOperationException("The runtime task queue is full.");
        var execution = new Execution(definition, retryOf);
        _executions.Add(execution.Id, execution);
        _queue.Add(execution);
        EmitLocked(execution, DfuiTaskEventKind.Queued);
        PumpLocked();
        return new DfuiTaskHandle(execution.Id, execution.Completion.Task, () =>
        { lock (_gate) return execution.Snapshot; });
    }

    public DfuiTaskHandle Retry(Guid executionId)
    {
        lock (_gate)
        {
            if (!_executions.TryGetValue(executionId, out var previous))
                throw new KeyNotFoundException("The execution is unknown or has left the retained history.");
            if (previous.State is not (DfuiTaskState.Failed or DfuiTaskState.Canceled))
                throw new InvalidOperationException("Only failed or canceled executions may be retried.");
            return EnqueueLocked(previous.Definition.Id, executionId);
        }
    }

    public bool Cancel(Guid executionId)
    {
        Execution execution;
        lock (_gate)
        {
            if (!_executions.TryGetValue(executionId, out execution!) || execution.IsTerminal || execution.CancelRequested)
                return false;
            execution.CancelRequested = true;
            execution.Revision++;
            if (execution.State == DfuiTaskState.Queued)
            {
                _queue.Remove(execution);
                FinishLocked(execution, DfuiTaskState.Canceled, null);
                PumpLocked();
                return true;
            }
        }
        RequestCancellation(execution);
        return true;
    }

    public DfuiTaskSnapshot? GetSnapshot(Guid executionId)
    { lock (_gate) return _executions.GetValueOrDefault(executionId)?.Snapshot; }

    public IReadOnlyList<DfuiTaskSnapshot> GetSnapshots()
    { lock (_gate) return _executions.Values.Select(item => item.Snapshot).OrderBy(item => item.QueuedAt).ToArray(); }

    private void PumpLocked()
    {
        while (_accepting && _running.Count < _options.MaxConcurrency)
        {
            int index = _queue.FindIndex(item => _running.Count(active => active.Definition.Id == item.Definition.Id)
                < item.Definition.MaxConcurrency);
            if (index < 0) return;
            var execution = _queue[index];
            _queue.RemoveAt(index);
            execution.State = DfuiTaskState.Running;
            execution.StartedAt = DateTimeOffset.UtcNow;
            execution.Revision++;
            _running.Add(execution);
            EmitLocked(execution, DfuiTaskEventKind.Started);
            _ = Task.Run(() => ExecuteAsync(execution));
        }
    }

    private async Task ExecuteAsync(Execution execution)
    {
        Exception? error = null;
        try
        {
            var dependencies = _services.CreateAsyncScope();
            await using (dependencies.ConfigureAwait(false))
            {
                execution.Cancellation.Token.ThrowIfCancellationRequested();
                var task = (IDfuiTask)dependencies.ServiceProvider.GetRequiredService(execution.Definition.TaskType);
                var context = new DfuiTaskContext(execution.Id, execution.Definition.Id,
                    execution.Cancellation.Token, (progress, message) => ReportProgress(execution, progress, message));
                await task.ExecuteAsync(context).ConfigureAwait(false);
            }
        }
        catch (Exception exception) { error = exception; }
        execution.DisposeCancellation();
        lock (_gate)
        {
            var state = execution.CancelRequested ? DfuiTaskState.Canceled :
                error is null ? DfuiTaskState.Succeeded : DfuiTaskState.Failed;
            _running.Remove(execution);
            FinishLocked(execution, state, error);
            PumpLocked();
        }
    }

    private bool ReportProgress(Execution execution, double progress, string? message)
    {
        if (!double.IsFinite(progress) || progress < 0 || progress > 1)
            throw new ArgumentOutOfRangeException(nameof(progress), "Progress must be finite and between zero and one.");
        lock (_gate)
        {
            if (execution.IsTerminal || execution.CancelRequested) return false;
            if (progress < execution.Progress)
                throw new ArgumentOutOfRangeException(nameof(progress), "Progress cannot decrease.");
            execution.Progress = progress; execution.Message = message; execution.Revision++;
            EmitLocked(execution, DfuiTaskEventKind.Progress);
            return true;
        }
    }

    private void FinishLocked(Execution execution, DfuiTaskState state, Exception? error)
    {
        if (execution.StartedAt is null) execution.DisposeCancellation();
        execution.State = state; execution.FinishedAt = DateTimeOffset.UtcNow; execution.Revision++;
        if (state == DfuiTaskState.Succeeded) execution.Progress = 1;
        if (state == DfuiTaskState.Failed)
        {
            execution.Error = error?.ToString();
            _logger.LogError(error, "Runtime task {DefinitionId} execution {ExecutionId} failed.", execution.Definition.Id, execution.Id);
        }
        else if (error is not null && error is not OperationCanceledException)
        {
            execution.Error = error.ToString();
            _logger.LogError(error, "Runtime task {ExecutionId} reported an error while cancellation was requested.", execution.Id);
        }
        EmitLocked(execution, state switch
        {
            DfuiTaskState.Succeeded => DfuiTaskEventKind.Completed,
            DfuiTaskState.Failed => DfuiTaskEventKind.Failed,
            _ => DfuiTaskEventKind.Canceled
        });
        _history.Enqueue(execution.Id);
        while (_history.Count > _options.HistoryCapacity) _executions.Remove(_history.Dequeue());
        execution.Completion.TrySetResult(execution.Snapshot);
    }

    private void EmitLocked(Execution execution, DfuiTaskEventKind kind)
    {
        if (_events.Writer.TryWrite(new DfuiTaskEvent(kind, execution.Snapshot))) return;
        long dropped = Interlocked.Increment(ref _droppedEvents);
        if (dropped == 1 || (dropped & (dropped - 1)) == 0)
            _logger.LogWarning("Runtime task event buffer is unavailable. Dropped events: {DroppedEvents}. Read task snapshots to resynchronize.", dropped);
    }

    private async Task PublishEventsAsync()
    {
        try
        {
            await foreach (var notification in _events.Reader.ReadAllAsync(_stopEvents.Token).ConfigureAwait(false))
                await PublishEventAsync(notification).WaitAsync(_stopEvents.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_stopEvents.IsCancellationRequested)
        { Interlocked.Increment(ref _droppedEvents); }
        finally
        {
            while (_events.Reader.TryRead(out _)) Interlocked.Increment(ref _droppedEvents);
        }
    }

    private async Task PublishEventAsync(DfuiTaskEvent notification)
    {
        try { await _messages.PublishAsync(notification, cancellationToken: _stopEvents.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (_stopEvents.IsCancellationRequested) { }
        catch (Exception error)
        {
            Interlocked.Increment(ref _failedEvents);
            _logger.LogError(error, "Runtime task event delivery failed for execution {ExecutionId}, revision {Revision}.",
                notification.Snapshot.ExecutionId, notification.Snapshot.Revision);
        }
    }

    private void RequestCancellation(Execution execution) => _ = Task.Run(() =>
    {
        try { execution.RequestCancellation(); }
        catch (Exception error) { _logger.LogError(error, "Cancellation callback failed for runtime execution {ExecutionId}.", execution.Id); }
    });

    private Task[] BeginStop()
    {
        Execution[] running;
        lock (_gate)
        {
            _accepting = false; _stopped = true;
            foreach (var execution in _queue)
            {
                execution.CancelRequested = true;
                FinishLocked(execution, DfuiTaskState.Canceled, null);
            }
            _queue.Clear();
            running = [.. _running];
            foreach (var execution in running)
                if (!execution.CancelRequested) { execution.CancelRequested = true; execution.Revision++; }
        }
        foreach (var execution in running) RequestCancellation(execution);
        return running.Select(item => (Task)item.Completion.Task).ToArray();
    }

    internal async Task StopAsync(CancellationToken cancellationToken)
    {
        var running = BeginStop();
        try
        {
            await Task.WhenAll(running).WaitAsync(cancellationToken).ConfigureAwait(false);
            _events.Writer.TryComplete();
            await _eventPump.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _events.Writer.TryComplete();
            StopEventDelivery();
        }
    }

    public void Dispose()
    {
        BeginStop();
        _events.Writer.TryComplete();
        StopEventDelivery();
    }

    private void StopEventDelivery() => _ = Task.Run(() =>
    {
        try { _stopEvents.Cancel(); }
        catch (Exception error) { _logger.LogError(error, "Runtime task event cancellation callback failed."); }
    });

    private sealed class Execution(TaskDefinition definition, Guid? retryOf)
    {
        private readonly object _cancellationGate = new();
        private bool _disposedCancellation;
        public Guid Id { get; } = Guid.NewGuid();
        public TaskDefinition Definition { get; } = definition;
        public Guid? RetryOf { get; } = retryOf;
        public DfuiTaskState State = DfuiTaskState.Queued;
        public long Revision = 1;
        public double Progress;
        public string? Message, Error;
        public bool CancelRequested;
        public DateTimeOffset QueuedAt { get; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? StartedAt, FinishedAt;
        public CancellationTokenSource Cancellation { get; } = new();
        public TaskCompletionSource<DfuiTaskSnapshot> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool IsTerminal => State is DfuiTaskState.Succeeded or DfuiTaskState.Failed or DfuiTaskState.Canceled;
        public DfuiTaskSnapshot Snapshot => new(Id, Definition.Id, RetryOf, State, Revision, Progress, Message,
            CancelRequested, Error, QueuedAt, StartedAt, FinishedAt);
        public void RequestCancellation()
        { lock (_cancellationGate) if (!_disposedCancellation) Cancellation.Cancel(); }
        public void DisposeCancellation()
        { lock (_cancellationGate) { _disposedCancellation = true; Cancellation.Dispose(); } }
    }
}
