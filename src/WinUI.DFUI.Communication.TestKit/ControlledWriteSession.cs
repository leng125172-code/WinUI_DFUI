// ============================================================================
// 文件名称 / File Name   : ControlledWriteSession.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ControlledWriteSession 中的指示灯与点阵。
//                          Handles indicator cells in ControlledWriteSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledWriteSession 的数据边界。
//                          Coordinates data exchanged with ControlledWriteSession in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ControlledWriteSession 中的指示灯与点阵。
/// <para>In-memory lifetime + write fixture. Counters/ACKs are simulated, not device evidence.</para>
/// </summary>
public sealed class ControlledWriteSession : ICommunicationSessionLifetime, ICommunicationWriteExecutor
{
    private readonly ControlledWriteSessionSettings _settings;
    private readonly ConcurrentQueue<string> _events = new();
    private readonly TaskCompletionSource _writeFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _writes, _activeWrites, _activeCallbacks, _unsafeStop, _unsafeDispose, _abortRequested;

    /// <summary>
    /// 为 ControlledWriteSession 绑定本次使用的依赖与初始条件（settings）。
    /// <para>Initializes ControlledWriteSession with the supplied settings context.</para>
    /// </summary>
    /// <param name="settings">传给 ControlledWriteSession 的 ControlledWriteSessionSettings? 输入。省略时为 <c>null</c>。 / ControlledWriteSessionSettings? input to ControlledWriteSession. Defaults to <c>null</c>.</param>
    public ControlledWriteSession(ControlledWriteSessionSettings? settings = null)
    {
        _settings = settings ?? new(); Lifetime = new(_settings.Lifetime);
        if (!_settings.HoldWrite) WriteGate.Release();
        if (!_settings.HoldWriteCancellationCallback) WriteCancellationGate.Release();
    }
    /// <summary>
    /// 供 ControlledWriteSession 处理指示灯与点阵时使用的 Lifetime，按 ControlledSessionLifetime 契约传递。
    /// <para>Carries lifetime as ControlledSessionLifetime for indicator cells in ControlledWriteSession.</para>
    /// </summary>
    public ControlledSessionLifetime Lifetime { get; }
    /// <summary>
    /// 供 ControlledWriteSession 处理指示灯与点阵时使用的 WriteGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries write gate as CommunicationScenarioGate for indicator cells in ControlledWriteSession.</para>
    /// </summary>
    public CommunicationScenarioGate WriteGate { get; } = new();
    /// <summary>
    /// 供 ControlledWriteSession 处理指示灯与点阵时使用的 WriteCancellationGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries write cancellation gate as CommunicationScenarioGate for indicator cells in ControlledWriteSession.</para>
    /// </summary>
    public CommunicationScenarioGate WriteCancellationGate { get; } = new();
    /// <summary>
    /// 供等待方观察 ControlledWriteSession 的 Write Finished 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Write Finished milestone in ControlledWriteSession without relying on fixed delays.</para>
    /// </summary>
    public Task WriteFinished => _writeFinished.Task;
    /// <summary>
    /// 供 ControlledWriteSession 核对 Writes 的当前观测值，并发更新后应重新读取。
    /// <para>Observed writes in ControlledWriteSession. Read again after concurrent updates.</para>
    /// </summary>
    public int Writes => Volatile.Read(ref _writes);
    /// <summary>
    /// 供 ControlledWriteSession 核对 Active Writes 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active writes in ControlledWriteSession. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveWrites => Volatile.Read(ref _activeWrites);
    /// <summary>
    /// 供 ControlledWriteSession 核对 Active Write Callbacks 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active write callbacks in ControlledWriteSession. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveWriteCallbacks => Volatile.Read(ref _activeCallbacks);
    /// <summary>
    /// 供 ControlledWriteSession 核对 Stop Overlapped Write 的当前观测值，并发更新后应重新读取。
    /// <para>Observed stop overlapped write in ControlledWriteSession. Read again after concurrent updates.</para>
    /// </summary>
    public bool StopOverlappedWrite => Volatile.Read(ref _unsafeStop) != 0;
    /// <summary>
    /// 供 ControlledWriteSession 核对 Dispose Overlapped Write 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dispose overlapped write in ControlledWriteSession. Read again after concurrent updates.</para>
    /// </summary>
    public bool DisposeOverlappedWrite => Volatile.Read(ref _unsafeDispose) != 0;
    /// <summary>
    /// 由当前实例的 <c>Array.AsReadOnly(_events.ToArray())</c> 计算，读取时以 ControlledWriteSession 的状态为准。
    /// <para>Derived from <c>Array.AsReadOnly(_events.ToArray())</c> in the current ControlledWriteSession context.</para>
    /// </summary>
    public IReadOnlyList<string> Events => Array.AsReadOnly(_events.ToArray());
    /// <summary>
    /// 仅当所属工作真正退出后才可将此信号作为完成依据。
    /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
    /// </summary>
    public Task Stopped => Lifetime.Stopped;
    /// <inheritdoc />
    /// <remarks>
    /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
    /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
    /// </remarks>
    public Task OpenAsync(CancellationToken token) => Lifetime.OpenAsync(token);
    /// <inheritdoc />
    /// <remarks>
    /// 在 ControlledWriteSession 中核对 Execute 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the execute scenario in ControlledWriteSession within the supplied test conditions.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_settings.FailWrite</c>。 / Rejected when a guard holds, including <c>_settings.FailWrite</c>.</exception>
    public async Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _writes); Interlocked.Increment(ref _activeWrites); _events.Enqueue("write-enter");
        try
        {
            if (_settings.HoldWriteCancellationCallback || _settings.FailWriteCancellationCallback)
                cancellationToken.UnsafeRegister(static state => ((ControlledWriteSession)state!).WriteCancelled(), this);
            if (!attempt.TryBeginSend(attempt.Request.Session, attempt.Request.Changes.Keys)) return;
            await WriteGate.WaitAsync(CancellationToken.None).ConfigureAwait(false); // Deliberately ignore cancellation until released.
            // An abort may release the controlled call, but that release is not a device ACK.
            if (Volatile.Read(ref _abortRequested) != 0) return;
            if (_settings.FailWrite) throw new InvalidOperationException("fixture-sensitive-write-detail");
            foreach (var key in attempt.Request.Changes.Keys) attempt.TryAcknowledge(attempt.Request.Session, key);
        }
        finally { Interlocked.Decrement(ref _activeWrites); _events.Enqueue("write-exit"); _writeFinished.TrySetResult(); }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
    /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
    /// </remarks>
    public void RequestAbort()
    {
        _events.Enqueue("abort"); Volatile.Write(ref _abortRequested, 1); Lifetime.RequestAbort();
        if (_settings.ReleaseWriteOnAbort) WriteGate.Release();
        if (_settings.ReleaseCallbackOnAbort) WriteCancellationGate.Release();
    }
    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public async Task StopAsync(CancellationToken token)
    {
        if (ActiveWrites != 0 || ActiveWriteCallbacks != 0) Interlocked.Exchange(ref _unsafeStop, 1);
        _events.Enqueue("stop-enter"); await Lifetime.StopAsync(token).ConfigureAwait(false); _events.Enqueue("stop-exit");
    }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public async ValueTask DisposeAsync()
    {
        if (ActiveWrites != 0 || ActiveWriteCallbacks != 0) Interlocked.Exchange(ref _unsafeDispose, 1);
        _events.Enqueue("dispose"); await Lifetime.DisposeAsync().ConfigureAwait(false);
    }
    private void WriteCancelled()
    {
        Interlocked.Increment(ref _activeCallbacks); _events.Enqueue("callback-enter");
        try
        {
            WriteCancellationGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.FailWriteCancellationCallback) throw new InvalidOperationException("fixture-sensitive-write-callback");
        }
        finally { Interlocked.Decrement(ref _activeCallbacks); _events.Enqueue("callback-exit"); }
    }
}
