// ============================================================================
// 文件名称 / File Name   : CommunicationSessionOwner.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 接入按需只读查询 / Integrate on-demand read-only queries
//                          2026-12-27 Codex 按设备共用跨代去重记录 / Share operation history across device sessions
//                          2026-12-27 Codex 先取消启动等待，再中断协议接收 / Cancel startup before interrupting reception
//                          2027-01-01 Codex 随写入传递授权复核 / Carry an execution check with each write
// 功能说明 / Description : 处理 CommunicationSessionOwner 中的会话所有权。
//                          Handles session ownership in CommunicationSessionOwner.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSessionOwner 的数据边界。
//                          Coordinates data exchanged with CommunicationSessionOwner in Communication.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationSessionOwner 中的会话所有权。
/// <para>Single-use, explicit per-device lifetime owner. Not a Host supervisor, endpoint lease registry, Host polling configuration or global concurrency limiter. The caller retains factory dependencies until Completion settles AND ResourcesReleased succeeds. Two fixed background tasks per started owner keep driver lifecycle and interrupt control off the caller thread. Explicit write opt-in adds one fixed command worker; explicit polling adds one fixed acquisition worker. Explicit message receive and publishing add their own bounded workers. Managed read/write/publish IO shares a serial gate and drains original IO/callbacks before session Stop/Dispose.</para>
/// </summary>
public sealed class CommunicationSessionOwner : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly ICommunicationSessionFactory _factory;
    private readonly CommunicationDeviceDefinition _definition;
    private readonly CommunicationSessionOwnerOptions _options;
    private readonly TimeProvider _clock;
    private readonly ILogger<CommunicationSessionOwner> _logger;
    private readonly CommunicationCommandExecution? _commandExecution;
    private CommunicationCommandQueue? _commands;
    private readonly CommunicationPollingExecution? _pollingExecution;
    private readonly CommunicationMessageExecution? _messageExecution;
    private readonly CommunicationPublishExecution? _publishExecution;
    private readonly SemaphoreSlim _ioSerial = new(1, 1);
    private CommunicationPollingLoop? _polling;
    private CommunicationSampleStream? _samples;
    private CommunicationMessageLoop? _messageLoop;
    private CommunicationMessageInbox? _messageInbox;
    private CommunicationPublishQueue? _publishQueue;
    private readonly CommunicationQueryExecution? _queries;
    private readonly OperationHistory? _deviceHistory;
    private Task<CommunicationQueryResult>? _activeQuery;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TaskCompletionSource _ready = NewSignal();
    private readonly TaskCompletionSource _completion = NewSignal();
    private readonly TaskCompletionSource _released = NewSignal();
    private readonly TaskCompletionSource<CommunicationSessionFailure> _failureObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _stop = NewSignal();
    private readonly TaskCompletionSource _creationStarted = NewSignal();
    private readonly TaskCompletionSource _openStarted = NewSignal();
    private readonly TaskCompletionSource _openFinished = NewSignal();
    private readonly TaskCompletionSource _shutdownChecksFinished = NewSignal();
    private readonly TaskCompletionSource<ICommunicationSessionLifetime?> _attached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<CommunicationSessionFailure> _failures = [];
    private readonly List<CommunicationSessionFault> _faults = [];
    private readonly Lazy<Task> _cancel;
    private readonly Lazy<Task> _dispose;
    private long _creationTimestamp, _openTimestamp;
    private Task? _worker;
    private Task? _control;
    private CancellationTokenRegistration _startupCancellation;
    private CommunicationSessionState _state;
    private bool _started;
    private bool _disposeRequested;
    private bool _ownsSession;
    private bool _factoryTimedOut, _openTimedOut;
    private int _activeCalls, _activeAbort, _creates, _opens, _stops, _aborts, _disposes, _diagnosticFailures;

    /// <summary>
    /// 为 CommunicationSessionOwner 绑定本次使用的依赖与初始条件（factory, definition, session, options）。
    /// <para>Initializes CommunicationSessionOwner with the supplied factory, definition, session, options context.</para>
    /// </summary>
    /// <param name="factory">按当前上下文创建依赖实例的工厂。 / Factory creating instances in the current context.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。 / Configuration used to initialize the device or service.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options,
        TimeProvider? timeProvider, ILogger<CommunicationSessionOwner>? logger)
        : this(factory, definition, session, options, timeProvider, logger, null) { }

    /// <summary>
    /// 为 CommunicationSessionOwner 绑定本次使用的依赖与初始条件（factory, definition, session, options）。
    /// <para>Initializes CommunicationSessionOwner with the supplied factory, definition, session, options context.</para>
    /// </summary>
    /// <param name="factory">按当前上下文创建依赖实例的工厂。 / Factory creating instances in the current context.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。 / Configuration used to initialize the device or service.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="commandExecution">用于执行队列中已接纳写入的上下文。 / Execution context for writes accepted by the queue.</param>
    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options,
        TimeProvider? timeProvider, ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution)
        : this(factory, definition, session, options, timeProvider, logger, commandExecution, null) { }

    /// <summary>
    /// 为 CommunicationSessionOwner 绑定本次使用的依赖与初始条件（factory, definition, session, options）。
    /// <para>Initializes CommunicationSessionOwner with the supplied factory, definition, session, options context.</para>
    /// </summary>
    /// <param name="factory">按当前上下文创建依赖实例的工厂。 / Factory creating instances in the current context.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。 / Configuration used to initialize the device or service.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。省略时为 <c>null</c>。 / Time source that tests can replace with a controlled clock. Defaults to <c>null</c>.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。省略时为 <c>null</c>。 / Diagnostic sink that must not receive credentials. Defaults to <c>null</c>.</param>
    /// <param name="commandExecution">用于执行队列中已接纳写入的上下文。省略时为 <c>null</c>。 / Execution context for writes accepted by the queue. Defaults to <c>null</c>.</param>
    /// <param name="pollingExecution">用于安排周期读取的执行上下文。省略时为 <c>null</c>。 / Execution context for scheduled polling reads. Defaults to <c>null</c>.</param>
    public CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options = null,
        TimeProvider? timeProvider = null, ILogger<CommunicationSessionOwner>? logger = null, CommunicationCommandExecution? commandExecution = null,
        CommunicationPollingExecution? pollingExecution = null)
        : this(factory, definition, session, options, timeProvider, logger, commandExecution, pollingExecution, null, null) { }

    /// <summary>
    /// 为 CommunicationSessionOwner 约定 Create With Messages 的调用边界，依据会话所有权的当前状态处理。
    /// <para>Defines the create with messages operation for session ownership within CommunicationSessionOwner.</para>
    /// </summary>
    /// <param name="factory">按当前上下文创建依赖实例的工厂。 / Factory creating instances in the current context.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。 / Configuration used to initialize the device or service.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="commandExecution">用于执行队列中已接纳写入的上下文。 / Execution context for writes accepted by the queue.</param>
    /// <param name="pollingExecution">用于安排周期读取的执行上下文。 / Execution context for scheduled polling reads.</param>
    /// <param name="messageExecution">接收消息时使用的执行上下文，受会话生命周期约束。不可为空。 / Message receive context tied to the session lifetime. Required.</param>
    /// <returns>供调用方继续处理的 CommunicationSessionOwner 结果。 / CommunicationSessionOwner result for the caller of create with messages.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static CommunicationSessionOwner CreateWithMessages(ICommunicationSessionFactory factory,
        CommunicationDeviceDefinition definition, CommunicationSessionId session,
        CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution messageExecution)
    {
        ArgumentNullException.ThrowIfNull(messageExecution);
        return new(factory, definition, session, options, timeProvider, logger, commandExecution,
            pollingExecution, messageExecution, null);
    }

    /// <summary>
    /// 为 CommunicationSessionOwner 约定 Create With Roles 的调用边界，依据会话所有权的当前状态处理。
    /// <para>Defines the create with roles operation for session ownership within CommunicationSessionOwner.</para>
    /// </summary>
    /// <param name="factory">按当前上下文创建依赖实例的工厂。 / Factory creating instances in the current context.</param>
    /// <param name="definition">设备或服务初始化使用的配置快照。 / Configuration used to initialize the device or service.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="timeProvider">提供时间基准，测试时可替换为受控时钟。 / Time source that tests can replace with a controlled clock.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="commandExecution">用于执行队列中已接纳写入的上下文。 / Execution context for writes accepted by the queue.</param>
    /// <param name="pollingExecution">用于安排周期读取的执行上下文。 / Execution context for scheduled polling reads.</param>
    /// <param name="messageExecution">接收消息时使用的执行上下文，受会话生命周期约束。 / Message receive context tied to the session lifetime.</param>
    /// <param name="publishExecution">处理出站消息的会话执行上下文。 / Session context for outbound message delivery.</param>
    /// <returns>供调用方继续处理的 CommunicationSessionOwner 结果。 / CommunicationSessionOwner result for the caller of create with roles.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>messageExecution is null &amp;&amp; publishExecution is null</c>。 / Rejected when a guard holds, including <c>messageExecution is null &amp;&amp; publishExecution is null</c>.</exception>
    public static CommunicationSessionOwner CreateWithRoles(ICommunicationSessionFactory factory,
        CommunicationDeviceDefinition definition, CommunicationSessionId session,
        CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution? messageExecution,
        CommunicationPublishExecution? publishExecution)
    {
        if (messageExecution is null && publishExecution is null)
            throw new ArgumentException("At least one message role must be configured.", nameof(messageExecution));
        return new(factory, definition, session, options, timeProvider, logger, commandExecution,
            pollingExecution, messageExecution, publishExecution);
    }

    internal CommunicationSessionOwner(ICommunicationSessionFactory factory, CommunicationDeviceDefinition definition,
        CommunicationSessionId session, CommunicationSessionOwnerOptions? options, TimeProvider? timeProvider,
        ILogger<CommunicationSessionOwner>? logger, CommunicationCommandExecution? commandExecution,
        CommunicationPollingExecution? pollingExecution, CommunicationMessageExecution? messageExecution,
        CommunicationPublishExecution? publishExecution, CommunicationQueryExecution? queries = null,
        OperationHistory? deviceHistory = null)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(session);
        if (definition.DeviceId != session.DeviceId) throw new ArgumentException("Session and device identities differ.", nameof(session));
        if (commandExecution is not null && pollingExecution is not null && commandExecution.Budget != pollingExecution.Budget)
            throw new ArgumentException("Read and write execution must share one IO budget.", nameof(pollingExecution));
        if (publishExecution is not null &&
            (commandExecution is not null && commandExecution.Budget != publishExecution.Budget ||
             pollingExecution is not null && pollingExecution.Budget != publishExecution.Budget))
            throw new ArgumentException("Publisher and read/write execution must share one IO budget.", nameof(publishExecution));
        _factory = factory; _definition = definition; Session = session;
        _options = options ?? new(); _clock = timeProvider ?? TimeProvider.System;
        _logger = logger ?? NullLogger<CommunicationSessionOwner>.Instance;
        _commandExecution = commandExecution;
        _pollingExecution = pollingExecution;
        _messageExecution = messageExecution;
        _publishExecution = publishExecution;
        _queries = queries;
        _deviceHistory = deviceHistory;
        _cancel = new(CancelLifetimeAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        _dispose = new(DisposeCoreAsync, LazyThreadSafetyMode.ExecutionAndPublication);
        ObserveFault(_ready.Task); ObserveFault(_completion.Task); ObserveFault(_released.Task);
    }

    /// <summary>
    /// 限定事件和操作所属的连接代次，重连后需重新匹配。
    /// <para>Connection generation used to correlate events and operations across reconnects.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 供等待方观察 CommunicationSessionOwner 的 Ready 时点，避免依赖固定延时。
    /// <para>Lets callers observe the Ready milestone in CommunicationSessionOwner without relying on fixed delays.</para>
    /// </summary>
    public Task Ready => _ready.Task;
    /// <summary>
    /// 供所有者观察最终结果，不能用任务已创建来推断成功。
    /// <para>All owned tasks have actually ended. Lifecycle errors fault this task.</para>
    /// </summary>
    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    /// <summary>
    /// 供等待方观察 CommunicationSessionOwner 的 Resources Released 时点，避免依赖固定延时。
    /// <para>Successful only when owned IO is ended and session disposal succeeded.</para>
    /// </summary>
    public Task ResourcesReleased => _released.Task;
    /// <summary>
    /// 由当前实例的 <c>_failureObserved.Task</c> 计算，读取时以 CommunicationSessionOwner 的状态为准。
    /// <para>First observed lifecycle failure; completion of this signal is NOT physical release.</para>
    /// </summary>
    public Task<CommunicationSessionFailure> FailureObserved => _failureObserved.Task;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationSessionOwner 处理 Get Polling Snapshot 时使用 Snapshot，结果受本次调用上下文约束。
    /// <para>Uses Snapshot in the CommunicationSessionOwner path for get polling snapshot.</para>
    /// </summary>
    /// <returns>可用时返回 CommunicationPollingSnapshot，否则为空。 / A CommunicationPollingSnapshot when available, otherwise null.</returns>
    public CommunicationPollingSnapshot? GetPollingSnapshot()
    { CommunicationPollingLoop? polling; lock (_gate) polling = _polling; return polling?.Snapshot(); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationSessionOwner 处理 Get Message Snapshot 时使用 GetSnapshot，结果受本次调用上下文约束。
    /// <para>Uses GetSnapshot in the CommunicationSessionOwner path for get message snapshot.</para>
    /// </summary>
    /// <returns>可用时返回 CommunicationMessageInboxSnapshot，否则为空。 / A CommunicationMessageInboxSnapshot when available, otherwise null.</returns>
    public CommunicationMessageInboxSnapshot? GetMessageSnapshot()
    { CommunicationMessageInbox? inbox; lock (_gate) inbox = _messageInbox; return inbox?.GetSnapshot(); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationSessionOwner 处理 Get Publish Snapshot 时使用 GetSnapshot，结果受本次调用上下文约束。
    /// <para>Uses GetSnapshot in the CommunicationSessionOwner path for get publish snapshot.</para>
    /// </summary>
    /// <returns>可用时返回 CommunicationPublishQueueSnapshot，否则为空。 / A CommunicationPublishQueueSnapshot when available, otherwise null.</returns>
    public CommunicationPublishQueueSnapshot? GetPublishSnapshot()
    { CommunicationPublishQueue? queue; lock (_gate) queue = _publishQueue; return queue?.GetSnapshot(); }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationSessionOwner 中执行 Publish，调用方须检查返回结果再推进状态。
    /// <para>Attempts to publish in CommunicationSessionOwner. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>供调用方继续处理的 CommunicationPublishSubmission 结果。 / CommunicationPublishSubmission result for the caller of try publish.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationPublishSubmission TryPublish(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            if (request.Session != Session) return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.WrongSession);
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.Stopping);
            if (_publishExecution is null)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.PublishingDisabled);
            if (!_ready.Task.IsCompletedSuccessfully)
                return CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotReady);
            return _publishQueue?.TryEnqueue(request, cancellationToken)
                ?? CommunicationPublishQueue.Reject(request, CommunicationPublishAdmission.NotSupported);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 CommunicationSessionOwner 中调度 Read Messages，调用方需要观察异步结果及异常。
    /// <para>Coordinates read messages in CommunicationSessionOwner. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="maximumMessages">传给 ReadAsync 的 int 输入。省略时为 <c>128</c>。 / int input to ReadAsync. Defaults to <c>128</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ReadMessagesAsync 的处理结果。 / Await for the result of read messages.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!_ready.Task.IsCompletedSuccessfully || _messageInbox is null</c>。 / Rejected when a guard holds, including <c>!_ready.Task.IsCompletedSuccessfully || _messageInbox is null</c>.</exception>
    public Task<CommunicationMessageReadResult> ReadMessagesAsync(int maximumMessages = 128,
        CancellationToken cancellationToken = default)
    {
        CommunicationMessageInbox? inbox;
        lock (_gate)
        {
            if (!_ready.Task.IsCompletedSuccessfully || _messageInbox is null)
                throw new InvalidOperationException("A message receiver is not ready for this session.");
            inbox = _messageInbox;
        }
        return inbox.ReadAsync(maximumMessages, cancellationToken);
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 尝试在 CommunicationSessionOwner 中执行 Subscribe，调用方须检查返回结果再推进状态。
    /// <para>Attempts to subscribe in CommunicationSessionOwner. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 CommunicationSampleSubscriptionRegistration 结果。 / CommunicationSampleSubscriptionRegistration result for the caller of try subscribe.</returns>
    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSampleSubscriptionOptions? options = null)
    {
        lock (_gate)
        {
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (!_ready.Task.IsCompletedSuccessfully) return new(CommunicationSampleSubscriptionAdmission.NotReady, null);
            return _samples?.TrySubscribe(options) ?? new(CommunicationSampleSubscriptionAdmission.Closed, null);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationSessionOwner 处理 Get Command Snapshot 时使用 GetSnapshot，结果受本次调用上下文约束。
    /// <para>Uses GetSnapshot in the CommunicationSessionOwner path for get command snapshot.</para>
    /// </summary>
    /// <returns>可用时返回 CommunicationCommandQueueSnapshot，否则为空。 / A CommunicationCommandQueueSnapshot when available, otherwise null.</returns>
    public CommunicationCommandQueueSnapshot? GetCommandSnapshot()
    {
        CommunicationCommandQueue? commands;
        lock (_gate) commands = _commands;
        return commands?.GetSnapshot();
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
        lock (_gate)
        {
            if (request.Session != Session) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WrongSession);
            if (_stop.Task.IsCompleted || _failureObserved.Task.IsCompleted) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.Stopping);
            if (_commandExecution is null) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.WritesDisabled);
            if (!_ready.Task.IsCompletedSuccessfully) return CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotReady);
            return _commands?.TryEnqueue(request, authorizeExecutionAsync, cancellationToken)
                ?? CommunicationCommandQueue.Reject(request, CommunicationCommandAdmission.NotSupported);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 CommunicationSessionSnapshot 结果。 / CommunicationSessionSnapshot result for the caller of get snapshot.</returns>
    public CommunicationSessionSnapshot GetSnapshot()
    {
        lock (_gate) return new(Session, _state, _stop.Task.IsCompleted, _ownsSession, _activeCalls, _activeAbort,
            _creates, _opens, _stops, _aborts, _disposes, Array.AsReadOnly(_failures.ToArray()), _diagnosticFailures)
            { Faults = Array.AsReadOnly(_faults.ToArray()) };
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Queues startup without waiting for Ready. This token cancels pending startup only; after Ready it cannot stop the online lifetime. Use StopAsync for that.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_disposeRequested || _stop.Task.IsCompleted</c>。 / Rejected when a guard holds, including <c>_disposeRequested || _stop.Task.IsCompleted</c>.</exception>
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposeRequested || _stop.Task.IsCompleted) throw new InvalidOperationException("A stopped owner cannot restart; retain its ownership until resources are released.");
            if (_started) return Task.CompletedTask;
            _started = true; _state = CommunicationSessionState.Creating;
            _startupCancellation = cancellationToken.UnsafeRegister(static state => ((CommunicationSessionOwner)state!).RequestStop(onlyWhileStarting: true), this);
            _control = Task.Run(ControlAsync);
            _worker = Task.Run(RunObservedAsync);
            ObserveFault(_worker);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        RequestStop(); // Request persists even when the caller cancels only its own wait.
        return Completion.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync() => new(_dispose.Value);

    internal bool CanReturnQuery
    {
        get
        {
            lock (_gate) return _state == CommunicationSessionState.Online && !_stop.Task.IsCompleted &&
                !_failureObserved.Task.IsCompleted && _queries?.Online == true;
        }
    }

    internal Task<CommunicationQueryResult> QueryAsync(CommunicationQueryRequest request, long started, CancellationToken cancellation)
    {
        lock (_gate)
        {
            if (request.Session != Session || !CanReturnQuery)
                return Task.FromResult(new CommunicationQueryResult(CommunicationQueryStatus.NotReady));
            if (cancellation.IsCancellationRequested)
                return Task.FromResult(new CommunicationQueryResult(CommunicationQueryStatus.Canceled));
            if (_activeQuery is { IsCompleted: false })
                return Task.FromResult(new CommunicationQueryResult(CommunicationQueryStatus.Busy));

            // [AI-Note] 只保留一个执行槽。取消不能使下一条请求提前进入驱动。
            // [AI-Note] Reserve one slot. Cancellation cannot admit a second call until actual driver exit.
            return _activeQuery = _queries!.ExecuteAsync(request, _ioSerial, _clock, started,
                _stop.Task, _failureObserved.Task, _lifetime.Token, cancellation,
                (reason, kind) => { RecordFailure(reason, kind); RequestStop(); });
        }
    }

    private Task DrainQueryAsync()
    {
        lock (_gate) return _activeQuery ?? Task.CompletedTask;
    }

    private void RequestStop(bool onlyWhileStarting = false)
    {
        bool notStarted; CommunicationCommandQueue? commands; CommunicationPollingLoop? polling;
        CommunicationMessageLoop? messages; CommunicationPublishQueue? publisher;
        lock (_gate)
        {
            if (onlyWhileStarting && _ready.Task.IsCompletedSuccessfully) return;
            _stop.TrySetResult();
            _ready.TrySetCanceled();
            notStarted = !_started;
            commands = _commands;
            polling = _polling;
            messages = _messageLoop;
            publisher = _publishQueue;
            if (!_completion.Task.IsCompleted) _state = CommunicationSessionState.Stopping;
        }
        // [AI-Note] 先置位会话令牌，协议收包取消可能同时结束启动等待。回调由 RunAsync 在释放前等待。
        // [AI-Note] Signal lifetime first because receiver cancellation may end startup. RunAsync drains callbacks before disposal.
        _ = _cancel.Value;
        if (commands is not null) _ = commands.StopAsync();
        if (polling is not null) _ = polling.StopAsync();
        if (messages is not null) _ = messages.StopAsync();
        if (publisher is not null) _ = publisher.StopAsync();
        if (notStarted)
        {
            _ready.TrySetCanceled();
            lock (_gate) _state = CommunicationSessionState.Stopped;
            _released.TrySetResult(); _completion.TrySetResult();
        }
    }

    private async Task CancelLifetimeAsync()
    {
        try { await _lifetime.CancelAsync().ConfigureAwait(false); }
        catch { RecordFailure(CommunicationSessionFailure.CancellationCallbackFailed); }
    }

    private async Task RunObservedAsync()
    {
        try { await RunAsync().ConfigureAwait(false); }
        catch
        {
            RecordFailure(CommunicationSessionFailure.ControlFailed);
            var error = new CommunicationSessionLifecycleException(CommunicationSessionFailure.ControlFailed);
            _ready.TrySetException(error); _released.TrySetException(error); _completion.TrySetException(error);
        }
        await _completion.Task.ConfigureAwait(false);
    }

    private async Task RunAsync()
    {
        ICommunicationSessionLifetime? session = null;
        Task<CommunicationFailureKind>? transportFailure = null;
        var transportFailureObserved = false;
        bool safeToDispose = false, disposalSucceeded = false, commandsDrained = true, commandDrainAttempted = false;
        bool readsDrained = true, readDrainAttempted = false;
        bool messagesDrained = true, messageDrainAttempted = false;
        bool publishesDrained = true, publishDrainAttempted = false;
        try
        {
            if (!_stop.Task.IsCompleted)
            {
                EnterCall(CommunicationSessionState.Creating);
                try
                {
                    lock (_gate) _creates++;
                    _creationTimestamp = _clock.GetTimestamp();
                    _creationStarted.TrySetResult();
                    session = _factory.Create(_definition, Session)
                        ?? throw new InvalidOperationException("The factory returned no session.");
                    lock (_gate) _ownsSession = true;
                    if (!_stop.Task.IsCompleted && _clock.GetElapsedTime(_creationTimestamp) >= _options.FactoryTimeout)
                        ReportTimeout(CommunicationSessionFailure.FactoryTimedOut);
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.FactoryFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            _attached.TrySetResult(session);
            if (session is not null && !_stop.Task.IsCompleted)
            {
                EnterCall(CommunicationSessionState.Opening);
                try
                {
                    lock (_gate) _opens++;
                    _openTimestamp = _clock.GetTimestamp();
                    _openStarted.TrySetResult();
                    await session.OpenAsync(_lifetime.Token).ConfigureAwait(false);
                    if (session is ICommunicationSessionFaultSource source)
                        transportFailure = source.Failure ?? throw new InvalidOperationException("The fault source returned no task.");
                    if (!_stop.Task.IsCompleted && _clock.GetElapsedTime(_openTimestamp) >= _options.OpenTimeout)
                        ReportTimeout(CommunicationSessionFailure.OpenTimedOut);
                    if (!_stop.Task.IsCompleted && transportFailure?.IsCompleted == true)
                    {
                        transportFailureObserved = true;
                        await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false);
                    }
                    else if (!_stop.Task.IsCompleted && session.Stopped.IsCompleted)
                    { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                    if (!_stop.Task.IsCompleted) _queries?.Attach(session, session.Stopped, transportFailure);
                    ICommunicationMessageStartupGate? messageStartupGate = null;
                    lock (_gate)
                    {
                        if (!_stop.Task.IsCompleted)
                        {
                            if (_pollingExecution is { } acquisition)
                            {
                                if (session is not ICommunicationReadExecutor reader)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadNotSupported);
                                var registration = acquisition.Hub.TryCreateStream(Session, acquisition.Plan.Points.Keys);
                                if (registration.Stream is null)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadStreamUnavailable);
                                _samples = registration.Stream;
                                _polling = new(Session, reader, acquisition, _samples, _ioSerial, _clock,
                                    (reason, kind) => { RecordFailure(reason, kind); RequestStop(); });
                                readsDrained = false;
                            }
                            if (_commandExecution is { } execution && session is ICommunicationWriteExecutor writer)
                            {
                                _commands = new(Session, writer, execution.Budget, execution.QueueOptions, execution.Kind, execution.Capacity, _ioSerial,
                                    _deviceHistory?.Writes);
                                commandsDrained = false;
                                _commands.Start();
                            }
                            if (_messageExecution is { } messageExecution)
                            {
                                var receiver = session as ICommunicationMessageReceiver;
                                var admissionReceiver = session as ICommunicationMessageAdmissionReceiver;
                                if (receiver is null && admissionReceiver is null)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.MessageNotSupported);
                                _messageInbox = new(Session, messageExecution.InboxOptions);
                                _messageLoop = new(Session, receiver, admissionReceiver, _messageInbox,
                                    (reason, kind) => { RecordFailure(reason, kind); RequestStop(); });
                                messagesDrained = false;
                            }
                            if (_publishExecution is { } publishExecution)
                            {
                                if (session is not ICommunicationMessagePublisher publisher)
                                    throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.PublisherNotSupported);
                                _publishQueue = new(Session, publisher, publishExecution.Budget,
                                    publishExecution.Options, publishExecution.Kind, _ioSerial, _deviceHistory?.Publishes);
                                publishesDrained = false;
                            }
                            if (_messageLoop is not null && session is ICommunicationMessageStartupGate gate)
                            {
                                messageStartupGate = gate;
                                // The bounded inbox must own a PUBLISH that arrives before SUBACK.
                                _messageLoop.Start();
                            }
                        }
                    }
                    if (messageStartupGate is not null && !_stop.Task.IsCompleted)
                    {
                        var startup = messageStartupGate.WaitForMessageReadyAsync(_lifetime.Token)
                            ?? throw new InvalidOperationException("The message startup gate returned no task.");
                        await startup.WaitAsync(_lifetime.Token).ConfigureAwait(false);
                    }
                    var faultDuringMessageStartup = false;
                    var stoppedDuringMessageStartup = false;
                    lock (_gate)
                    {
                        if (!_stop.Task.IsCompleted)
                        {
                            // The optional protocol gate can wait after Open; recheck the
                            // transport before publishing readiness from that later point.
                            faultDuringMessageStartup = messageStartupGate is not null &&
                                transportFailure?.IsCompleted == true;
                            stoppedDuringMessageStartup = messageStartupGate is not null &&
                                session.Stopped.IsCompleted;
                            if (!faultDuringMessageStartup && !stoppedDuringMessageStartup)
                            {
                                _state = CommunicationSessionState.Online; _ready.TrySetResult();
                                _polling?.Start();
                                _messageLoop?.Start();
                                _publishQueue?.Start();
                            }
                        }
                    }
                    if (faultDuringMessageStartup)
                    {
                        transportFailureObserved = true;
                        await ReportTransportFailureAsync(transportFailure!).ConfigureAwait(false);
                    }
                    else if (stoppedDuringMessageStartup)
                    { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                    if (_ready.Task.IsCompletedSuccessfully) _startupCancellation.Dispose();
                }
                catch (OperationCanceledException error) when (_lifetime.IsCancellationRequested && error.CancellationToken == _lifetime.Token) { }
                catch (CommunicationSessionLifecycleException error) { RecordFailure(error.Failure, error.Kind); }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.OpenFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            _openFinished.TrySetResult();
            if (!_ready.Task.IsCompleted)
            {
                CommunicationSessionFault? failure;
                lock (_gate) failure = _faults.Count == 0 ? null : _faults[0];
                if (failure is { } reason) _ready.TrySetException(new CommunicationSessionLifecycleException(reason.Failure, reason.Kind));
                else _ready.TrySetCanceled();
                RequestStop();
            }
            if (session is not null)
            {
                if (transportFailure is null) await Task.WhenAny(_stop.Task, session.Stopped).ConfigureAwait(false);
                else await Task.WhenAny(_stop.Task, session.Stopped, transportFailure).ConfigureAwait(false);
                if (!_stop.Task.IsCompleted)
                {
                    if (transportFailure?.IsCompleted == true)
                    { transportFailureObserved = true; await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false); }
                    else { RecordFailure(CommunicationSessionFailure.TransportStoppedUnexpectedly); RequestStop(); }
                }
            }
            await _stop.Task.ConfigureAwait(false);
            await DrainQueryAsync().ConfigureAwait(false);
            if (_polling is { } polling)
            {
                readDrainAttempted = true;
                readsDrained = await DrainReadsAsync(polling).ConfigureAwait(false);
            }
            if (_commands is { } commands)
            {
                commandDrainAttempted = true;
                commandsDrained = await DrainCommandsAsync(commands).ConfigureAwait(false);
            }
            if (_messageLoop is { } messageLoop)
            {
                messageDrainAttempted = true;
                messagesDrained = await DrainMessagesAsync(messageLoop).ConfigureAwait(false);
            }
            if (_publishQueue is { } publishQueue)
            {
                publishDrainAttempted = true;
                publishesDrained = await DrainPublishesAsync(publishQueue).ConfigureAwait(false);
            }
            if (session is not null && commandsDrained && readsDrained && messagesDrained && publishesDrained)
            {
                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    lock (_gate) _stops++;
                    await session.StopAsync(CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.StopFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }

                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    await session.Stopped.ConfigureAwait(false);
                    safeToDispose = true;
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.StoppedSignalFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
        }
        catch { RecordFailure(CommunicationSessionFailure.ControlFailed); RequestStop(); }
        finally
        {
            _attached.TrySetResult(session);
            _openFinished.TrySetResult();
            RequestStop();
            await DrainQueryAsync().ConfigureAwait(false);
            if (_polling is { } polling && !readDrainAttempted)
                readsDrained = await DrainReadsAsync(polling).ConfigureAwait(false);
            // An unexpected lifecycle exception must also close/drain an already-published queue.
            if (_commands is { } commands && !commandDrainAttempted)
                commandsDrained = await DrainCommandsAsync(commands).ConfigureAwait(false);
            if (_messageLoop is { } messageLoop && !messageDrainAttempted)
                messagesDrained = await DrainMessagesAsync(messageLoop).ConfigureAwait(false);
            if (_publishQueue is { } publishQueue && !publishDrainAttempted)
                publishesDrained = await DrainPublishesAsync(publishQueue).ConfigureAwait(false);
            await _cancel.Value.ConfigureAwait(false);
            _shutdownChecksFinished.TrySetResult();
            if (_control is not null) await _control.ConfigureAwait(false);
            if (readsDrained && commandsDrained && _samples is { } samples)
                await samples.DisposeAsync().ConfigureAwait(false);
            if (messagesDrained && _messageInbox is { } inbox)
                await inbox.DisposeAsync().ConfigureAwait(false);
            if (session is not null && safeToDispose)
            {
                EnterCall(CommunicationSessionState.Stopping);
                try
                {
                    lock (_gate) _disposes++;
                    await session.DisposeAsync().ConfigureAwait(false);
                    disposalSucceeded = true;
                    lock (_gate) _ownsSession = false;
                }
                catch (Exception error) { RecordFailure(CommunicationSessionFailure.DisposeFailed, CommunicationSessionFault.Classify(error)); }
                finally { LeaveCall(); }
            }
            // A read timeout/failure may have initiated Stop before this notification arrived.
            // Preserve completed late evidence after real drain; never wait for a healthy source
            // that legitimately has no failure notification on normal shutdown.
            if (!transportFailureObserved && transportFailure?.IsCompleted == true)
                await ReportTransportFailureAsync(transportFailure).ConfigureAwait(false);
            _startupCancellation.Dispose();
            CommunicationSessionFault? failure;
            lock (_gate)
            {
                failure = _faults.Count == 0 ? null : _faults[0];
                _state = failure is null ? CommunicationSessionState.Stopped : CommunicationSessionState.Faulted;
            }
            if (session is null || disposalSucceeded) _released.TrySetResult();
            else _released.TrySetException(new CommunicationSessionLifecycleException(
                    !commandsDrained ? CommunicationSessionFailure.CommandDrainFailed :
                    !readsDrained ? CommunicationSessionFailure.ReadDrainFailed :
                    !messagesDrained ? CommunicationSessionFailure.MessageDrainFailed :
                    !publishesDrained ? CommunicationSessionFailure.PublishDrainFailed :
                    safeToDispose ? CommunicationSessionFailure.DisposeFailed : CommunicationSessionFailure.StoppedSignalFailed));
            if (failure is { } reason) _completion.TrySetException(new CommunicationSessionLifecycleException(reason.Failure, reason.Kind));
            else _completion.TrySetResult();
        }
    }

    private async Task<bool> DrainCommandsAsync(CommunicationCommandQueue commands)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await commands.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.CommandDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task<bool> DrainMessagesAsync(CommunicationMessageLoop messages)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await messages.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.MessageDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task<bool> DrainPublishesAsync(CommunicationPublishQueue publisher)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await publisher.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.PublishDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task ReportTransportFailureAsync(Task<CommunicationFailureKind> signal)
    {
        var kind = CommunicationFailureKind.Unknown;
        try { var reported = await signal.ConfigureAwait(false); if (Enum.IsDefined(reported)) kind = reported; }
        catch { /* A broken notification is unknown, never inferred to be a network fault. */ }
        RecordFailure(CommunicationSessionFailure.TransportReportedFailure, kind);
        RequestStop();
    }

    private async Task<bool> DrainReadsAsync(CommunicationPollingLoop polling)
    {
        EnterCall(CommunicationSessionState.Stopping);
        try { await polling.StopAsync().ConfigureAwait(false); return true; }
        catch { RecordFailure(CommunicationSessionFailure.ReadDrainFailed); return false; }
        finally { LeaveCall(); }
    }

    private async Task ControlAsync()
    {
        try
        {
            bool timedOut = false;
            await Task.WhenAny(_creationStarted.Task, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
            if (_creationStarted.Task.IsCompleted && await DeadlineExpiredAsync(_attached.Task, _creationTimestamp,
                    _options.FactoryTimeout, false).ConfigureAwait(false))
            {
                timedOut = true;
                ReportTimeout(CommunicationSessionFailure.FactoryTimedOut);
            }
            if (!timedOut && !_stop.Task.IsCompleted)
            {
                await Task.WhenAny(_openStarted.Task, _openFinished.Task, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
                if (_openStarted.Task.IsCompleted && await DeadlineExpiredAsync(_openFinished.Task, _openTimestamp,
                        _options.OpenTimeout, true).ConfigureAwait(false))
                {
                    timedOut = true;
                    ReportTimeout(CommunicationSessionFailure.OpenTimedOut);
                }
            }
            if (!timedOut)
                await Task.WhenAny(_stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
            if (_shutdownChecksFinished.Task.IsCompleted) return;
            lock (_gate) timedOut |= _factoryTimedOut || _openTimedOut;

            using var graceCancellation = new CancellationTokenSource();
            var grace = Task.Delay(timedOut ? TimeSpan.Zero : _options.StopGracePeriod, _clock, graceCancellation.Token);
            await Task.WhenAny(grace, _shutdownChecksFinished.Task).ConfigureAwait(false);
            await graceCancellation.CancelAsync().ConfigureAwait(false);
            if (_shutdownChecksFinished.Task.IsCompleted) return;
            if (await Task.WhenAny(_attached.Task, _shutdownChecksFinished.Task).ConfigureAwait(false) != _attached.Task) return;
            var session = await _attached.Task.ConfigureAwait(false);
            if (session is null || _shutdownChecksFinished.Task.IsCompleted) return;
            // [AI-Note] 零宽限期时中断可能抢先结束接收。先取消启动和收包，不在锁内等待驱动。
            // [AI-Note] A zero grace period can abort reception first. Signal startup and receive cancellation outside the lock.
            CommunicationMessageLoop? messages;
            lock (_gate) messages = _messageLoop;
            if (messages is not null)
            {
                _ = _cancel.Value;
                _ = messages.StopAsync();
                if (_shutdownChecksFinished.Task.IsCompleted) return;
            }
            lock (_gate) { _state = CommunicationSessionState.Aborting; _activeAbort++; _aborts++; }
            try { session.RequestAbort(); }
            catch { RecordFailure(CommunicationSessionFailure.AbortFailed); }
            finally { lock (_gate) _activeAbort--; }
        }
        catch
        {
            RecordFailure(CommunicationSessionFailure.ControlFailed);
            RequestStop();
        }
    }

    private async Task<bool> DeadlineExpiredAsync(Task phaseFinished, long startedAt, TimeSpan budget, bool opening)
    {
        if (phaseFinished.IsCompleted || _stop.Task.IsCompleted || _shutdownChecksFinished.Task.IsCompleted ||
            (opening && _ready.Task.IsCompletedSuccessfully)) return false;
        var remaining = budget - _clock.GetElapsedTime(startedAt);
        using var cancellation = new CancellationTokenSource();
        var deadline = Task.Delay(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero, _clock, cancellation.Token);
        var first = await Task.WhenAny(deadline, phaseFinished, _stop.Task, _shutdownChecksFinished.Task).ConfigureAwait(false);
        await cancellation.CancelAsync().ConfigureAwait(false);
        return first == deadline && !phaseFinished.IsCompleted && !_stop.Task.IsCompleted &&
            !_shutdownChecksFinished.Task.IsCompleted && !(opening && _ready.Task.IsCompletedSuccessfully);
    }

    private async Task DisposeCoreAsync()
    {
        lock (_gate) _disposeRequested = true;
        try { await StopAsync().ConfigureAwait(false); }
        finally { _lifetime.Dispose(); if (ResourcesReleased.IsCompletedSuccessfully) _ioSerial.Dispose(); }
    }

    private void EnterCall(CommunicationSessionState state)
    { lock (_gate) { _state = state; _activeCalls++; } }
    private void LeaveCall() { lock (_gate) _activeCalls--; }

    private void RecordFailure(CommunicationSessionFailure failure, CommunicationFailureKind? kind = null)
    {
        var category = kind ?? CommunicationSessionFault.DefaultKind(failure);
        var fault = new CommunicationSessionFault(failure, category);
        lock (_gate) { _failures.Add(failure); _faults.Add(fault); _failureObserved.TrySetResult(failure); }
        LogFailure(failure, category);
    }

    private void ReportTimeout(CommunicationSessionFailure failure)
    {
        lock (_gate)
        {
            if (failure == CommunicationSessionFailure.FactoryTimedOut)
            { if (_factoryTimedOut) return; _factoryTimedOut = true; }
            else
            { if (_openTimedOut) return; _openTimedOut = true; }
            _failures.Add(failure);
            _faults.Add(new(failure, CommunicationSessionFault.DefaultKind(failure)));
            _failureObserved.TrySetResult(failure);
            _ready.TrySetException(new CommunicationSessionLifecycleException(failure));
            _stop.TrySetResult();
            _state = CommunicationSessionState.Stopping;
        }
        _ = _cancel.Value;
        LogFailure(failure, CommunicationSessionFault.DefaultKind(failure));
    }

    private void LogFailure(CommunicationSessionFailure failure, CommunicationFailureKind kind)
    {
        try { _logger.LogWarning("Communication device {DeviceId} lifecycle failure {Failure}, category {Kind}.", Session.DeviceId, failure, kind); }
        catch { lock (_gate) _diagnosticFailures++; }
    }

    private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static void ObserveFault(Task task)
        => _ = task.ContinueWith(static finished => { _ = finished.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
}
