// ============================================================================
// 文件名称 / File Name   : CommunicationIoBudget.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationIoBudget 中的并发读写配额。
//                          Handles concurrent I/O budgets in CommunicationIoBudget.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationIoBudget 的数据边界。
//                          Coordinates data exchanged with CommunicationIoBudget in Communication.
// 关键约束 / Constraints : 异步及同步回退分别计数，在途操作退出后归还配额。
//                          Account for asynchronous and synchronous fallback work separately and release slots on completion.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationIoBudget 中的并发读写配额。
/// <para>Host-local bounded admission primitive, not automatic interception of driver IO. A caller must retain each lease until actual IO and cancellation callbacks finish. Stop closes admission and waits for real lease returns; it never forcibly returns permits or opens/closes a transport.</para>
/// </summary>
public sealed class CommunicationIoBudget : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationIoBudgetOptions _options;
    private readonly LinkedList<Waiter> _waiters = [];
    private readonly TaskCompletionSource _drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _stopping;
    private int _active, _sync, _peak, _peakSync;
    private long _rejected;

    /// <summary>
    /// 为 CommunicationIoBudget 绑定本次使用的依赖与初始条件（options）。
    /// <para>Initializes CommunicationIoBudget with the supplied options context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    public CommunicationIoBudget(CommunicationIoBudgetOptions? options = null) => _options = options ?? new();

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationIoBudgetSnapshot 结果。 / CommunicationIoBudgetSnapshot result for the caller of get snapshot.</returns>
    public CommunicationIoBudgetSnapshot GetSnapshot()
    { lock (_gate) return new(_stopping, _active, _sync, _waiters.Count, _peak, _peakSync, _rejected); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 CommunicationIoBudget 中调度 Acquire，调用方需要观察异步结果及异常。
    /// <para>Coordinates acquire in CommunicationIoBudget. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="kind">传给 Grant 的 CommunicationIoKind 输入。 / CommunicationIoKind input to Grant.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 AcquireAsync 的处理结果。 / Await for the result of acquire.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    public ValueTask<CommunicationIoAcquisition> AcquireAsync(CommunicationIoKind kind, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        cancellationToken.ThrowIfCancellationRequested();
        Waiter waiter;
        lock (_gate)
        {
            if (_stopping) { _rejected++; return ValueTask.FromResult(new CommunicationIoAcquisition(CommunicationIoAdmission.Stopping, null)); }
            if (CanGrant(kind)) return ValueTask.FromResult(Grant(kind));
            if (_waiters.Count == _options.MaximumWaiters)
            { _rejected++; return ValueTask.FromResult(new CommunicationIoAcquisition(CommunicationIoAdmission.WaitQueueFull, null)); }
            waiter = new(kind, cancellationToken); waiter.Node = _waiters.AddLast(waiter);
        }
        return AwaitWaiterAsync(waiter);
    }

    private async ValueTask<CommunicationIoAcquisition> AwaitWaiterAsync(Waiter waiter)
    {
        // Never run caller/driver code under the budget lock. Grant can win a cancellation race;
        // in that case the caller owns the real lease and must return it, even if it skips IO.
        var registration = waiter.Token.UnsafeRegister(_ => Cancel(waiter), null);
        try { return await waiter.Signal.Task.ConfigureAwait(false); }
        finally { await registration.DisposeAsync().ConfigureAwait(false); }
    }

    private void Cancel(Waiter waiter)
    {
        lock (_gate)
        {
            if (waiter.Node is null) return;
            _waiters.Remove(waiter.Node); waiter.Node = null;
            waiter.Signal.TrySetCanceled(waiter.Token);
        }
    }

    private bool CanGrant(CommunicationIoKind kind) => _active < _options.MaximumConcurrent &&
        (kind != CommunicationIoKind.SynchronousFallback || _sync < _options.MaximumSynchronous);

    private CommunicationIoAcquisition Grant(CommunicationIoKind kind)
    {
        _active++; if (kind == CommunicationIoKind.SynchronousFallback) _sync++;
        _peak = Math.Max(_peak, _active); _peakSync = Math.Max(_peakSync, _sync);
        return new(CommunicationIoAdmission.Granted, new(this, kind));
    }

    internal void Release(CommunicationIoKind kind)
    {
        lock (_gate)
        {
            _active--; if (kind == CommunicationIoKind.SynchronousFallback) _sync--;
            if (!_stopping)
            {
                var node = _waiters.First;
                while (node is not null)
                {
                    var next = node.Next; var waiter = node.Value;
                    if (CanGrant(waiter.Kind))
                    { _waiters.Remove(node); waiter.Node = null; waiter.Signal.TrySetResult(Grant(waiter.Kind)); }
                    node = next;
                }
            }
            if (_stopping && _active == 0) _drained.TrySetResult();
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            _stopping = true;
            foreach (var waiter in _waiters)
            { waiter.Node = null; _rejected++; waiter.Signal.TrySetResult(new(CommunicationIoAdmission.Stopping, null)); }
            _waiters.Clear();
            if (_active == 0) _drained.TrySetResult();
        }
        return _drained.Task.WaitAsync(cancellationToken);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(StopAsync());

    private sealed class Waiter(CommunicationIoKind kind, CancellationToken token)
    {
        /// <summary>
        /// 供 Waiter 处理并发读写配额时使用的 Kind，按 CommunicationIoKind 契约传递。
        /// <para>Carries kind as CommunicationIoKind for concurrent I/O budgets in Waiter.</para>
        /// </summary>
        public CommunicationIoKind Kind { get; } = kind;
        /// <summary>
        /// 向本次操作传播取消请求，不能替代资源释放确认。
        /// <para>Propagates cancellation for the operation without certifying resource release.</para>
        /// </summary>
        public CancellationToken Token { get; } = token;
        /// <summary>
        /// 供等待方观察 Waiter 的 Signal 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Signal milestone in Waiter without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource<CommunicationIoAcquisition> Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 供 Waiter 处理并发读写配额时使用的 Node，按 LinkedListNode&lt;Waiter&gt;? 契约传递。
        /// <para>Carries node as LinkedListNode&lt;Waiter&gt;? for concurrent I/O budgets in Waiter.</para>
        /// </summary>
        public LinkedListNode<Waiter>? Node;
    }
}
