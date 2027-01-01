// ============================================================================
// 文件名称 / File Name   : CommunicationCommandQueue.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 按设备共用跨代去重记录 / Share operation history across device sessions
//                          2026-12-28 Codex 分页保留完整操作编号 / Keep complete operation IDs in pages
//                          2027-01-01 Codex 在执行器接手前复核权限 / Recheck permission before invoking the executor
// 功能说明 / Description : 处理 CommunicationCommandQueue 中的命令执行与状态回报。
//                          Handles command execution and status in CommunicationCommandQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandQueue in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 单会话命令队列在 Start 后使用一个后台执行循环。调用方须保持执行器、作用域和连接有效，直到停机完成。
/// 宿主可随命令附加执行前授权复核，直接调用队列时由调用方负责授权。
/// <para>Start runs one worker per session. Keep the executor, scope and connection alive until shutdown completes.
/// The supervisor can attach an execution check. Standalone callers are responsible for authorization.</para>
/// </summary>
public sealed class CommunicationCommandQueue : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationWriteExecutor _executor;
    private readonly CommunicationIoBudget _budget;
    private readonly CommunicationCommandQueueOptions _options;
    private readonly CommunicationIoKind _kind;
    private readonly CommunicationCommandCapacity? _capacity;
    private readonly SemaphoreSlim? _serial;
    private readonly Queue<Entry> _pending = [];
    private readonly OperationIdIndex _remembered;
    // Only wake notifications may coalesce; actual commands live in the bounded queue above.
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? _worker;
    private Entry? _active;
    private bool _stopping;
    private int _outstanding;
    private long _bytes, _accepted, _rejected, _completed;

    /// <summary>
    /// 为 CommunicationCommandQueue 绑定本次使用的依赖与初始条件（session, executor, budget, options）。
    /// <para>Initializes CommunicationCommandQueue with the supplied session, executor, budget, options context.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="executor">传给 CommunicationCommandQueue 的 ICommunicationWriteExecutor 输入。 / ICommunicationWriteExecutor input to CommunicationCommandQueue.</param>
    /// <param name="budget">本次调用的 budget 输入，按 CommunicationIoBudget 约定处理。 / CommunicationIoBudget input for budget in this operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="kind">本次调用的 kind 输入，按 CommunicationIoKind 约定处理。 / CommunicationIoKind input for kind in this operation.</param>
    public CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options, CommunicationIoKind kind)
        : this(session, executor, budget, options, kind, null) { }

    /// <summary>
    /// 为 CommunicationCommandQueue 绑定本次使用的依赖与初始条件（session, executor, budget, options）。
    /// <para>Initializes CommunicationCommandQueue with the supplied session, executor, budget, options context.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="executor">传给 CommunicationCommandQueue 的 ICommunicationWriteExecutor 输入。 / ICommunicationWriteExecutor input to CommunicationCommandQueue.</param>
    /// <param name="budget">本次调用的 budget 输入，按 CommunicationIoBudget 约定处理。 / CommunicationIoBudget input for budget in this operation.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="kind">本次调用的 kind 输入，按 CommunicationIoKind 约定处理。省略时为 <c>CommunicationIoKind.Asynchronous</c>。 / CommunicationIoKind input for kind in this operation. Defaults to <c>CommunicationIoKind.Asynchronous</c>.</param>
    /// <param name="capacity">本次调用的 capacity 输入，按 CommunicationCommandCapacity? 约定处理。省略时为 <c>null</c>。 / CommunicationCommandCapacity? input for capacity in this operation. Defaults to <c>null</c>.</param>
    public CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options = null, CommunicationIoKind kind = CommunicationIoKind.Asynchronous, CommunicationCommandCapacity? capacity = null)
        : this(session, executor, budget, options, kind, capacity, null) { }

    internal CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options, CommunicationIoKind kind,
        CommunicationCommandCapacity? capacity, SemaphoreSlim? serial, OperationIdIndex? deviceHistory = null)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(executor); ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        _session = session; _executor = executor; _budget = budget; _options = options ?? new(); _kind = kind;
        _capacity = capacity;
        _serial = serial;
        // [AI-Note] 独立队列自行去重。受管队列直接登记到设备历史，不再复制每个操作标识。
        // [AI-Note] Standalone queues own their history. Managed queues record each ID once in the device set.
        _remembered = deviceHistory ?? new();
    }

    /// <summary>
    /// 供所有者观察最终结果，不能用任务已创建来推断成功。
    /// <para>Lets the owner observe the final outcome independently of task creation.</para>
    /// </summary>
    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    // [AI-Note] 本代接纳数受历史容量限制且不淘汰。快照只报告本代，跨代总数由监管器提供。
    // [AI-Note] Accepted IDs are bounded and never evicted. Report this generation here and device totals in the supervisor.
    /// <summary>
    /// 在队列锁内读取本次连接的写命令计数。重连后计数从零开始。
    /// <para>Read command counters under the queue lock. Each new connection starts at zero.</para>
    /// </summary>
    /// <returns>当前队列的用量和处理结果。 / Current queue usage and outcomes.</returns>
    public CommunicationCommandQueueSnapshot GetSnapshot()
    { lock (_gate) return new(_worker is not null, _stopping, _outstanding, _bytes, _pending.Count, _active is not null, checked((int)_accepted), _accepted, _rejected, _completed); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationCommandQueue 处理 Start 时使用 Run，结果受本次调用上下文约束。
    /// <para>Uses Run in the CommunicationCommandQueue path for start.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_stopping</c>。 / Rejected when a guard holds, including <c>_stopping</c>.</exception>
    public void Start()
    {
        lock (_gate)
        {
            if (_stopping) throw new InvalidOperationException("A stopped command queue cannot restart.");
            _worker ??= Task.Run(RunAsync);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>供调用方继续处理的 CommunicationCommandSubmission 结果。 / CommunicationCommandSubmission result for the caller of try enqueue.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
        => TryEnqueue(request, null, cancellationToken);

    internal CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request,
        Func<CancellationToken, Task<bool>>? authorizeExecutionAsync, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        CommunicationCommandAdmission admission;
        lock (_gate)
        {
            admission = _stopping ? CommunicationCommandAdmission.Stopping :
                request.Session != _session ? CommunicationCommandAdmission.WrongSession :
                cancellationToken.IsCancellationRequested ? CommunicationCommandAdmission.Cancelled :
                _remembered.Contains(request.OperationId) ? CommunicationCommandAdmission.DuplicateOperation :
                _remembered.Count >= _options.MaximumRememberedOperations ? CommunicationCommandAdmission.DeduplicationCapacityReached :
                _outstanding == _options.MaximumOutstanding || request.PayloadSizeBytes > _options.MaximumOutstandingBytes - _bytes ? CommunicationCommandAdmission.QueueFull :
                CommunicationCommandAdmission.Accepted;
            if (admission == CommunicationCommandAdmission.Accepted)
            {
                // [AI-Note] 先准备存储，再申请 Host 容量。只有成功接纳的请求才占用去重名额。
                // [AI-Note] Reserve storage before Host capacity. Only admitted requests consume history slots.
                _pending.EnsureCapacity(_pending.Count + 1);
                _remembered.ReserveNext(_options.MaximumRememberedOperations);
                var reservation = _capacity?.TryReserve(request.PayloadSizeBytes);
                if (reservation is not null && reservation.Admission != CommunicationCommandCapacityAdmission.Granted)
                { _rejected++; return Reject(request, CommunicationCommandAdmission.HostCapacityFull); }
                CommunicationCommandTicket ticket; Entry entry;
                try { ticket = new(request); entry = new(ticket, cancellationToken, reservation?.Lease, authorizeExecutionAsync); }
                catch { reservation?.Lease?.Dispose(); throw; }
                _remembered.Commit(request.OperationId); _outstanding++; _bytes += request.PayloadSizeBytes; _accepted++;
                _pending.Enqueue(entry);
                _wake.Writer.TryWrite(true); return new(admission, ticket);
            }
            _rejected++;
        }
        return Reject(request, admission);
    }

    internal static CommunicationCommandSubmission Reject(CommunicationWriteRequest request, CommunicationCommandAdmission admission)
        => Reject(new CommunicationCommandTicket(request), admission);

    private static CommunicationCommandSubmission Reject(CommunicationCommandTicket ticket, CommunicationCommandAdmission admission)
    {
        var reason = admission switch
        {
            CommunicationCommandAdmission.Stopping => CommunicationWriteFailure.Stopping,
            CommunicationCommandAdmission.WrongSession => CommunicationWriteFailure.WrongSession,
            CommunicationCommandAdmission.Cancelled => CommunicationWriteFailure.Cancelled,
            CommunicationCommandAdmission.DuplicateOperation => CommunicationWriteFailure.DuplicateOperation,
            CommunicationCommandAdmission.DeduplicationCapacityReached => CommunicationWriteFailure.DeduplicationCapacityReached,
            CommunicationCommandAdmission.WritesDisabled => CommunicationWriteFailure.PermissionDenied,
            CommunicationCommandAdmission.NotReady => CommunicationWriteFailure.NotReady,
            CommunicationCommandAdmission.NotSupported => CommunicationWriteFailure.UnsupportedOperation,
            _ => CommunicationWriteFailure.QueueFull
        };
        ticket.Attempt.RejectUnsent(reason); ticket.Complete(ticket.Result(CommunicationCommandFailure.AdmissionRejected));
        return new(admission, ticket);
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
        Entry[] entries;
        lock (_gate)
        {
            _stopping = true;
            entries = _active is null ? _pending.ToArray() : [.. _pending, _active];
            _worker ??= Task.Run(RunAsync); _wake.Writer.TryWrite(true);
        }
        foreach (var entry in entries) entry.Cancel(CommunicationWriteFailure.Stopping);
        return Completion.WaitAsync(cancellationToken);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(StopAsync());

    private async Task RunAsync()
    {
        while (true)
        {
            Entry? entry; bool stopping;
            lock (_gate)
            {
                entry = _pending.TryDequeue(out var next) ? next : null; _active = entry; stopping = _stopping;
                if (entry is null && stopping) { _completion.TrySetResult(); return; }
            }
            if (entry is null) { await _wake.Reader.ReadAsync().ConfigureAwait(false); continue; }
            if (stopping) entry.Cancel(CommunicationWriteFailure.Stopping);
            var result = await ExecuteAsync(entry).ConfigureAwait(false);
            lock (_gate)
            {
                _active = null; _outstanding--; _bytes -= entry.Ticket.Attempt.Request.PayloadSizeBytes; _completed++;
                entry.CapacityLease?.Dispose();
            }
            entry.Ticket.Complete(result);
        }
    }

    private async Task<CommunicationCommandResult> ExecuteAsync(Entry entry)
    {
        var failure = CommunicationCommandFailure.None;
        CommunicationIoLease? lease = null;
        var ownsSerial = false;
        try
        {
            if (entry.Reason == CommunicationWriteFailure.None)
            {
                if (_serial is not null)
                { await _serial.WaitAsync(entry.Token).ConfigureAwait(false); ownsSerial = true; }
                var admission = await _budget.AcquireAsync(_kind, entry.Token).ConfigureAwait(false);
                lease = admission.Lease;
                if (admission.Admission != CommunicationIoAdmission.Granted)
                {
                    failure = CommunicationCommandFailure.BudgetUnavailable;
                    SettleRemaining(entry.Ticket.Attempt, admission.Admission == CommunicationIoAdmission.Stopping ? CommunicationWriteFailure.Stopping : CommunicationWriteFailure.QueueFull);
                }
                else if (entry.Reason == CommunicationWriteFailure.None)
                {
                    // [AI-Note] 权限可能在排队或等待配额时被撤销。等待回调真正结束后再检查取消状态，迟到的放行结果不能触发写入。
                    // [AI-Note] Permission can change in either queue. Wait for the actual check to finish and ignore late approval after cancellation.
                    bool allowed = await entry.IsAuthorizedAsync().ConfigureAwait(false);
                    if (entry.Reason == CommunicationWriteFailure.None)
                    {
                        if (allowed)
                            await _executor.ExecuteAsync(entry.Ticket.Attempt, entry.Token).ConfigureAwait(false);
                        else
                        {
                            failure = CommunicationCommandFailure.AdmissionRejected;
                            entry.Ticket.Attempt.RejectUnsent(CommunicationWriteFailure.PermissionDenied);
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException) when (entry.Reason != CommunicationWriteFailure.None) { }
        catch { failure = CommunicationCommandFailure.ExecutorFailed; }
        // Caller cancellation is forwarded with CancelAsync, never inline into SDK callbacks on UI.
        // Keep the permit until both the original executor and its cancellation callbacks return.
        try
        {
            await entry.CloseAsync().ConfigureAwait(false);
            if (entry.CallbackFailed) failure = CommunicationCommandFailure.CancellationCallbackFailed;
            else if (entry.Reason == CommunicationWriteFailure.Stopping) failure = CommunicationCommandFailure.Stopping;
            else if (entry.Reason != CommunicationWriteFailure.None) failure = CommunicationCommandFailure.Cancelled;
            var remaining = entry.Ticket.Attempt.GetSnapshot().Values.Any(p => p.Stage is CommunicationWriteStage.PendingSend or CommunicationWriteStage.Sent);
            if (remaining && failure == CommunicationCommandFailure.None) failure = CommunicationCommandFailure.IncompleteEvidence;
            if (remaining) SettleRemaining(entry.Ticket.Attempt, entry.Reason == CommunicationWriteFailure.None ? CommunicationWriteFailure.TransportFailure : entry.Reason);
            return entry.Ticket.Result(failure);
        }
        finally { lease?.Dispose(); if (ownsSerial) _serial!.Release(); }
    }

    private static void SettleRemaining(CommunicationWriteAttempt attempt, CommunicationWriteFailure reason)
    {
        attempt.RejectUnsent(reason);
        foreach (var point in attempt.GetSnapshot())
            if (point.Value.Stage == CommunicationWriteStage.Sent) attempt.TryMarkIndeterminate(attempt.Request.Session, point.Key, reason);
    }

    private sealed class Entry
    {
        private readonly object _gate = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly CancellationTokenRegistration _caller;
        private readonly Lazy<Task> _cancel;
        private readonly Func<CancellationToken, Task<bool>>? _authorizeExecutionAsync;
        private CommunicationWriteFailure _reason;
        private bool _closed;
        /// <summary>
        /// 绑定排队期间的取消、容量和授权复核。授权委托只随本条命令保留，不写入去重记录。
        /// <para>Bind cancellation, capacity and authorization to this queued command. The operation history retains no delegates.</para>
        /// </summary>
        /// <param name="ticket">用于初始化 Ticket 的 CommunicationCommandTicket 值。 / CommunicationCommandTicket value used to initialize Ticket.</param>
        /// <param name="caller">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="capacityLease">用于初始化 CapacityLease 的 CommunicationCommandCapacityLease? 值。 / CommunicationCommandCapacityLease? value used to initialize CapacityLease.</param>
        /// <param name="authorizeExecutionAsync">宿主传入的执行前复核。直接调用队列时为空。 / Optional supervisor check, absent for standalone submissions.</param>
        public Entry(CommunicationCommandTicket ticket, CancellationToken caller, CommunicationCommandCapacityLease? capacityLease,
            Func<CancellationToken, Task<bool>>? authorizeExecutionAsync)
        {
            Ticket = ticket; CapacityLease = capacityLease;
            _authorizeExecutionAsync = authorizeExecutionAsync;
            _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
            _caller = caller.UnsafeRegister(_ => Cancel(CommunicationWriteFailure.Cancelled), null);
        }

        internal async Task<bool> IsAuthorizedAsync()
        {
            if (_authorizeExecutionAsync is null) return true;
            // [AI-Note] 策略异常不能放行，也不能把错误细节带进写入结果。队列另行保留取消和停机原因。
            // [AI-Note] Deny on policy failure without exposing its details. Queue cancellation and shutdown keep their own reasons.
            try { return await _authorizeExecutionAsync(Token).ConfigureAwait(false); }
            catch { return false; }
        }

        /// <summary>
        /// 用于读取操作的最终结果，接纳状态和执行结果应分开检查。
        /// <para>Handle for observing the final outcome separately from the admission decision.</para>
        /// </summary>
        public CommunicationCommandTicket Ticket { get; }
        /// <summary>
        /// 用于 Entry 的 Capacity Lease 边界判断，应在分配或执行前核对。
        /// <para>Bounds capacity lease in Entry. Check it before allocating or starting work.</para>
        /// </summary>
        public CommunicationCommandCapacityLease? CapacityLease { get; }
        /// <summary>
        /// 向本次操作传播取消请求，不能替代资源释放确认。
        /// <para>Propagates cancellation for the operation without certifying resource release.</para>
        /// </summary>
        public CancellationToken Token => _cancellation.Token;
        /// <summary>
        /// 供 Entry 处理命令执行与状态回报时使用的 Reason，按 CommunicationWriteFailure 契约传递。
        /// <para>Carries reason as CommunicationWriteFailure for command execution and status in Entry.</para>
        /// </summary>
        public CommunicationWriteFailure Reason { get { lock (_gate) return _reason; } }
        /// <summary>
        /// 供 Entry 在处理 Callback Failed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for callback failed in Entry. Re-evaluate after a state change.</para>
        /// </summary>
        public bool CallbackFailed { get; private set; }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Entry 处理 Cancel 时使用 SettleRemaining，结果受本次调用上下文约束。
        /// <para>Uses SettleRemaining in the Entry path for cancel.</para>
        /// </summary>
        /// <param name="reason">解释拒绝或中止的原因。 / Reason for rejection or interruption.</param>
        public void Cancel(CommunicationWriteFailure reason)
        {
            lock (_gate)
            {
                if (_closed || _reason != CommunicationWriteFailure.None) return;
                _reason = reason; SettleRemaining(Ticket.Attempt, reason); _ = _cancel.Value;
            }
        }
        private async Task CancelAsync()
        { try { await _cancellation.CancelAsync().ConfigureAwait(false); } catch { CallbackFailed = true; } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 结束当前通道的使用，保留关闭结果供所有者核对。
        /// <para>Closes the active channel and leaves completion observable by its owner.</para>
        /// </summary>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task CloseAsync()
        {
            await _caller.DisposeAsync().ConfigureAwait(false);
            Task? cancel;
            lock (_gate) { _closed = true; cancel = _cancel.IsValueCreated ? _cancel.Value : null; }
            if (cancel is not null) await cancel.ConfigureAwait(false);
            _cancellation.Dispose();
        }
    }
}
