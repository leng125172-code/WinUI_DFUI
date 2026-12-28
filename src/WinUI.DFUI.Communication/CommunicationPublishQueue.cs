// ============================================================================
// 文件名称 / File Name   : CommunicationPublishQueue.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 按设备共用跨代去重记录 / Share operation history across device sessions
//                          2026-12-28 Codex 分页保留完整操作编号 / Keep complete operation IDs in pages
// 功能说明 / Description : 处理 CommunicationPublishQueue 中的消息发布与应答。
//                          Handles publication and acknowledgement in CommunicationPublishQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishQueue in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPublishQueue 中的消息发布与应答。
/// <para>Explicit one-session bounded message-publish queue. Start creates one worker. A caller retains the publisher and transport until Stop completes: a cancelled or indeterminate send never releases its IO lease before the original PublishAsync and cancellation callbacks return. Protocol acknowledgement is separate from downstream delivery or business processing.</para>
/// </summary>
public sealed class CommunicationPublishQueue : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationMessagePublisher _publisher;
    private readonly CommunicationIoBudget _budget;
    private readonly CommunicationPublishQueueOptions _options;
    private readonly CommunicationIoKind _kind;
    private readonly SemaphoreSlim? _serial;
    private readonly Queue<Entry> _pending = [];
    private readonly OperationIdIndex _remembered;
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? _worker;
    private Entry? _active;
    private bool _stopping;
    private int _outstanding;
    private long _bytes, _accepted, _rejected, _completed, _callbackFailures;

    /// <summary>
    /// 为 CommunicationPublishQueue 绑定本次使用的依赖与初始条件（session, publisher, budget, options）。
    /// <para>Initializes CommunicationPublishQueue with the supplied session, publisher, budget, options context.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="publisher">传给 CommunicationPublishQueue 的 ICommunicationMessagePublisher 输入。 / ICommunicationMessagePublisher input to CommunicationPublishQueue.</param>
    /// <param name="budget">本次调用的 budget 输入，按 CommunicationIoBudget 约定处理。 / CommunicationIoBudget input for budget in this operation.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="kind">本次调用的 kind 输入，按 CommunicationIoKind 约定处理。省略时为 <c>CommunicationIoKind.Asynchronous</c>。 / CommunicationIoKind input for kind in this operation. Defaults to <c>CommunicationIoKind.Asynchronous</c>.</param>
    public CommunicationPublishQueue(CommunicationSessionId session, ICommunicationMessagePublisher publisher,
        CommunicationIoBudget budget, CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind kind = CommunicationIoKind.Asynchronous)
        : this(session, publisher, budget, options, kind, null) { }

    internal CommunicationPublishQueue(CommunicationSessionId session, ICommunicationMessagePublisher publisher,
        CommunicationIoBudget budget, CommunicationPublishQueueOptions? options,
        CommunicationIoKind kind, SemaphoreSlim? serial, OperationIdIndex? deviceHistory = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        _session = session; _publisher = publisher; _budget = budget;
        _options = options ?? new(); _kind = kind; _serial = serial;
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
    /// 在队列锁内读取本次连接的消息发布计数。重连后计数从零开始。
    /// <para>Read publish counters under the queue lock. Each new connection starts at zero.</para>
    /// </summary>
    /// <returns>当前队列的用量和处理结果。 / Current queue usage and outcomes.</returns>
    public CommunicationPublishQueueSnapshot GetSnapshot()
    { lock (_gate) return new(_worker is not null, _stopping, _outstanding, _bytes,
        _pending.Count, _active is not null, checked((int)_accepted), _accepted, _rejected, _completed, _callbackFailures); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationPublishQueue 处理 Start 时使用 Run，结果受本次调用上下文约束。
    /// <para>Uses Run in the CommunicationPublishQueue path for start.</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_stopping</c>。 / Rejected when a guard holds, including <c>_stopping</c>.</exception>
    public void Start()
    {
        lock (_gate)
        {
            if (_stopping) throw new InvalidOperationException("A stopped publisher cannot restart.");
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
    /// <returns>供调用方继续处理的 CommunicationPublishSubmission 结果。 / CommunicationPublishSubmission result for the caller of try enqueue.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationPublishSubmission TryEnqueue(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            var admission = _stopping ? CommunicationPublishAdmission.Stopping :
                request.Session != _session ? CommunicationPublishAdmission.WrongSession :
                cancellationToken.IsCancellationRequested ? CommunicationPublishAdmission.Cancelled :
                _remembered.Contains(request.OperationId) ? CommunicationPublishAdmission.DuplicateOperation :
                _remembered.Count >= _options.MaximumRememberedOperations ? CommunicationPublishAdmission.DeduplicationCapacityReached :
                _outstanding == _options.MaximumOutstanding || request.PayloadSizeBytes > _options.MaximumOutstandingBytes - _bytes
                    ? CommunicationPublishAdmission.QueueFull : CommunicationPublishAdmission.Accepted;
            if (admission != CommunicationPublishAdmission.Accepted)
            { _rejected++; return Reject(request, admission); }
            _pending.EnsureCapacity(_pending.Count + 1);
            _remembered.ReserveNext(_options.MaximumRememberedOperations);
            var ticket = new CommunicationPublishTicket(request);
            var entry = new Entry(ticket, cancellationToken);
            _remembered.Commit(request.OperationId);
            _outstanding++; _bytes += request.PayloadSizeBytes; _accepted++;
            _pending.Enqueue(entry); _wake.Writer.TryWrite(true);
            return new(admission, ticket);
        }
    }

    internal static CommunicationPublishSubmission Reject(CommunicationPublishRequest request,
        CommunicationPublishAdmission admission)
    {
        var ticket = new CommunicationPublishTicket(request);
        ticket.Attempt.TryRejectBeforeSend(admission switch
        {
            CommunicationPublishAdmission.Stopping => CommunicationPublishFailure.Stopping,
            CommunicationPublishAdmission.PublishingDisabled => CommunicationPublishFailure.PermissionDenied,
            CommunicationPublishAdmission.NotReady => CommunicationPublishFailure.NotReady,
            CommunicationPublishAdmission.NotSupported => CommunicationPublishFailure.UnsupportedOperation,
            CommunicationPublishAdmission.WrongSession => CommunicationPublishFailure.WrongSession,
            CommunicationPublishAdmission.DuplicateOperation => CommunicationPublishFailure.DuplicateOperation,
            CommunicationPublishAdmission.DeduplicationCapacityReached => CommunicationPublishFailure.DeduplicationCapacityReached,
            CommunicationPublishAdmission.Cancelled => CommunicationPublishFailure.Cancelled,
            _ => CommunicationPublishFailure.QueueFull
        });
        ticket.Complete();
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
            _worker ??= Task.Run(RunAsync);
            _wake.Writer.TryWrite(true);
        }
        foreach (var entry in entries) entry.Cancel(CommunicationPublishFailure.Stopping);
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
                entry = _pending.TryDequeue(out var next) ? next : null;
                _active = entry; stopping = _stopping;
                if (entry is null && stopping) { _completion.TrySetResult(); return; }
            }
            if (entry is null) { await _wake.Reader.ReadAsync().ConfigureAwait(false); continue; }
            if (stopping) entry.Cancel(CommunicationPublishFailure.Stopping);
            await ExecuteAsync(entry).ConfigureAwait(false);
            lock (_gate)
            {
                _active = null; _outstanding--; _bytes -= entry.Ticket.Attempt.Request.PayloadSizeBytes;
                _completed++;
                if (entry.CallbackFailed) _callbackFailures++;
            }
            entry.Ticket.Complete();
        }
    }

    private async Task ExecuteAsync(Entry entry)
    {
        CommunicationIoLease? lease = null;
        var ownsSerial = false;
        try
        {
            if (entry.Reason == CommunicationPublishFailure.None)
            {
                if (_serial is not null)
                { await _serial.WaitAsync(entry.Token).ConfigureAwait(false); ownsSerial = true; }
                var acquisition = await _budget.AcquireAsync(_kind, entry.Token).ConfigureAwait(false);
                lease = acquisition.Lease;
                if (acquisition.Admission != CommunicationIoAdmission.Granted)
                    entry.Ticket.Attempt.TryRejectBeforeSend(acquisition.Admission == CommunicationIoAdmission.Stopping
                        ? CommunicationPublishFailure.Stopping : CommunicationPublishFailure.BudgetUnavailable);
                else if (entry.Reason == CommunicationPublishFailure.None && entry.Ticket.Attempt.TryBeginSend(_session))
                    await _publisher.PublishAsync(entry.Ticket.Attempt, entry.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (entry.Reason != CommunicationPublishFailure.None) { }
        catch { Settle(entry.Ticket.Attempt, CommunicationPublishFailure.TransportFailure); }
        finally
        {
            try
            {
                await entry.CloseAsync().ConfigureAwait(false);
                if (entry.CallbackFailed) Settle(entry.Ticket.Attempt, CommunicationPublishFailure.CancellationCallbackFailed);
                else if (entry.Ticket.Attempt.GetSnapshot().Stage == CommunicationPublishStage.Sent)
                    Settle(entry.Ticket.Attempt, CommunicationPublishFailure.IncompleteEvidence);
            }
            finally { lease?.Dispose(); if (ownsSerial) _serial!.Release(); }
        }
    }

    private void Settle(CommunicationPublishAttempt attempt, CommunicationPublishFailure reason)
    {
        attempt.TryRejectBeforeSend(reason);
        attempt.TryMarkIndeterminate(_session, reason);
    }

    private sealed class Entry
    {
        private readonly object _gate = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly CancellationTokenRegistration _caller;
        private readonly Lazy<Task> _cancel;
        private CommunicationPublishFailure _reason;
        private bool _closed;

        /// <summary>
        /// 为 Entry 绑定本次使用的依赖与初始条件（ticket, caller）。
        /// <para>Initializes Entry with the supplied ticket, caller context.</para>
        /// </summary>
        /// <param name="ticket">用于初始化 Ticket 的 CommunicationPublishTicket 值。 / CommunicationPublishTicket value used to initialize Ticket.</param>
        /// <param name="caller">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        public Entry(CommunicationPublishTicket ticket, CancellationToken caller)
        {
            Ticket = ticket;
            _cancel = new(() => Task.Run(CancelAsync), LazyThreadSafetyMode.ExecutionAndPublication);
            _caller = caller.UnsafeRegister(_ => Cancel(CommunicationPublishFailure.Cancelled), null);
        }
        /// <summary>
        /// 用于读取操作的最终结果，接纳状态和执行结果应分开检查。
        /// <para>Handle for observing the final outcome separately from the admission decision.</para>
        /// </summary>
        public CommunicationPublishTicket Ticket { get; }
        /// <summary>
        /// 向本次操作传播取消请求，不能替代资源释放确认。
        /// <para>Propagates cancellation for the operation without certifying resource release.</para>
        /// </summary>
        public CancellationToken Token => _cancellation.Token;
        /// <summary>
        /// 供 Entry 处理消息发布与应答时使用的 Reason，按 CommunicationPublishFailure 契约传递。
        /// <para>Carries reason as CommunicationPublishFailure for publication and acknowledgement in Entry.</para>
        /// </summary>
        public CommunicationPublishFailure Reason { get { lock (_gate) return _reason; } }
        /// <summary>
        /// 供 Entry 在处理 Callback Failed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for callback failed in Entry. Re-evaluate after a state change.</para>
        /// </summary>
        public bool CallbackFailed { get; private set; }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// Entry 处理 Cancel 时使用 TryRejectBeforeSend，结果受本次调用上下文约束。
        /// <para>Uses TryRejectBeforeSend in the Entry path for cancel.</para>
        /// </summary>
        /// <param name="reason">解释拒绝或中止的原因。 / Reason for rejection or interruption.</param>
        public void Cancel(CommunicationPublishFailure reason)
        {
            lock (_gate)
            {
                if (_closed || _reason != CommunicationPublishFailure.None) return;
                _reason = reason;
                Ticket.Attempt.TryRejectBeforeSend(reason);
                Ticket.Attempt.TryMarkIndeterminate(Ticket.Attempt.Request.Session, reason);
                _ = _cancel.Value;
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
