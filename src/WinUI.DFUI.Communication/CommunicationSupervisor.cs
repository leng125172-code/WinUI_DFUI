// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisor.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 接入按需只读查询 / Integrate on-demand read-only queries
//                          2026-12-27 Codex 按设备共用跨代去重记录 / Share operation history across device sessions
//                          2027-01-01 Codex 同周期设备按标识错峰 / Stagger equal-period polls by device ID
//                          2027-01-01 Codex 增加执行前授权复核 / Recheck permission before dispatch
// 功能说明 / Description : 按设备限制并发启动数，协调会话重连和停机，必需设备掉线时暂停接纳新操作。
//                          Bounds concurrent starts and coordinates reconnects and shutdown. Required devices must be online for new work.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分首次就绪、后台退出和资源释放三个完成条件。
//                          Track initial readiness, worker termination and resource release separately.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 按设备限制并发启动数，协调会话重连和停机，必需设备掉线时暂停接纳新操作。
/// <para>Bounds concurrent starts and coordinates reconnects and shutdown. Required devices must be online for new work.</para>
/// </summary>
public sealed class CommunicationSupervisor : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CommunicationResourceLeases _leases;
    private readonly TimeProvider _clock;
    private readonly ILoggerFactory _loggers;
    private readonly IReadOnlyDictionary<string, CommunicationSessionRegistration> _registrations;
    private readonly Entry[] _entries;
    private readonly IReadOnlyDictionary<string, Entry> _devices;
    private readonly CommunicationIoBudget _ioBudget;
    private readonly CommunicationCommandCapacity _commandCapacity;
    private readonly CommunicationSampleHub _sampleHub;
    private readonly CommunicationReconnectPolicy _reconnect;
    private readonly SemaphoreSlim _startSlots;
    // Wake notifications only; device state lives under _gate, never in a lossy channel.
    private readonly Channel<bool> _changed = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _stop = Signal();
    private readonly TaskCompletionSource _ready = Signal();
    private readonly TaskCompletionSource _completion = Signal();
    private readonly TaskCompletionSource _released = Signal();
    private readonly List<CommunicationSupervisorFailure> _failures = [];
    private readonly Lazy<Task> _cancel;
    private readonly Lazy<Task> _dispose;
    private Task? _worker;
    private CancellationTokenRegistration _startupCancellation;
    private CommunicationSupervisorState _state;
    private bool _started, _disposing;
    private int _activeStarts, _peakStarts;

    internal CommunicationSupervisor(CommunicationConfiguration configuration, IServiceScopeFactory scopeFactory,
        CommunicationResourceLeases leases, TimeProvider clock, ILoggerFactory loggers,
        IEnumerable<CommunicationSessionRegistration> registrations, CommunicationIoBudget ioBudget,
        CommunicationCommandCapacity commandCapacity, CommunicationSampleHub sampleHub)
    {
        _configuration = configuration; _scopeFactory = scopeFactory; _leases = leases; _clock = clock; _loggers = loggers;
        _registrations = registrations.ToDictionary(r => r.Capability.Id, StringComparer.Ordinal);
        _entries = configuration.Devices.Values.Select(d => new Entry(d, new(d.DeviceId, 1, Guid.NewGuid()),
            configuration.DevicePolicies.TryGetValue(d.DeviceId, out var policy) ? policy.Requirement : CommunicationDeviceRequirement.Required)).ToArray();
        _devices = _entries.ToDictionary(e => e.Definition.DeviceId, StringComparer.Ordinal); _ioBudget = ioBudget;
        _commandCapacity = commandCapacity;
        _sampleHub = sampleHub;
        _reconnect = new(configuration.Reconnect);
        _startSlots = new(configuration.MaximumConcurrentStarts, configuration.MaximumConcurrentStarts);
        _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        Observe(_ready.Task); Observe(_completion.Task); Observe(_released.Task);
    }

    /// <summary>
    /// 首次达到启动条件时完成，禁用连接时也会完成。后续是否在线需查当前快照。
    /// <para>Completes at initial readiness or when connections are disabled. Check a fresh snapshot for subsequent connectivity.</para>
    /// </summary>
    public Task Ready => _ready.Task;
    /// <summary>
    /// 等待后台协调任务结束，资源是否全部释放需另查 ResourcesReleased。
    /// <para>Tracks worker termination. Consult ResourcesReleased separately for cleanup.</para>
    /// </summary>
    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    /// <summary>
    /// 等待资源清理结果，释放失败时任务会报告异常。
    /// <para>Reports cleanup completion and faults if resources could not be released.</para>
    /// </summary>
    public Task ResourcesReleased => _released.Task;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 只为当前在线会话登记轮询订阅，重连后旧会话标识会被拒绝。
    /// <para>Registers polling subscriptions for the live generation only. Stale session identifiers are rejected after reconnect.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>订阅结果，成功时由调用方负责释放订阅。 / Registration outcome. The caller disposes an accepted subscription.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSessionId session, CommunicationSampleSubscriptionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (!_configuration.EnablePolling) return new(CommunicationSampleSubscriptionAdmission.PollingDisabled, null);
            if (!_devices.TryGetValue(session.DeviceId, out var entry) || entry.Identity != session)
                return new(CommunicationSampleSubscriptionAdmission.WrongSession, null);
            if (!_configuration.Polling.ContainsKey(session.DeviceId)) return new(CommunicationSampleSubscriptionAdmission.NotSupported, null);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry)) return new(CommunicationSampleSubscriptionAdmission.NotReady, null);
            return entry.Owner?.TrySubscribe(options) ?? new(CommunicationSampleSubscriptionAdmission.NotReady, null);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 按批读取指定会话的收件箱，禁止从新连接取回旧会话的消息。
    /// <para>Reads a bounded batch from the requested inbox without redirecting stale callers to a new connection.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="maximumMessages">传给 ReadMessagesAsync 的 int 输入。省略时为 <c>128</c>。 / int input to ReadMessagesAsync. Defaults to <c>128</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ReadMessagesAsync 的处理结果。 / Await for the result of read messages.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ReadMessagesAsync 所要求的操作。 / The current state prevents completion of read messages async.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task<CommunicationMessageReadResult> ReadMessagesAsync(CommunicationSessionId session,
        int maximumMessages = 128, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted || !_configuration.EnableMessages ||
                !_devices.TryGetValue(session.DeviceId, out var entry) || entry.Identity != session ||
                !_configuration.Messages.ContainsKey(session.DeviceId) ||
                !_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry) || entry.Owner is null)
                throw new InvalidOperationException("A message receiver is not ready for this session.");
            return entry.Owner.ReadMessagesAsync(maximumMessages, cancellationToken);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 核对设备、连接代次与就绪状态后再提交写入，入队成功仍需等待执行结果。
    /// <para>Checks device, session generation and readiness before submitting a write. Admission does not confirm execution.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>写入接纳状态和可用于观察执行结果的票据。 / Write admission outcome and a ticket for tracking admitted work.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
        => EnqueueCore(request, null, cancellationToken);

    /// <summary>
    /// 复用设备写入队列，在设备串行门和 I/O 配额都可用后、调用驱动前复核本次操作的权限。
    /// <para>Use the device write queue and recheck permission after acquiring serial access and I/O capacity, immediately before calling the driver.</para>
    /// </summary>
    /// <remarks>
    /// 授权回调在后台运行，须自行限制耗时并响应取消。回调持有设备串行门和 I/O 配额，不能反向等待同一队列、配额或宿主停机。
    /// 返回否或抛出异常时各点按未发送拒绝，已接纳的操作编号仍然保留。撤权无法撤销已经交给驱动的写入。
    /// <para>The callback runs on a worker. Bound its duration and honor cancellation. It holds serial access and an I/O permit, so it must not wait on the same queue, budget or Host shutdown.
    /// Denial or failure rejects every point before send and retains the admitted operation ID. Revocation cannot undo a write already handed to the driver.</para>
    /// </remarks>
    /// <param name="request">包含会话代次、操作编号、操作者和点位的写入请求。 / Write request with session generation, operation ID, actor and points.</param>
    /// <param name="authorizeExecutionAsync">按当前权限复核此请求，只有明确允许才可调用驱动。 / Recheck this request against current permissions. Only explicit approval permits dispatch.</param>
    /// <param name="cancellationToken">请求取消排队、授权或执行。已开始的回调结束后票据才完成。 / Cancel queueing, authorization or execution. The ticket waits for an active callback to finish.</param>
    /// <returns>接纳状态和终态票据。入队成功不表示已经取得执行权限。 / Admission and completion ticket. Queue admission does not confer execution permission.</returns>
    /// <exception cref="ArgumentNullException">请求或授权回调为空。 / The request or authorization callback is null.</exception>
    public CommunicationCommandSubmission TryEnqueueAuthorized(CommunicationWriteRequest request,
        Func<CancellationToken, Task<bool>> authorizeExecutionAsync, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(authorizeExecutionAsync);
        return EnqueueCore(request, authorizeExecutionAsync, cancellationToken);
    }

    private CommunicationCommandSubmission EnqueueCore(CommunicationWriteRequest request,
        Func<CancellationToken, Task<bool>>? authorizeExecutionAsync, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.Stopping);
            if (!_configuration.EnableWrites) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WritesDisabled);
            if (!_devices.TryGetValue(request.Session.DeviceId, out var entry) || entry.Identity != request.Session)
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WrongSession);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry)) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            if (entry.History.Contains(request.OperationId))
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.DuplicateOperation);
            if (entry.History.Writes.Count == _configuration.CommandQueue.MaximumRememberedOperations)
                return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.DeduplicationCapacityReached);
            return entry.Owner?.TryEnqueue(request, authorizeExecutionAsync, cancellationToken)
                ?? CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 向当前会话的发布队列提交消息，接纳结果不能代替发送确认。
    /// <para>Offers a message to the current session queue. Admission alone does not confirm delivery.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>发布接纳状态和可用于跟踪发送进度的票据。 / Publish admission outcome and a ticket for tracking admitted messages.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationPublishSubmission TryPublish(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.Stopping);
            if (!_configuration.EnablePublishing)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.PublishingDisabled);
            if (!_devices.TryGetValue(request.Session.DeviceId, out var entry) || entry.Identity != request.Session)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.WrongSession);
            if (!_configuration.Publishers.ContainsKey(request.Session.DeviceId))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotSupported);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
            if (entry.History.Contains(request.OperationId))
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.DuplicateOperation);
            if (entry.History.Publishes.Count == _configuration.Publishers[request.Session.DeviceId].Options.MaximumRememberedOperations)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.DeduplicationCapacityReached);
            return entry.Owner?.TryPublish(request, cancellationToken)
                ?? CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 分别读取宿主和各设备的状态，快照适合诊断，不能用作下一次提交的许可。
    /// <para>Samples host and device state separately for diagnostics. A snapshot cannot authorize a later submission.</para>
    /// </summary>
    /// <returns>本次采集的诊断值，后续操作不会刷新这份结果。 / Diagnostic values captured for this read without subsequent refresh.</returns>
    public CommunicationSupervisorSnapshot GetSnapshot()
    {
        Entry[] entries; CommunicationSupervisorState state; int active, peak;
        CommunicationSupervisorFailure[] failures;
        lock (_gate) { entries = _entries.ToArray(); state = _state; active = _activeStarts; peak = _peakStarts; failures = _failures.ToArray(); }
        var devices = entries.Select(e =>
        {
            CommunicationSessionOwner? owner; CommunicationSessionId identity; bool scope, lease, attempted;
            CommunicationManagedSessionState phase; int retries, operations, publishedOperations; CommunicationReconnectPlan? plan; IReadOnlyList<CommunicationSessionFault> faults;
            lock (_gate)
            {
                owner = e.Owner; identity = e.Identity; scope = e.Scope.HasValue; lease = e.Leases.Count != 0; attempted = e.ScopeDisposalAttempted;
                phase = e.State; retries = e.RetriesUsed; plan = e.LastReconnectPlan; faults = e.LastFaults;
                operations = e.History.Writes.Count;
                publishedOperations = e.History.Publishes.Count;
            }
            return new CommunicationManagedSessionSnapshot(e.Definition.DeviceId, identity, scope, lease, attempted, owner?.GetSnapshot())
            { Commands = owner?.GetCommandSnapshot(), Polling = owner?.GetPollingSnapshot(), Messages = owner?.GetMessageSnapshot(), Publishing = owner?.GetPublishSnapshot(), State = phase, RetriesUsed = retries, LastReconnectPlan = plan, LastFaults = faults, RememberedOperations = operations, RememberedPublishedOperations = publishedOperations, Requirement = e.Requirement };
        }).ToArray();
        return new(state, active, peak, Array.AsReadOnly(devices), Array.AsReadOnly(failures))
        { CommandCapacity = _commandCapacity.GetSnapshot(), Samples = _sampleHub.GetSnapshot() };
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 安排后台启动并立即返回。重复启动不创建新任务，停止后不能重新启动。
    /// <para>Schedules startup and returns immediately. Repeated starts are idempotent until shutdown, after which restart is forbidden.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>表示启动请求已处理的任务，等待 Ready 才能判断初次就绪。 / Task acknowledging the start request. Await Ready to observe initial readiness.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_disposing || _stop.Task.IsCompleted</c>。 / Rejected when a guard holds, including <c>_disposing || _stop.Task.IsCompleted</c>.</exception>
    /// <exception cref="OperationCanceledException">启动前已请求取消。 / Cancellation was requested before startup.</exception>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposing || _stop.Task.IsCompleted) throw new InvalidOperationException("A stopped communication supervisor cannot restart.");
            if (_started) return Task.CompletedTask;
            _started = true;
            if (!_configuration.EnableConnections) { _state = CommunicationSupervisorState.Disabled; _ready.TrySetResult(); return Task.CompletedTask; }
            _state = CommunicationSupervisorState.Starting;
            _startupCancellation = cancellationToken.UnsafeRegister(static state => ((CommunicationSupervisor)state!).RequestStop(true), this);
            _worker = Task.Run(RunObservedAsync); Observe(_worker);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 请求有序停止并等待后台任务退出，取消等待不会撤销停机请求。
    /// <para>Requests orderly shutdown and waits for worker termination. Cancelling the wait leaves the stop request in effect.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>等待后台任务结束或本次等待被取消的任务。 / Task that waits for worker termination or cancellation of this wait.</returns>
    public Task StopAsync(CancellationToken cancellationToken = default)
    { RequestStop(); return Completion.WaitAsync(cancellationToken); }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(_dispose.Value);

    private void RequestStop(bool startupOnly = false)
    {
        CommunicationSessionOwner[] owners; bool noWorker;
        lock (_gate)
        {
            if (startupOnly && _ready.Task.IsCompletedSuccessfully) return;
            if (_stop.Task.IsCompleted) return;
            _stop.TrySetResult(); _ready.TrySetCanceled();
            noWorker = _worker is null;
            if (!_completion.Task.IsCompleted) _state = CommunicationSupervisorState.Stopping;
            owners = _entries.Where(e => e.Owner is not null).Select(e => e.Owner!).ToArray();
            _changed.Writer.TryWrite(true);
        }
        _ = _cancel.Value; // Retained and observed by the actual worker.
        foreach (var owner in owners) _ = owner.StopAsync(); // Same owner-owned completion, observed by its pump.
        if (noWorker)
        {
            lock (_gate) _state = CommunicationSupervisorState.Stopped;
            _released.TrySetResult(); _completion.TrySetResult();
        }
    }

    private async Task CancelAsync()
    {
        try { await _lifetime.CancelAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
    }

    /// <summary>
    /// 在当前连接上读取一次指定状态。同一设备有查询在途时立即返回忙，不自动重发。
    /// <para>Read one status on the current connection. Reject concurrent queries immediately and never retry.</para>
    /// </summary>
    /// <param name="session">运行快照中的当前会话。 / Current session from the runtime snapshot.</param>
    /// <param name="name">该设备配置的只读操作名。 / Configured read-only operation key for this device.</param>
    /// <param name="cancellationToken">取消后仍等待驱动退出，丢弃迟到的应答。 / Cancellation drains the driver and discards late replies.</param>
    /// <returns>完成状态和仅成功时可用的响应数据。 / Outcome with response bytes only on success.</returns>
    /// <exception cref="ArgumentNullException">缺少目标会话。 / A target session is required.</exception>
    public async Task<CommunicationQueryResult> QueryAsync(CommunicationSessionId session, string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        var started = _clock.GetTimestamp();
        TimeSpan timeout;
        Task<CommunicationQueryResult> pending;
        CommunicationSessionOwner owner;
        Entry entry;
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return new(CommunicationQueryStatus.Stopping);
            if (!_configuration.EnableQueries) return new(CommunicationQueryStatus.Disabled);
            if (!_devices.TryGetValue(session.DeviceId, out entry!) || entry.Identity != session)
                return new(CommunicationQueryStatus.WrongSession);
            if (!_configuration.Queries.TryGetValue(session.DeviceId, out var definition) ||
                !CommunicationQueryRequest.IsValidName(name) || !definition.Names.Contains(name, StringComparer.Ordinal))
                return new(CommunicationQueryStatus.NotAllowed);
            if (!_ready.Task.IsCompletedSuccessfully || !AllRequiredOnline() || !IsOnline(entry) || entry.Owner is null)
                return new(CommunicationQueryStatus.NotReady);
            timeout = definition.Timeout;
            owner = entry.Owner;
            pending = owner.QueryAsync(new(session, name), started, cancellationToken);
        }

        var result = await pending.ConfigureAwait(false);
        if (result.Status != CommunicationQueryStatus.Completed) return result;
        if (_clock.GetElapsedTime(started) >= timeout) return new(CommunicationQueryStatus.TimedOut);

        // [AI-Note] 全局停机先于各会话收到停止通知，提交数据前须按原锁序复核。
        // [AI-Note] Global stop precedes per-session notification. Recheck before delivery in the original lock order.
        lock (_gate)
        {
            if (_stop.Task.IsCompleted) return new(CommunicationQueryStatus.Stopping);
            if (entry.Identity != session || entry.Owner != owner) return new(CommunicationQueryStatus.WrongSession);
            if (!AllRequiredOnline() || !IsOnline(entry) || !owner.CanReturnQuery)
                return new(CommunicationQueryStatus.NotReady);
            return cancellationToken.IsCancellationRequested ? new(CommunicationQueryStatus.Canceled) : result;
        }
    }

    private static bool IsOnline(Entry entry) => entry.State == CommunicationManagedSessionState.Online &&
        entry.Owner is { } owner && owner.Ready.IsCompletedSuccessfully && !owner.FailureObserved.IsCompleted && !owner.Completion.IsCompleted;
    private bool AllRequiredOnline() => _entries.All(e => e.Requirement == CommunicationDeviceRequirement.Optional || IsOnline(e));
    private CommunicationSupervisorState OnlineState() => !AllRequiredOnline() ? CommunicationSupervisorState.Reconnecting :
        _entries.All(IsOnline) ? CommunicationSupervisorState.Running : CommunicationSupervisorState.Degraded;

    private void SetState(Entry entry, CommunicationManagedSessionState state)
    {
        lock (_gate)
        {
            entry.State = state;
            if (!_stop.Task.IsCompleted && _ready.Task.IsCompletedSuccessfully)
                _state = OnlineState();
            _changed.Writer.TryWrite(true);
        }
    }

    private async Task RunObservedAsync()
    {
        Task[] devices = [];
        try
        {
            // [AI-Note] 在启动第一个连接之前分配，避免慢握手或重连改变其他设备的节拍。
            // [AI-Note] Assign before the first connection. A slow handshake or reconnect cannot move a sibling's slot.
            if (_configuration.EnablePolling)
                foreach (var (id, phase) in CommunicationPollingPhase.Assign(_configuration.Polling.Values, _clock.GetTimestamp()))
                    _devices[id].PollingPhase = phase;

            // One fixed asynchronous loop per configured device. Only admitted attempts may
            // construct a scope/factory; the shared startup slots bound real handshakes.
            Task predecessor = Task.CompletedTask;
            devices = _entries.OrderBy(e => e.Requirement).Select(entry =>
            {
                var admitted = Signal(); var previous = predecessor; predecessor = admitted.Task;
                return Task.Run(() => RunDeviceAsync(entry, previous, admitted));
            }).ToArray();
            while (!_stop.Task.IsCompleted)
            {
                var becameReady = false;
                lock (_gate)
                    if (!_stop.Task.IsCompleted && _failures.Count == 0 && AllRequiredOnline())
                    { _state = OnlineState(); becameReady = _ready.TrySetResult(); }
                if (becameReady) _startupCancellation.Dispose();
                await _changed.Reader.ReadAsync().ConfigureAwait(false);
            }
        }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); }
        finally
        {
            RequestStop();
            try { await Task.WhenAll(devices).ConfigureAwait(false); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); }
            await _cancel.Value.ConfigureAwait(false);
            _startupCancellation.Dispose();
            CommunicationSupervisorFailure? failure; bool released;
            lock (_gate)
            {
                failure = _failures.Count == 0 ? null : _failures[0];
                released = _entries.All(e => e.Scope is null && e.Leases.Count == 0 &&
                    (e.Owner is null || e.Owner.ResourcesReleased.IsCompletedSuccessfully));
                foreach (var entry in _entries)
                    entry.State = entry.Scope is null && entry.Leases.Count == 0 &&
                        (entry.Owner is null || entry.Owner.ResourcesReleased.IsCompletedSuccessfully)
                        ? CommunicationManagedSessionState.Stopped : CommunicationManagedSessionState.Faulted;
                if (!released && failure is null)
                { failure = CommunicationSupervisorFailure.ControlFailed; _failures.Add(failure.Value); }
                _state = failure is null && released ? CommunicationSupervisorState.Stopped : CommunicationSupervisorState.Faulted;
            }
            if (released) _released.TrySetResult();
            else _released.TrySetException(new CommunicationSupervisorException(failure ?? CommunicationSupervisorFailure.ControlFailed));
            if (failure is { } reason) _completion.TrySetException(new CommunicationSupervisorException(reason));
            else _completion.TrySetResult();
        }
        await _completion.Task.ConfigureAwait(false);
    }

    private async Task RunDeviceAsync(Entry entry, Task predecessor, TaskCompletionSource initialQueued)
    {
        var first = true;
        while (first || !_stop.Task.IsCompleted)
        {
            CommunicationSessionOwner? owner = null;
            var slot = false; var cleanupAttempted = false; var released = false;
            try
            {
                if (first)
                {
                    // Preserve configuration-order initial admission even if ThreadPool starts
                    // the fixed device tasks out of order. Signal successors once queued, not
                    // once opened, so independent handshakes can still use all startup slots.
                    await predecessor.ConfigureAwait(false);
                    Task waiting;
                    try { waiting = _startSlots.WaitAsync(_lifetime.Token); }
                    finally { first = false; initialQueued.TrySetResult(); }
                    await waiting.ConfigureAwait(false);
                }
                else await _startSlots.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                slot = true;
                lock (_gate) { _activeStarts++; _peakStarts = Math.Max(_peakStarts, _activeStarts); }
                if (_stop.Task.IsCompleted) return;
                SetState(entry, CommunicationManagedSessionState.Starting);
                if (!_leases.TryAcquireAll(entry.Definition.Resources, entry.Identity, out var leases))
                { Fail(CommunicationSupervisorFailure.LeaseConflict); RequestStop(); return; }
                lock (_gate) entry.Leases = leases;
                var scope = _scopeFactory.CreateAsyncScope();
                lock (_gate) { entry.Scope = scope; entry.ScopeDisposalAttempted = false; }
                ICommunicationSessionFactory factory;
                try { factory = (ICommunicationSessionFactory)scope.ServiceProvider.GetRequiredService(_registrations[entry.Definition.CapabilityId].FactoryType); }
                catch { Fail(CommunicationSupervisorFailure.FactoryResolutionFailed); RequestStop(); return; }
                if (_stop.Task.IsCompleted) return;
                var commands = _configuration.EnableWrites ? new CommunicationCommandExecution(_ioBudget, _configuration.CommandQueue,
                    _registrations[entry.Definition.CapabilityId].CommandIoKind, _commandCapacity) : null;
                var pollingExecution = _configuration.EnablePolling && _configuration.Polling.TryGetValue(entry.Definition.DeviceId, out var polling)
                    ? new CommunicationPollingExecution(polling.Plan, _ioBudget, _sampleHub, polling.Options,
                        _registrations[entry.Definition.CapabilityId].ReadIoKind) { Phase = entry.PollingPhase } : null;
                var messageExecution = _configuration.EnableMessages && _configuration.Messages.TryGetValue(entry.Definition.DeviceId, out var message)
                    ? new CommunicationMessageExecution(message.InboxOptions) : null;
                var publishExecution = _configuration.EnablePublishing && _configuration.Publishers.TryGetValue(entry.Definition.DeviceId, out var publisher)
                    ? new CommunicationPublishExecution(_ioBudget, publisher.Options, publisher.IoKind) : null;
                var queryExecution = _configuration.EnableQueries && _configuration.Queries.TryGetValue(entry.Definition.DeviceId, out var query)
                    ? new CommunicationQueryExecution(query, _ioBudget, _registrations[entry.Definition.CapabilityId].ReadIoKind, _stop.Task)
                    : null;
                owner = new CommunicationSessionOwner(factory, entry.Definition, entry.Identity,
                    _configuration.SessionOptions, _clock, _loggers.CreateLogger<CommunicationSessionOwner>(),
                    commands, pollingExecution, messageExecution, publishExecution, queryExecution, entry.History);
                Task starting;
                lock (_gate)
                {
                    // Publish and queue startup atomically with global Stop. StartAsync only
                    // schedules this library's fixed workers; no driver method executes inline.
                    entry.Owner = owner;
                    starting = _stop.Task.IsCompleted ? owner.StopAsync() : owner.StartAsync(_lifetime.Token);
                }
                try { await starting.ConfigureAwait(false); }
                catch (OperationCanceledException) when (_stop.Task.IsCompleted) { _ = owner.StopAsync(); }
                if (_stop.Task.IsCompleted) _ = owner.StopAsync();
                var online = false;
                try { await owner.Ready.ConfigureAwait(false); online = true; }
                catch { /* Readiness failure is classified below; it is never physical release. */ }
                if (online && !_stop.Task.IsCompleted)
                {
                    SetState(entry, CommunicationManagedSessionState.Online);
                    ReleaseStartSlot(); slot = false;
                    await Task.WhenAny(owner.Completion, owner.FailureObserved).ConfigureAwait(false);
                }
                SetState(entry, CommunicationManagedSessionState.Draining);
                // A terminal first fault rolls back siblings promptly. An eligible first fault
                // only defers that decision: final evidence can still contain a late denial.
                if (!_stop.Task.IsCompleted)
                {
                    var preliminary = _reconnect.Evaluate(owner.GetSnapshot().Faults, entry.RetriesUsed);
                    if (preliminary.Decision != CommunicationReconnectDecision.RetryEligible)
                    {
                        lock (_gate) entry.LastReconnectPlan = preliminary;
                        if (entry.Requirement == CommunicationDeviceRequirement.Required || owner.GetSnapshot().Faults.Any(CommunicationReconnectPolicy.IsUnsafeLifecycle))
                        { Fail(RetryFailure(preliminary)); RequestStop(); }
                    }
                }
                cleanupAttempted = true;
                released = await FinishAttemptAsync(entry, owner).ConfigureAwait(false);
            }
            catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token) { }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); }
            finally
            {
                // This fixed loop is the only owner of cleanup. No separate old pump can race
                // a replacement attempt and dispose its new scope/lease.
                if (!cleanupAttempted)
                {
                    if (owner is not null)
                    { _ = owner.StopAsync(); released = await FinishAttemptAsync(entry, owner).ConfigureAwait(false); }
                    else released = await ReleaseScopeAsync(entry).ConfigureAwait(false);
                }
                if (slot) ReleaseStartSlot();
            }
            if (!released || _stop.Task.IsCompleted || owner is null)
            { SetState(entry, released ? CommunicationManagedSessionState.Stopped : CommunicationManagedSessionState.Faulted); return; }
            var faults = owner.GetSnapshot().Faults;
            CommunicationReconnectPlan plan;
            try { plan = _reconnect.Evaluate(faults, entry.RetriesUsed, Random.Shared.NextDouble()); }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return; }
            lock (_gate) { entry.LastFaults = faults; entry.LastReconnectPlan = plan; }
            if (plan.Decision != CommunicationReconnectDecision.RetryEligible)
            {
                if (entry.Requirement == CommunicationDeviceRequirement.Required) { Fail(RetryFailure(plan)); RequestStop(); }
                SetState(entry, CommunicationManagedSessionState.Faulted); return;
            }
            lock (_gate) entry.RetriesUsed = plan.RetryNumber;
            SetState(entry, CommunicationManagedSessionState.Backoff);
            try { await Task.Delay(plan.Delay, _clock, _lifetime.Token).ConfigureAwait(false); }
            catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token)
            { SetState(entry, CommunicationManagedSessionState.Stopped); return; }
            catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return; }
            lock (_gate)
            {
                if (_stop.Task.IsCompleted) { entry.State = CommunicationManagedSessionState.Stopped; return; }
                entry.Identity = new(entry.Definition.DeviceId, checked(entry.Identity.Generation + 1), Guid.NewGuid());
                entry.Owner = null;
                entry.ScopeDisposalAttempted = false;
                entry.State = CommunicationManagedSessionState.Starting;
                _changed.Writer.TryWrite(true);
            }
        }
    }

    private static CommunicationSupervisorFailure RetryFailure(CommunicationReconnectPlan plan) =>
        plan.Decision == CommunicationReconnectDecision.RetryLimitReached ? CommunicationSupervisorFailure.ReconnectExhausted : CommunicationSupervisorFailure.SessionFailed;

    private void ReleaseStartSlot()
    { lock (_gate) _activeStarts--; _startSlots.Release(); }

    private async Task<bool> FinishAttemptAsync(Entry entry, CommunicationSessionOwner owner)
    {
        try { await owner.Completion.ConfigureAwait(false); }
        catch { /* Full sanitized evidence is retained on this owner, not inferred from this exception. */ }
        lock (_gate) entry.LastFaults = owner.GetSnapshot().Faults;
        if (entry.Requirement == CommunicationDeviceRequirement.Optional && owner.GetSnapshot().Faults.Any(CommunicationReconnectPolicy.IsUnsafeLifecycle))
        { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); }
        if (!owner.ResourcesReleased.IsCompletedSuccessfully)
        { Fail(CommunicationSupervisorFailure.SessionFailed); RequestStop(); return false; }
        try { await owner.DisposeAsync().ConfigureAwait(false); }
        catch (CommunicationSessionLifecycleException) { /* Error retained; actual release is independently confirmed. */ }
        catch { Fail(CommunicationSupervisorFailure.ControlFailed); RequestStop(); return false; }
        return await ReleaseScopeAsync(entry).ConfigureAwait(false);
    }

    private async Task<bool> ReleaseScopeAsync(Entry entry)
    {
        AsyncServiceScope? scope;
        lock (_gate)
        {
            if (entry.Owner is { } owner && (!owner.Completion.IsCompleted || !owner.ResourcesReleased.IsCompletedSuccessfully)) return false;
            if (entry.ScopeDisposalAttempted) return entry.Scope is null && entry.Leases.Count == 0;
            entry.ScopeDisposalAttempted = true; scope = entry.Scope;
        }
        try { if (scope is { } owned) await owned.DisposeAsync().ConfigureAwait(false); }
        catch { Fail(CommunicationSupervisorFailure.ScopeDisposeFailed); RequestStop(); return false; }
        IReadOnlyList<CommunicationResourceLease> leases;
        lock (_gate) { entry.Scope = null; leases = entry.Leases; entry.Leases = []; }
        foreach (var lease in leases) lease.Dispose();
        return true;
    }

    private void Fail(CommunicationSupervisorFailure failure)
    {
        lock (_gate)
        {
            _failures.Add(failure);
            _ready.TrySetException(new CommunicationSupervisorException(failure));
        }
    }

    private async Task DisposeCoreAsync()
    {
        lock (_gate) _disposing = true;
        try { await StopAsync().ConfigureAwait(false); }
        finally { _lifetime.Dispose(); _startSlots.Dispose(); }
    }

    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void Observe(Task task) => _ = task.ContinueWith(static t => { _ = t.Exception; }, CancellationToken.None,
        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    private sealed class Entry(CommunicationDeviceDefinition definition, CommunicationSessionId identity, CommunicationDeviceRequirement requirement)
    {
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 Definition，按 CommunicationDeviceDefinition 契约传递。
        /// <para>Carries definition as CommunicationDeviceDefinition for device supervision in Entry.</para>
        /// </summary>
        public CommunicationDeviceDefinition Definition { get; } = definition;
        /// <summary>
        /// 启动设备前分配一次，后续会话共享同一时段。
        /// <para>Assigned once before startup and reused by later sessions of this device.</para>
        /// </summary>
        internal CommunicationPollingPhase PollingPhase { get; set; }
        /// <summary>
        /// 决定该设备离线是否阻止宿主进入就绪状态。
        /// <para>Determines whether an offline device blocks host readiness.</para>
        /// </summary>
        public CommunicationDeviceRequirement Requirement { get; } = requirement;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 Identity，按 CommunicationSessionId 契约传递。
        /// <para>Carries identity as CommunicationSessionId for device supervision in Entry.</para>
        /// </summary>
        public CommunicationSessionId Identity = identity;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 Scope，按 AsyncServiceScope? 契约传递。
        /// <para>Carries scope as AsyncServiceScope? for device supervision in Entry.</para>
        /// </summary>
        public AsyncServiceScope? Scope;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 Leases，按 IReadOnlyList&lt;CommunicationResourceLease&gt; 契约传递。
        /// <para>Carries leases as IReadOnlyList&lt;CommunicationResourceLease&gt; for device supervision in Entry.</para>
        /// </summary>
        public IReadOnlyList<CommunicationResourceLease> Leases = [];
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 Owner，按 CommunicationSessionOwner? 契约传递。
        /// <para>Carries owner as CommunicationSessionOwner? for device supervision in Entry.</para>
        /// </summary>
        public CommunicationSessionOwner? Owner;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 State，按 CommunicationManagedSessionState 契约传递。
        /// <para>Carries state as CommunicationManagedSessionState for device supervision in Entry.</para>
        /// </summary>
        public CommunicationManagedSessionState State;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 RetriesUsed，按 int 契约传递。
        /// <para>Carries retries used as int for device supervision in Entry.</para>
        /// </summary>
        public int RetriesUsed;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 LastReconnectPlan，按 CommunicationReconnectPlan? 契约传递。
        /// <para>Carries last reconnect plan as CommunicationReconnectPlan? for device supervision in Entry.</para>
        /// </summary>
        public CommunicationReconnectPlan? LastReconnectPlan;
        /// <summary>
        /// 供 Entry 处理设备会话协调时使用的 LastFaults，按 IReadOnlyList&lt;CommunicationSessionFault&gt; 契约传递。
        /// <para>Carries last faults as IReadOnlyList&lt;CommunicationSessionFault&gt; for device supervision in Entry.</para>
        /// </summary>
        public IReadOnlyList<CommunicationSessionFault> LastFaults = Array.Empty<CommunicationSessionFault>();
        /// <summary>
        /// 重连时沿用的设备历史，仅由当前会话在监管器准入锁内追加。
        /// <para>Retain history across reconnects. Only the current session appends under the supervisor admission lock.</para>
        /// </summary>
        public readonly OperationHistory History = new();
        /// <summary>
        /// 供 Entry 在处理 Scope Disposal Attempted 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for scope disposal attempted in Entry. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ScopeDisposalAttempted;
    }
}
