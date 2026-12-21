// ============================================================================
// 文件名称 / File Name   : ControlledSessionLifetime.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ControlledSessionLifetime 中的指示灯与点阵。
//                          Handles indicator cells in ControlledSessionLifetime.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledSessionLifetime 的数据边界。
//                          Coordinates data exchanged with ControlledSessionLifetime in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 处理 ControlledSessionLifetime 中的指示灯与点阵。
/// <para>Adversarial in-memory lifetime fixture; no sockets, SDK, authorization or real device IO.</para>
/// </summary>
public sealed class ControlledSessionLifetime : ICommunicationSessionLifetime
{
    private readonly ControlledSessionSettings _settings;
    private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ConcurrentQueue<string> _events = new();
    private readonly TaskCompletionSource _openFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stopFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _opens, _stops, _aborts, _disposes, _activeOpen, _activeStop, _activeAbort, _activeDispose;
    private int _activeCancellationCallbacks;
    private CancellationTokenRegistration _registration;

    /// <summary>
    /// 为 ControlledSessionLifetime 绑定本次使用的依赖与初始条件（settings）。
    /// <para>Initializes ControlledSessionLifetime with the supplied settings context.</para>
    /// </summary>
    /// <param name="settings">传给 ControlledSessionLifetime 的 ControlledSessionSettings? 输入。省略时为 <c>null</c>。 / ControlledSessionSettings? input to ControlledSessionLifetime. Defaults to <c>null</c>.</param>
    public ControlledSessionLifetime(ControlledSessionSettings? settings = null)
    {
        _settings = settings ?? new();
        if (!_settings.HoldOpen) OpenGate.Release();
        if (!_settings.HoldStop) StopGate.Release();
        if (!_settings.HoldAbort) AbortGate.Release();
        if (!_settings.HoldDispose) DisposeGate.Release();
        if (!_settings.HoldCancellationCallback) CancellationGate.Release();
    }

    /// <summary>
    /// 供 ControlledSessionLifetime 处理指示灯与点阵时使用的 OpenGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries open gate as CommunicationScenarioGate for indicator cells in ControlledSessionLifetime.</para>
    /// </summary>
    public CommunicationScenarioGate OpenGate { get; } = new();
    /// <summary>
    /// 供 ControlledSessionLifetime 处理指示灯与点阵时使用的 StopGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries stop gate as CommunicationScenarioGate for indicator cells in ControlledSessionLifetime.</para>
    /// </summary>
    public CommunicationScenarioGate StopGate { get; } = new();
    /// <summary>
    /// 供 ControlledSessionLifetime 处理指示灯与点阵时使用的 AbortGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries abort gate as CommunicationScenarioGate for indicator cells in ControlledSessionLifetime.</para>
    /// </summary>
    public CommunicationScenarioGate AbortGate { get; } = new();
    /// <summary>
    /// 供 ControlledSessionLifetime 处理指示灯与点阵时使用的 DisposeGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries dispose gate as CommunicationScenarioGate for indicator cells in ControlledSessionLifetime.</para>
    /// </summary>
    public CommunicationScenarioGate DisposeGate { get; } = new();
    /// <summary>
    /// 供 ControlledSessionLifetime 处理指示灯与点阵时使用的 CancellationGate，按 CommunicationScenarioGate 契约传递。
    /// <para>Carries cancellation gate as CommunicationScenarioGate for indicator cells in ControlledSessionLifetime.</para>
    /// </summary>
    public CommunicationScenarioGate CancellationGate { get; } = new();
    /// <summary>
    /// 仅当所属工作真正退出后才可将此信号作为完成依据。
    /// <para>Use this signal as a shutdown barrier only once owned work has actually drained.</para>
    /// </summary>
    public Task Stopped => _stopped.Task;
    /// <summary>
    /// 供等待方观察 ControlledSessionLifetime 的 Open Finished 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Open Finished milestone in ControlledSessionLifetime without relying on fixed delays.</para>
    /// </summary>
    public Task OpenFinished => _openFinished.Task;
    /// <summary>
    /// 供等待方观察 ControlledSessionLifetime 的 Stop Finished 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Stop Finished milestone in ControlledSessionLifetime without relying on fixed delays.</para>
    /// </summary>
    public Task StopFinished => _stopFinished.Task;
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Open Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed open calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int OpenCalls => Volatile.Read(ref _opens);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Stop Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed stop calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int StopCalls => Volatile.Read(ref _stops);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Abort Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed abort calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int AbortCalls => Volatile.Read(ref _aborts);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Dispose Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dispose calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int DisposeCalls => Volatile.Read(ref _disposes);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Active Open Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active open calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveOpenCalls => Volatile.Read(ref _activeOpen);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Active Stop Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active stop calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveStopCalls => Volatile.Read(ref _activeStop);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Active Abort Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active abort calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveAbortCalls => Volatile.Read(ref _activeAbort);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Active Dispose Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active dispose calls in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveDisposeCalls => Volatile.Read(ref _activeDispose);
    /// <summary>
    /// 供 ControlledSessionLifetime 核对 Active Cancellation Callbacks 的当前观测值，并发更新后应重新读取。
    /// <para>Observed active cancellation callbacks in ControlledSessionLifetime. Read again after concurrent updates.</para>
    /// </summary>
    public int ActiveCancellationCallbacks => Volatile.Read(ref _activeCancellationCallbacks);
    /// <summary>
    /// 由当前实例的 <c>Array.AsReadOnly(_events.ToArray())</c> 计算，读取时以 ControlledSessionLifetime 的状态为准。
    /// <para>Derived from <c>Array.AsReadOnly(_events.ToArray())</c> in the current ControlledSessionLifetime context.</para>
    /// </summary>
    public IReadOnlyList<string> Events => Array.AsReadOnly(_events.ToArray());

    /// <summary>
    /// 在 ControlledSessionLifetime 中核对 Confirm Stopped 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the confirm stopped scenario in ControlledSessionLifetime within the supplied test conditions.</para>
    /// </summary>
    public void ConfirmStopped() => _stopped.TrySetResult();
    /// <summary>
    /// 在 ControlledSessionLifetime 中核对 Fail Stopped 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the fail stopped scenario in ControlledSessionLifetime within the supplied test conditions.</para>
    /// </summary>
    public void FailStopped() => _stopped.TrySetException(new InvalidOperationException("fixture-sensitive-driver-detail"));

    /// <inheritdoc />
    /// <remarks>
    /// 按当前配置建立会话，打开任务完成前不能假定通道已就绪。
    /// <para>Opens the configured session. Wait for the open result before assuming readiness.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_settings.Faults.HasFlag(ControlledSessionFaults.Open)</c>。 / Rejected when a guard holds, including <c>_settings.Faults.HasFlag(ControlledSessionFaults.Open)</c>.</exception>
    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _opens); Interlocked.Increment(ref _activeOpen); _events.Enqueue("open-enter");
        try
        {
            if (_settings.HoldCancellationCallback || _settings.Faults.HasFlag(ControlledSessionFaults.CancellationCallback))
                _registration = cancellationToken.UnsafeRegister(static state => ((ControlledSessionLifetime)state!).CancellationCallback(), this);
            await OpenGate.WaitAsync(_settings.HonorOpenCancellation ? cancellationToken : CancellationToken.None).ConfigureAwait(false);
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Open)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeOpen); _events.Enqueue("open-exit"); _openFinished.TrySetResult(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_settings.Faults.HasFlag(ControlledSessionFaults.Stop)</c>。 / Rejected when a guard holds, including <c>_settings.Faults.HasFlag(ControlledSessionFaults.Stop)</c>.</exception>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _stops); Interlocked.Increment(ref _activeStop); _events.Enqueue("stop-enter");
        try
        {
            await StopGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            if (_settings.Faults.HasFlag(ControlledSessionFaults.StoppedSignal)) FailStopped();
            else if (!_settings.HoldStoppedSignal) ConfirmStopped();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Stop)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeStop); _events.Enqueue("stop-exit"); _stopFinished.TrySetResult(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 请求中断在途调用，完成状态仍以原始操作的退出为准。
    /// <para>Requests interruption without treating the request itself as completion of the underlying operation.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_settings.Faults.HasFlag(ControlledSessionFaults.Abort)</c>。 / Rejected when a guard holds, including <c>_settings.Faults.HasFlag(ControlledSessionFaults.Abort)</c>.</exception>
    public void RequestAbort()
    {
        Interlocked.Increment(ref _aborts); Interlocked.Increment(ref _activeAbort); _events.Enqueue("abort-enter");
        try
        {
            // Deliberately tests a broken blocking interrupt implementation when HoldAbort is set.
            AbortGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Abort)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeAbort); _events.Enqueue("abort-exit"); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_settings.Faults.HasFlag(ControlledSessionFaults.Dispose)</c>。 / Rejected when a guard holds, including <c>_settings.Faults.HasFlag(ControlledSessionFaults.Dispose)</c>.</exception>
    public async ValueTask DisposeAsync()
    {
        Interlocked.Increment(ref _disposes); Interlocked.Increment(ref _activeDispose); _events.Enqueue("dispose-enter");
        try
        {
            await DisposeGate.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            _registration.Dispose();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.Dispose)) throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeDispose); _events.Enqueue("dispose-exit"); }
    }

    private void CancellationCallback()
    {
        Interlocked.Increment(ref _activeCancellationCallbacks);
        try
        {
            CancellationGate.WaitAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_settings.Faults.HasFlag(ControlledSessionFaults.CancellationCallback))
                throw new InvalidOperationException("fixture-sensitive-driver-detail");
        }
        finally { Interlocked.Decrement(ref _activeCancellationCallbacks); }
    }
}
