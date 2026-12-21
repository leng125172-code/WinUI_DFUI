// ============================================================================
// 文件名称 / File Name   : DfuiTaskService.cs
// 项目/模块 / Module      : WinUI.DFUI.Tasks
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiTaskService.cs 拆分 / Extracted from IDfuiTaskService.cs
// 功能说明 / Description : 为 IDfuiTaskService 提供 ArgumentOutOfRangeException, StartAsync, Enqueue 操作，调用范围由 DfuiTaskService 限定。
//                          Provides ArgumentOutOfRangeException, StartAsync, Enqueue operations for IDfuiTaskService through DfuiTaskService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Tasks 内协调调用方和 TaskService 的数据边界。
//                          Coordinates data exchanged with TaskService in Tasks.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Threading.Channels;
using WinUI.DFUI.Messaging;

namespace WinUI.DFUI.Tasks;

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

    /// <summary>
    /// 为 DfuiTaskService 绑定本次使用的依赖与初始条件（definitions, services, messages, logger）。
    /// <para>Initializes DfuiTaskService with the supplied definitions, services, messages, logger context.</para>
    /// </summary>
    /// <param name="definitions">本次处理使用的 definitions 集合，调用期间保持内容稳定。 / Input sequence for definitions. Keep it stable during the call.</param>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="messages">本次调用的 messages 输入，按 IDfuiMessageBus 约定处理。 / IDfuiMessageBus input for messages in this operation.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value.QueueCapacity &lt; 1 || value.MaxConcurrency &lt; 1 || value.HistoryCapacity &lt; 0 || value.EventCapacity &lt; 1</c>。 / Rejected when a guard holds, including <c>value.QueueCapacity &lt; 1 || value.MaxConcurrency &lt; 1 || value.HistoryCapacity &lt; 0 || value.EventCapacity &lt; 1</c>.</exception>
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

    /// <summary>
    /// 供 DfuiTaskService 核对 Dropped Events 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dropped events in DfuiTaskService. Read again after concurrent updates.</para>
    /// </summary>
    public long DroppedEvents => Interlocked.Read(ref _droppedEvents);
    /// <summary>
    /// 供 DfuiTaskService 核对 Failed Events 的当前观测值，并发更新后应重新读取。
    /// <para>Observed failed events in DfuiTaskService. Read again after concurrent updates.</para>
    /// </summary>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiTaskService 中调度 Enqueue，调用方需要观察异步结果及异常。
    /// <para>Coordinates enqueue in DfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="definitionId">传给 EnqueueLocked 的 string 输入。不可为空。 / string input to EnqueueLocked. Required.</param>
    /// <returns>异步完成后提供 Enqueue 的处理结果。 / Await for the result of enqueue.</returns>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiTaskService 中调度 Retry，调用方需要观察异步结果及异常。
    /// <para>Coordinates retry in DfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="executionId">传给 EnqueueLocked 的 Guid 输入。 / Guid input to EnqueueLocked.</param>
    /// <returns>异步完成后提供 Retry 的处理结果。 / Await for the result of retry.</returns>
    /// <exception cref="System.Collections.Generic.KeyNotFoundException">不满足调用要求，触发条件包括 <c>!_executions.TryGetValue(executionId, out var previous)</c>。 / Rejected when a guard holds, including <c>!_executions.TryGetValue(executionId, out var previous)</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>previous.State is not (DfuiTaskState.Failed or DfuiTaskState.Canceled)</c>。 / Rejected when a guard holds, including <c>previous.State is not (DfuiTaskState.Failed or DfuiTaskState.Canceled)</c>.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiTaskService 处理 Cancel 时使用 TryGetValue，结果受本次调用上下文约束。
    /// <para>Uses TryGetValue in the DfuiTaskService path for cancel.</para>
    /// </summary>
    /// <param name="executionId">传给 TryGetValue 的 Guid 输入。 / Guid input to TryGetValue.</param>
    /// <returns>满足 Cancel 判定条件时为真。 / True when the cancel condition holds.</returns>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <param name="executionId">传给 GetValueOrDefault 的 Guid 输入。 / Guid input to GetValueOrDefault.</param>
    /// <returns>异步完成后提供 GetSnapshot 的处理结果。 / Await for the result of get snapshot.</returns>
    public DfuiTaskSnapshot? GetSnapshot(Guid executionId)
    { lock (_gate) return _executions.GetValueOrDefault(executionId)?.Snapshot; }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiTaskService 中调度 Get Snapshots，调用方需要观察异步结果及异常。
    /// <para>Coordinates get snapshots in DfuiTaskService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>异步完成后提供 GetSnapshots 的处理结果。 / Await for the result of get snapshots.</returns>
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
        // [AI-Note] 非有限数不能直接参与范围判断或坐标换算。
        // [AI-Note] Check nonfinite values before applying range or coordinate calculations.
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
            // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
            // [AI-Note] Observe all pending tasks rather than just the first completion.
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

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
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
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 Definition，按 TaskDefinition 契约传递。
        /// <para>Carries definition as TaskDefinition for background tasks and progress in Execution.</para>
        /// </summary>
        public TaskDefinition Definition { get; } = definition;
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 RetryOf，按 Guid? 契约传递。
        /// <para>Carries retry of as Guid? for background tasks and progress in Execution.</para>
        /// </summary>
        public Guid? RetryOf { get; } = retryOf;
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 State，按 DfuiTaskState 契约传递。
        /// <para>Carries state as DfuiTaskState for background tasks and progress in Execution.</para>
        /// </summary>
        public DfuiTaskState State = DfuiTaskState.Queued;
        /// <summary>
        /// 供提交方检测并发修改，使用前应与当前版本核对。
        /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
        /// </summary>
        public long Revision = 1;
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 Progress，按 double 契约传递。
        /// <para>Carries progress as double for background tasks and progress in Execution.</para>
        /// </summary>
        public double Progress;
        /// <summary>
        /// 供 Execution 呈现 Message，不作为持久化标识。
        /// <para>Presentation text for Execution message. Do not use it as a persisted key.</para>
        /// </summary>
        public string? Message, Error;
        /// <summary>
        /// 供 Execution 在处理 Cancel Requested 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for cancel requested in Execution. Re-evaluate after a state change.</para>
        /// </summary>
        public bool CancelRequested;
        /// <summary>
        /// 任务进入等待队列的时刻，用于计算排队时长。
        /// <para>Enqueue time used to measure queue delay.</para>
        /// </summary>
        public DateTimeOffset QueuedAt { get; } = DateTimeOffset.UtcNow;
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 StartedAt，按 DateTimeOffset? 契约传递。
        /// <para>Carries started at as DateTimeOffset? for background tasks and progress in Execution.</para>
        /// </summary>
        public DateTimeOffset? StartedAt, FinishedAt;
        /// <summary>
        /// 供 Execution 处理后台任务与进度时使用的 Cancellation，按 CancellationTokenSource 契约传递。
        /// <para>Carries cancellation as CancellationTokenSource for background tasks and progress in Execution.</para>
        /// </summary>
        public CancellationTokenSource Cancellation { get; } = new();
        /// <summary>
        /// 供所有者观察最终结果，不能用任务已创建来推断成功。
        /// <para>Lets the owner observe the final outcome independently of task creation.</para>
        /// </summary>
        public TaskCompletionSource<DfuiTaskSnapshot> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供 Execution 在处理 Is Terminal 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is terminal in Execution. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsTerminal => State is DfuiTaskState.Succeeded or DfuiTaskState.Failed or DfuiTaskState.Canceled;
        /// <summary>
        /// 供使用方核对当前观测结果，不能用于推断后续变化。
        /// <para>Exposes the observed state without predicting later transitions.</para>
        /// </summary>
        public DfuiTaskSnapshot Snapshot => new(Id, Definition.Id, RetryOf, State, Revision, Progress, Message,
            CancelRequested, Error, QueuedAt, StartedAt, FinishedAt);
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Execution 处理 Request Cancellation 时使用 Cancel，结果受本次调用上下文约束。
        /// <para>Uses Cancel in the Execution path for request cancellation.</para>
        /// </summary>
        public void RequestCancellation()
        { lock (_cancellationGate) if (!_disposedCancellation) Cancellation.Cancel(); }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Execution 处理 Dispose Cancellation 时使用 Dispose，结果受本次调用上下文约束。
        /// <para>Uses Dispose in the Execution path for dispose cancellation.</para>
        /// </summary>
        public void DisposeCancellation()
        { lock (_cancellationGate) { _disposedCancellation = true; Cancellation.Dispose(); } }
    }
}
