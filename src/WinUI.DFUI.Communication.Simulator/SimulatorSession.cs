// ============================================================================
// 文件名称 / File Name   : SimulatorSession.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 添加只读点数查询 / Add read-only point count query
//                          2026-12-30 Codex 只在停机仍有操作时创建等待信号 / Allocate the drain signal only for in-flight stops
// 功能说明 / Description : 处理 SimulatorSession 中的模拟设备与采样。
//                          Handles simulated devices and samples in SimulatorSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorSession 的数据边界。
//                          Coordinates data exchanged with SimulatorSession in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 处理 SimulatorSession 中的模拟设备与采样。
/// <para>Single active operation, with owned delay/cancellation and actual stopping. Not a wire protocol.</para>
/// </summary>
public sealed class SimulatorSession : ICommunicationSessionLifetime, ICommunicationSessionFaultSource, ICommunicationReadExecutor, ICommunicationWriteExecutor, ICommunicationQueryExecutor
{
    private readonly object _gate = new();
    private readonly SimulatorDeviceState _device;
    private readonly TimeProvider _clock;
    private readonly CancellationTokenSource _stopCancellation = new(), _abortCancellation = new();
    private readonly Lazy<Task> _cancelStop, _cancelAbort, _stop, _dispose;
    private readonly TaskCompletionSource _stopped = Signal();
    private readonly TaskCompletionSource<CommunicationFailureKind> _failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource? _drained;
    private bool _opened, _online, _stopping, _disposed, _active, _faulted, _closingAbort;
    private long _sequence;
    private int _aborts;
    internal SimulatorSession(SimulatorDeviceState device, CommunicationSessionId session, TimeProvider clock)
    {
        _device = device; Session = session; _clock = clock;
        _cancelStop = new(() => _stopCancellation.CancelAsync(), LazyThreadSafetyMode.ExecutionAndPublication);
        _cancelAbort = new(() => _abortCancellation.CancelAsync(), LazyThreadSafetyMode.ExecutionAndPublication);
        _stop = new(StopCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication); _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
    }
    /// <summary>
    /// 限定事件和操作所属的连接代次，重连后需重新匹配。
    /// <para>Connection generation used to correlate events and operations across reconnects.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 仅当所属工作真正退出后才可将此信号作为完成依据。
    /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
    /// </summary>
    public Task Stopped => _stopped.Task;
    /// <summary>
    /// 由当前实例的 <c>_failure.Task</c> 计算，读取时以 SimulatorSession 的状态为准。
    /// <para>Derived from <c>_failure.Task</c> in the current SimulatorSession context.</para>
    /// </summary>
    public Task<CommunicationFailureKind> Failure => _failure.Task;
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 SimulatorSessionSnapshot 结果。 / SimulatorSessionSnapshot result for the caller of get snapshot.</returns>
    public SimulatorSessionSnapshot GetSnapshot() { lock (_gate) return new(_online, _stopping, _disposed, _active, _aborts); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
    /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
    /// </remarks>
    /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>_stopping || _faulted</c>。 / Rejected when a guard holds, including <c>_stopping || _faulted</c>.</exception>
    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        Enter(opening: true);
        try
        {
            _device.Claim(this); var step = _device.BeginCall(SimulatorOperation.Open);
            await DelayAsync(step, cancellationToken).ConfigureAwait(false); CheckCancellation(cancellationToken); FailBefore(step);
            lock (_gate) { if (_stopping || _faulted) throw new CommunicationTransportException(CommunicationFailureKind.TransientTransport); _online = true; }
        }
        finally { Exit(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 仅支持 point-count，返回四字节小端点数，不推进模拟信号或故障脚本。
    /// <para>Only point-count is supported. Return a little-endian Int32 without advancing signals or fault scripts.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">缺少请求。 / A request is required.</exception>
    /// <exception cref="CommunicationTransportException">连接不匹配或未登记此操作。 / Session mismatch or unsupported operation.</exception>
    public ValueTask<CommunicationQueryResponse> QueryAsync(CommunicationQueryRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Session != Session) throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
        if (request.Name != "point-count") throw new CommunicationTransportException(CommunicationFailureKind.UnsupportedOperation);
        Enter();
        try
        {
            CheckCancellation(cancellationToken);
            Span<byte> count = stackalloc byte[sizeof(int)];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(count, _device.Definition.Points.Count);
            return ValueTask.FromResult(new CommunicationQueryResponse(request, count));
        }
        finally { Exit(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 SimulatorSession 中执行 Read，等待 DelayAsync 返回后再继续后续处理。
    /// <para>Coordinates read in SimulatorSession, awaiting DelayAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>session != Session</c>, <c>_sequence == long.MaxValue</c>。 / Rejected when a guard holds, including <c>session != Session</c>, <c>_sequence == long.MaxValue</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(plan); if (session != Session) throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
        Enter();
        try
        {
            var step = _device.BeginCall(SimulatorOperation.Read);
            await DelayAsync(step, cancellationToken).ConfigureAwait(false); CheckCancellation(cancellationToken); FailBefore(step);
            if (_sequence == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            return _device.Read(Session, plan, _sequence++, _clock.GetUtcNow(), step?.ReadQuality);
        }
        finally { Exit(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 SimulatorSession 中执行 Execute，等待 DelayAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in SimulatorSession, awaiting DelayAsync before continuing.</para>
    /// </remarks>
    /// <exception cref="CommunicationTransportException">不满足调用要求，触发条件包括 <c>step?.DisconnectAfterWrite is { } kind</c>。 / Rejected when a guard holds, including <c>step?.DisconnectAfterWrite is { } kind</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if (attempt.Request.Session != Session) { attempt.RejectUnsent(CommunicationWriteFailure.WrongSession); return; }
        Enter();
        try
        {
            var step = _device.BeginCall(SimulatorOperation.Write);
            if (step?.WriteDelayPosition is null or SimulatorWriteDelayPosition.BeforeSend) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken); FailBefore(step);
            var points = attempt.Request.Changes.Keys.Order(StringComparer.Ordinal).ToArray();
            if (!_device.ValidateAndFence(attempt, points, step)) return;
            if (step?.WriteDelayPosition == SimulatorWriteDelayPosition.AfterSend) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken);
            _device.Apply(attempt.Request, points, step?.ApplyPoints ?? points.Length);
            if (step?.DisconnectAfterWrite is { } kind) { ReportFailure(kind); throw new CommunicationTransportException(kind); }
            if (step?.WriteDelayPosition == SimulatorWriteDelayPosition.AfterApply) await DelayAsync(step, cancellationToken).ConfigureAwait(false);
            CheckCancellation(cancellationToken);
            foreach (var point in points.Take(step?.AcknowledgePoints ?? points.Length)) attempt.TryAcknowledge(Session, point);
        }
        finally { Exit(); }
    }

    internal void ReportFailure(CommunicationFailureKind kind)
    {
        lock (_gate)
        {
            if (_stopping || _disposed) return;
            _faulted = true; _online = false; _failure.TrySetResult(kind);
        }
    }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
    /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
    /// </remarks>
    public void RequestAbort()
    {
        lock (_gate)
        {
            if (_disposed || _closingAbort) return;
            if (_aborts < int.MaxValue) _aborts++;
            _online = false; _faulted = true;
            _ = _cancelAbort.Value; // Publish under the same fence used by Stop/Dispose.
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public Task StopAsync(CancellationToken cancellationToken) => _stop.Value.WaitAsync(cancellationToken);
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(_dispose.Value);
    private async Task StopCoreAsync()
    {
        Task idle;
        lock (_gate)
        {
            // [AI-Note] 拒绝新操作和登记停机等待共用同一把锁，Exit 要么已结束，要么能看到等待信号。
            // [AI-Note] Reject new work and register the stop waiter under the same lock. Exit already ran or sees it.
            _stopping = true;
            _online = false;
            idle = _active ? (_drained = Signal()).Task : Task.CompletedTask;
        }
        await _cancelStop.Value.ConfigureAwait(false); await idle.ConfigureAwait(false);
        Task abort;
        lock (_gate) { _closingAbort = true; abort = _cancelAbort.IsValueCreated ? _cancelAbort.Value : Task.CompletedTask; }
        await abort.ConfigureAwait(false);
        _device.Release(this); _stopped.TrySetResult();
    }
    private async Task DisposeCoreAsync()
    {
        await _stop.Value.ConfigureAwait(false);
        lock (_gate) _disposed = true;
        _stopCancellation.Dispose(); _abortCancellation.Dispose();
    }
    private void Enter(bool opening = false)
    {
        lock (_gate)
        {
            // An operation racing a reported disconnect must keep that cause. Replacing a
            // transient disconnect with ResourceFailure would incorrectly block reconnect.
            if (_disposed)
                throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            if (_faulted && _failure.Task.IsCompletedSuccessfully)
                throw new CommunicationTransportException(_failure.Task.Result);
            if (_stopping || _faulted || _active || (opening ? _opened : !_online))
                throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            if (opening) _opened = true;
            _active = true;
        }
    }
    private void Exit()
    {
        lock (_gate)
        {
            _active = false;
            _drained?.TrySetResult();
            _drained = null;
        }
    }
    private void FailBefore(SimulatorFault? step)
    { if (step?.FailureBefore is { } kind) { ReportFailure(kind); throw new CommunicationTransportException(kind); } }
    private void CheckCancellation(CancellationToken caller)
    {
        caller.ThrowIfCancellationRequested();
        lock (_gate) if (_stopping || _faulted) throw new CommunicationTransportException(CommunicationFailureKind.TransientTransport);
    }
    private async Task DelayAsync(SimulatorFault? step, CancellationToken caller)
    {
        if (step is null || step.Delay == TimeSpan.Zero) return;
        if (step.Cancellation == SimulatorDelayCancellation.Uninterruptible)
        { await Task.Delay(step.Delay, _clock, CancellationToken.None).ConfigureAwait(false); return; }
        using var linked = step.Cancellation == SimulatorDelayCancellation.UntilAbort
            ? CancellationTokenSource.CreateLinkedTokenSource(_abortCancellation.Token)
            : CancellationTokenSource.CreateLinkedTokenSource(caller, _stopCancellation.Token, _abortCancellation.Token);
        try { await Task.Delay(step.Delay, _clock, linked.Token).ConfigureAwait(false); }
        catch (OperationCanceledException) when (caller.IsCancellationRequested) { throw new OperationCanceledException(caller); }
    }
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
