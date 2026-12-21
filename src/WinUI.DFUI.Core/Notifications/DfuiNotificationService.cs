// ============================================================================
// 文件名称 / File Name   : DfuiNotificationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Notifications
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNotificationService.cs 拆分 / Extracted from IDfuiNotificationService.cs
// 功能说明 / Description : 为 IDfuiNotificationService 提供 ArgumentOutOfRangeException, StartAsync, AttachWindow 操作，调用范围由 DfuiNotificationService 限定。
//                          Provides ArgumentOutOfRangeException, StartAsync, AttachWindow operations for IDfuiNotificationService through DfuiNotificationService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Notifications 内协调调用方和 NotificationService 的数据边界。
//                          Coordinates data exchanged with NotificationService in Notifications.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Notifications;

internal sealed class DfuiNotificationService : IDfuiNotificationService, IDisposable
{
    private readonly object _gate = new();
    private readonly Dictionary<string, WindowScope> _windows = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, Entry> _entries = [];
    private readonly Queue<Guid> _history = [];
    private readonly HashSet<Task> _actions = [];
    private readonly TimeProvider _time;
    private readonly ILogger<DfuiNotificationService> _logger;
    private readonly DfuiNotificationOptions _options;
    private readonly CancellationTokenSource _stopping = new();
    private Task _expiry = Task.CompletedTask;
    private bool _accepting, _stopped;
    private long _activationOrder;

    /// <summary>
    /// 为 DfuiNotificationService 绑定本次使用的依赖与初始条件（time, logger, options）。
    /// <para>Initializes DfuiNotificationService with the supplied time, logger, options context.</para>
    /// </summary>
    /// <param name="time">传给 DfuiNotificationService 的 TimeProvider 输入。 / TimeProvider input to DfuiNotificationService.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <exception cref="ArgumentOutOfRangeException">DfuiNotificationService 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiNotificationService.</exception>
    public DfuiNotificationService(TimeProvider time, ILogger<DfuiNotificationService> logger, IOptions<DfuiNotificationOptions> options)
    {
        _time = time; _logger = logger;
        var value = options.Value;
        if (value.MaxVisible < 1 || value.QueueCapacity < 0 || value.HistoryCapacity < 0 ||
            value.ExpiryScanInterval < TimeSpan.FromMilliseconds(1) || value.ExpiryScanInterval > TimeSpan.FromMinutes(1))
            throw new ArgumentOutOfRangeException(nameof(options));
        _options = new() { MaxVisible = value.MaxVisible, QueueCapacity = value.QueueCapacity,
            HistoryCapacity = value.HistoryCapacity, ExpiryScanInterval = value.ExpiryScanInterval };
    }

    internal Task StartAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_stopped) throw new InvalidOperationException("A stopped notification service cannot be restarted.");
            if (_accepting) return Task.CompletedTask;
            _accepting = true;
            _expiry = Task.Run(ExpireAsync);
        }
        return Task.CompletedTask;
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <param name="dispatcher">传给 WindowScope 的 IDfuiDispatcher 输入。不可为空。 / IDfuiDispatcher input to WindowScope. Required.</param>
    /// <returns>供调用方继续处理的 IDfuiNotificationWindow 结果。 / IDfuiNotificationWindow result for the caller of attach window.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!dispatcher.IsAttached</c>, <c>_stopped</c>, <c>_windows.ContainsKey(windowId)</c>。 / Rejected when a guard holds, including <c>!dispatcher.IsAttached</c>, <c>_stopped</c>, <c>_windows.ContainsKey(windowId)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (!dispatcher.IsAttached) throw new InvalidOperationException("Attach a window dispatcher before registering notifications.");
        lock (_gate)
        {
            if (_stopped) throw new InvalidOperationException("The notification host has stopped.");
            if (_windows.ContainsKey(windowId)) throw new InvalidOperationException("The notification window is already registered.");
            var window = new WindowScope(this, windowId, dispatcher);
            _windows.Add(windowId, window);
            return window;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiNotificationService 处理 Show 时使用 IsNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrWhiteSpace in the DfuiNotificationService path for show.</para>
    /// </summary>
    /// <param name="notification">传给 Entry 的 DfuiNotification 输入。不可为空。 / DfuiNotification input to Entry. Required.</param>
    /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 DfuiNotificationResult 结果。 / DfuiNotificationResult result for the caller of show.</returns>
    /// <exception cref="ArgumentException">Show 的输入不符合范围或格式要求。 / Invalid input range or format for Show.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null)
    {
        ArgumentNullException.ThrowIfNull(notification);
        if (string.IsNullOrWhiteSpace(notification.Title) || notification.Message is null || !Enum.IsDefined(notification.Severity) ||
            notification.Duration is { } duration && (duration <= TimeSpan.Zero || duration > TimeSpan.FromDays(365)) ||
            (notification.Action is null) != string.IsNullOrWhiteSpace(notification.ActionLabel))
            throw new ArgumentException("Provide a title, a valid duration/severity, and both action callback and label together.", nameof(notification));
        lock (_gate)
        {
            if (!_accepting) return new(DfuiNotificationStatus.Stopped, null);
            var window = windowId is null
                ? _windows.Values.Where(item => item.Active).MaxBy(item => item.ActivationOrder)
                : _windows.GetValueOrDefault(windowId);
            if (window is null) return new(windowId is null ? DfuiNotificationStatus.NoActiveWindow : DfuiNotificationStatus.WindowUnavailable, null);
            int visible = _entries.Values.Count(item => item.Window == window && item.OccupiesSlot);
            if (visible >= _options.MaxVisible && _entries.Values.Count(item => item.Window == window && item.State == DfuiNotificationState.Queued) >= _options.QueueCapacity)
                return new(DfuiNotificationStatus.QueueFull, null);
            var entry = new Entry(window, notification, _time.GetUtcNow());
            _entries.Add(entry.Id, entry);
            PromoteLocked(window);
            SignalLocked(window);
            return new(DfuiNotificationStatus.Accepted, entry.Id);
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiNotificationService 处理 Get Snapshots 时使用 SnapshotsLocked，结果受本次调用上下文约束。
    /// <para>Uses SnapshotsLocked in the DfuiNotificationService path for get snapshots.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。省略时为 <c>null</c>。 / Window identity delimiting the operation. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IReadOnlyList&lt;DfuiNotificationSnapshot&gt; 结果。 / IReadOnlyList&lt;DfuiNotificationSnapshot&gt; result for the caller of get snapshots.</returns>
    public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null)
    { lock (_gate) return SnapshotsLocked(windowId); }

    private DfuiNotificationSnapshot[] SnapshotsLocked(string? windowId) => _entries.Values
        .Where(item => windowId is null || item.Window.Id == windowId).OrderBy(item => item.CreatedAt).Select(item => item.Snapshot).ToArray();

    private void PromoteLocked(WindowScope window)
    {
        int available = _options.MaxVisible - _entries.Values.Count(item => item.Window == window && item.OccupiesSlot);
        foreach (var entry in _entries.Values.Where(item => item.Window == window && item.State == DfuiNotificationState.Queued).Take(available))
        {
            entry.State = DfuiNotificationState.Visible;
            entry.DisplayedAt = _time.GetUtcNow();
            entry.ExpiresAt = entry.Request.Duration is { } duration ? entry.DisplayedAt + duration : null;
            entry.Revision++;
        }
    }

    private bool Dismiss(WindowScope window, Guid id)
    {
        lock (_gate)
        {
            if (window.Closed || !_entries.TryGetValue(id, out var entry) || entry.Window != window ||
                entry.IsTerminal || entry.State == DfuiNotificationState.ActionRunning) return false;
            FinishLocked(entry, DfuiNotificationState.Dismissed);
            PromoteLocked(window);
            SignalLocked(window);
            return true;
        }
    }

    private async Task<DfuiNotificationActionResult> InvokeActionAsync(WindowScope window, Guid id, CancellationToken token)
    {
        Entry entry;
        Func<CancellationToken, Task> action;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            if (token.IsCancellationRequested) return DfuiNotificationActionResult.Canceled;
            if (!_accepting || window.Closed || !_entries.TryGetValue(id, out entry!) || entry.Window != window ||
                entry.State != DfuiNotificationState.Visible || entry.Request.Action is not { } callback)
                return DfuiNotificationActionResult.NotAvailable;
            action = callback;
            entry.State = DfuiNotificationState.ActionRunning; entry.ExpiresAt = null; entry.Revision++;
            _actions.Add(completion.Task);
            SignalLocked(window);
        }
        Exception? error = null;
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(window.Stopping.Token, token);
        int phase = 0; // Pending, started, or canceled before the dispatcher admitted the action.
        var skipped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = cancellation.Token.Register(() =>
        {
            if (Interlocked.CompareExchange(ref phase, 2, 0) == 0) skipped.TrySetResult();
        });
        try
        {
            var delivery = window.Dispatcher.EnqueueAsync(async () =>
            {
                if (Interlocked.CompareExchange(ref phase, 1, 0) != 0) return;
                lock (_gate) if (window.Closed || entry.IsTerminal) throw new OperationCanceledException("The notification window closed before the action began.");
                cancellation.Token.ThrowIfCancellationRequested();
                await action(cancellation.Token).ConfigureAwait(true);
            });
            if (await Task.WhenAny(delivery, skipped.Task).ConfigureAwait(false) != delivery)
            {
                _ = ObserveSkippedDeliveryAsync(delivery);
                throw new OperationCanceledException(cancellation.Token);
            }
            await delivery.ConfigureAwait(false);
        }
        catch (Exception exception) { error = exception; }
        finally { action = null!; }
        lock (_gate)
        {
            var result = window.Closed || cancellation.IsCancellationRequested
                ? DfuiNotificationActionResult.Canceled : error is null ? DfuiNotificationActionResult.Completed : DfuiNotificationActionResult.Failed;
            if (!entry.IsTerminal)
            {
                entry.Error = error?.ToString();
                FinishLocked(entry, result switch
                {
                    DfuiNotificationActionResult.Completed => DfuiNotificationState.ActionCompleted,
                    DfuiNotificationActionResult.Canceled => DfuiNotificationState.ActionCanceled,
                    _ => DfuiNotificationState.ActionFailed
                });
                PromoteLocked(window);
                SignalLocked(window);
            }
            if (error is not null && result == DfuiNotificationActionResult.Failed)
                _logger.LogError(error, "Notification {NotificationId} action failed.", id);
            _actions.Remove(completion.Task);
            completion.TrySetResult();
            return result;
        }
    }

    private async Task ObserveSkippedDeliveryAsync(Task delivery)
    {
        try { await delivery.ConfigureAwait(false); }
        catch (Exception error) { _logger.LogDebug(error, "A canceled notification dispatch could not complete."); }
    }

    private void FinishLocked(Entry entry, DfuiNotificationState state)
    {
        entry.State = state; entry.ClosedAt = _time.GetUtcNow(); entry.ExpiresAt = null; entry.Revision++;
        entry.ReleaseAction();
        _history.Enqueue(entry.Id);
        while (_history.Count > _options.HistoryCapacity)
            if (_entries.Remove(_history.Dequeue(), out var removed)) SignalLocked(removed.Window);
    }

    private async Task ExpireAsync()
    {
        using var timer = new PeriodicTimer(_options.ExpiryScanInterval, _time);
        try
        {
            while (await timer.WaitForNextTickAsync(_stopping.Token).ConfigureAwait(false))
            {
                lock (_gate)
                {
                    foreach (var entry in _entries.Values.Where(item => item.State == DfuiNotificationState.Visible && item.ExpiresAt <= _time.GetUtcNow()).ToArray())
                    { FinishLocked(entry, DfuiNotificationState.Expired); PromoteLocked(entry.Window); SignalLocked(entry.Window); }
                }
            }
        }
        catch (OperationCanceledException) when (_stopping.IsCancellationRequested) { }
    }

    private void SignalLocked(WindowScope window)
    {
        if (window.Closed || window.Pending) return;
        window.Pending = true;
        _ = Task.Run(async () =>
        {
            try
            {
                await window.Dispatcher.EnqueueAsync(() =>
                {
                    EventHandler? handlers;
                    lock (_gate) { window.Pending = false; if (window.Closed) return; handlers = window.Handlers; }
                    if (handlers is null) return;
                    foreach (EventHandler handler in handlers.GetInvocationList())
                    {
                        try { handler(window, EventArgs.Empty); }
                        catch (Exception error) { _logger.LogError(error, "Notification window observer failed for {WindowId}.", window.Id); }
                    }
                }).WaitAsync(window.Stopping.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (window.Stopping.IsCancellationRequested) { }
            catch (Exception error)
            {
                lock (_gate) window.Pending = false;
                _logger.LogError(error, "Notification window dispatcher failed for {WindowId}.", window.Id);
            }
        });
    }

    private void Detach(WindowScope window, DfuiNotificationState state)
    {
        lock (_gate)
        {
            if (window.Closed) return;
            window.Closed = true; window.Active = false; window.Handlers = null;
            _windows.Remove(window.Id);
            foreach (var entry in _entries.Values.Where(item => item.Window == window && !item.IsTerminal).ToArray())
                FinishLocked(entry, state);
        }
        _ = Task.Run(() =>
        {
            try { window.Stopping.Cancel(); }
            catch (Exception error) { _logger.LogError(error, "Notification window cancellation callback failed."); }
        });
    }

    private Task[] BeginStop()
    {
        WindowScope[] windows;
        lock (_gate) { _accepting = false; _stopped = true; windows = [.. _windows.Values]; }
        foreach (var window in windows) Detach(window, DfuiNotificationState.HostStopped);
        _stopping.Cancel();
        lock (_gate) return [.. _actions, _expiry];
    }
    internal async Task StopAsync(CancellationToken token) => await Task.WhenAll(BeginStop()).WaitAsync(token).ConfigureAwait(false);
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => BeginStop();

    private sealed class WindowScope(DfuiNotificationService owner, string id, IDfuiDispatcher dispatcher) : IDfuiNotificationWindow
    {
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public string Id { get; } = id;
        /// <summary>
        /// 限定窗口级服务或事件的归属，防止跨窗口投递。
        /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
        /// </summary>
        public string WindowId => Id;
        /// <summary>
        /// 把界面更新投递到控件所属线程，关闭期间需处理投递失败。
        /// <para>Dispatches UI updates to the owning thread. Handle rejection during shutdown.</para>
        /// </summary>
        public IDfuiDispatcher Dispatcher { get; } = dispatcher;
        /// <summary>
        /// 已发出停止请求，后台工作可能仍在退出。
        /// <para>A stop was requested. Background work may still be draining.</para>
        /// </summary>
        public CancellationTokenSource Stopping { get; } = new();
        /// <summary>
        /// 供 WindowScope 在处理 Active 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for active in WindowScope. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Active, Pending, Closed;
        /// <summary>
        /// 供 WindowScope 处理通知分发与显示时使用的 ActivationOrder，按 long 契约传递。
        /// <para>Carries activation order as long for notification delivery and display in WindowScope.</para>
        /// </summary>
        public long ActivationOrder;
        /// <summary>
        /// 供 WindowScope 处理通知分发与显示时使用的 Handlers，按 EventHandler? 契约传递。
        /// <para>Carries handlers as EventHandler? for notification delivery and display in WindowScope.</para>
        /// </summary>
        public EventHandler? Handlers;
        /// <summary>
        /// 在 WindowScope 的 Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies WindowScope subscribers of Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler? Changed
        {
            add { lock (owner._gate) { if (!Closed) Handlers += value; } }
            remove { lock (owner._gate) Handlers -= value; }
        }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 为 WindowScope 约定 Set Active 的调用边界，依据通知分发与显示的当前状态处理。
        /// <para>Defines the set active operation for notification delivery and display within WindowScope.</para>
        /// </summary>
        /// <param name="active">用于初始化 Active 的 bool 值。 / bool value used to initialize Active.</param>
        public void SetActive(bool active)
        { lock (owner._gate) { if (Closed) return; Active = active; if (active) ActivationOrder = ++owner._activationOrder; } }
        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// WindowScope 处理 Get Snapshots 时使用 Where，结果受本次调用上下文约束。
        /// <para>Uses Where in the WindowScope path for get snapshots.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IReadOnlyList&lt;DfuiNotificationSnapshot&gt; 结果。 / IReadOnlyList&lt;DfuiNotificationSnapshot&gt; result for the caller of get snapshots.</returns>
        public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots()
        { lock (owner._gate) return owner._entries.Values.Where(item => item.Window == this).OrderBy(item => item.CreatedAt).Select(item => item.Snapshot).ToArray(); }
        /// <summary>
        /// 为 WindowScope 约定 Dismiss 的调用边界，依据通知分发与显示的当前状态处理。
        /// <para>Defines the dismiss operation for notification delivery and display within WindowScope.</para>
        /// </summary>
        /// <param name="notificationId">传给 Dismiss 的 Guid 输入。 / Guid input to Dismiss.</param>
        /// <returns>满足 Dismiss 判定条件时为真。 / True when the dismiss condition holds.</returns>
        public bool Dismiss(Guid notificationId) => owner.Dismiss(this, notificationId);
        /// <summary>
        /// 在 WindowScope 中调度 Invoke Action，调用方需要观察异步结果及异常。
        /// <para>Coordinates invoke action in WindowScope. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="notificationId">传给 InvokeActionAsync 的 Guid 输入。 / Guid input to InvokeActionAsync.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 InvokeActionAsync 的处理结果。 / Await for the result of invoke action.</returns>
        public Task<DfuiNotificationActionResult> InvokeActionAsync(Guid notificationId, CancellationToken cancellationToken = default) => owner.InvokeActionAsync(this, notificationId, cancellationToken);
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose() => owner.Detach(this, DfuiNotificationState.WindowClosed);
    }

    private sealed class Entry(WindowScope window, DfuiNotification request, DateTimeOffset createdAt)
    {
        /// <summary>
        /// 在所属集合内关联记录的标识，避免用界面文本匹配。
        /// <para>Identity for correlating records within the owning collection.</para>
        /// </summary>
        public Guid Id { get; } = Guid.NewGuid();
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 Window，按 WindowScope 契约传递。
        /// <para>Carries window as WindowScope for notification delivery and display in Entry.</para>
        /// </summary>
        public WindowScope Window { get; } = window;
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 Request，按 DfuiNotification 契约传递。
        /// <para>Carries request as DfuiNotification for notification delivery and display in Entry.</para>
        /// </summary>
        public DfuiNotification Request = request;
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 CreatedAt，按 DateTimeOffset 契约传递。
        /// <para>Carries created at as DateTimeOffset for notification delivery and display in Entry.</para>
        /// </summary>
        public DateTimeOffset CreatedAt { get; } = createdAt;
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 DisplayedAt，按 DateTimeOffset? 契约传递。
        /// <para>Carries displayed at as DateTimeOffset? for notification delivery and display in Entry.</para>
        /// </summary>
        public DateTimeOffset? DisplayedAt, ExpiresAt, ClosedAt;
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 State，按 DfuiNotificationState 契约传递。
        /// <para>Carries state as DfuiNotificationState for notification delivery and display in Entry.</para>
        /// </summary>
        public DfuiNotificationState State;
        /// <summary>
        /// 供提交方检测并发修改，使用前应与当前版本核对。
        /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
        /// </summary>
        public long Revision = 1;
        /// <summary>
        /// 供 Entry 处理通知分发与显示时使用的 Error，按 string? 契约传递。
        /// <para>Carries error as string? for notification delivery and display in Entry.</para>
        /// </summary>
        public string? Error;
        /// <summary>
        /// 供 Entry 在处理 Occupies Slot 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for occupies slot in Entry. Re-evaluate after a state change.</para>
        /// </summary>
        public bool OccupiesSlot => State is DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning;
        /// <summary>
        /// 供 Entry 在处理 Is Terminal 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is terminal in Entry. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsTerminal => State is not (DfuiNotificationState.Queued or DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning);
        /// <summary>
        /// 供使用方核对当前观测结果，不能用于推断后续变化。
        /// <para>Exposes the observed state without predicting later transitions.</para>
        /// </summary>
        public DfuiNotificationSnapshot Snapshot => new(Id, Window.Id, Request, State, Revision, CreatedAt, DisplayedAt, ExpiresAt, ClosedAt, Error);
        /// <summary>
        /// 为 Entry 约定 Release Action 的调用边界，依据通知分发与显示的当前状态处理。
        /// <para>Defines the release action operation for notification delivery and display within Entry.</para>
        /// </summary>
        public void ReleaseAction() => Request = new DfuiNotification { Title = Request.Title, Message = Request.Message,
            Severity = Request.Severity, Duration = Request.Duration, ActionLabel = Request.ActionLabel, CorrelationId = Request.CorrelationId };
    }
}
