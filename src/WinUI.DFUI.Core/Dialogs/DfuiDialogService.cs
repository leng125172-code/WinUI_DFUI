// ============================================================================
// 文件名称 / File Name   : DfuiDialogService.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDialogService.cs 拆分 / Extracted from IDfuiDialogService.cs
// 功能说明 / Description : 为 IDfuiDialogService 提供 SuppressShortcuts, AttachWindow, FindWindow 操作，调用范围由 DfuiDialogService 限定。
//                          Provides SuppressShortcuts, AttachWindow, FindWindow operations for IDfuiDialogService through DfuiDialogService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Dialogs 内协调调用方和 DialogService 的数据边界。
//                          Coordinates data exchanged with DialogService in Dialogs.
// 关键约束 / Constraints : 同一窗口按顺序显示对话框，关闭后不再接受请求。
//                          Serialize dialogs per window and stop admitting requests after close.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Dialogs;

internal sealed class DfuiDialogService(IOptions<DfuiDialogOptions> options, ILogger<DfuiDialogService> logger,
    IDfuiShortcutService? shortcuts = null) : IDfuiDialogService, IDisposable
{
    private readonly ILogger<DfuiDialogService> _logger = logger;
    private readonly IDfuiShortcutService? _shortcuts = shortcuts;
    private IDisposable? SuppressShortcuts(string windowId)
    {
        try { return _shortcuts?.FindWindow(windowId)?.Suppress(); }
        catch (ObjectDisposedException) { return null; }
    }
    private readonly object _gate = new();
    private readonly Dictionary<string, WindowQueue> _windows = new(StringComparer.Ordinal);
    private readonly int _capacity = options.Value.QueueCapacity >= 1
        ? options.Value.QueueCapacity : throw new ArgumentOutOfRangeException(nameof(options));
    private bool _disposed;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <param name="dispatcher">传给 WindowQueue 的 IDfuiDispatcher 输入。不可为空。 / IDfuiDispatcher input to WindowQueue. Required.</param>
    /// <param name="presenter">传给 WindowQueue 的 IDfuiDialogPresenter 输入。不可为空。 / IDfuiDialogPresenter input to WindowQueue. Required.</param>
    /// <returns>供调用方继续处理的 IDfuiDialogWindow 结果。 / IDfuiDialogWindow result for the caller of attach window.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!dispatcher.IsAttached</c>, <c>_windows.ContainsKey(windowId)</c>。 / Rejected when a guard holds, including <c>!dispatcher.IsAttached</c>, <c>_windows.ContainsKey(windowId)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public IDfuiDialogWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher, IDfuiDialogPresenter presenter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(presenter);
        if (!dispatcher.IsAttached) throw new InvalidOperationException("The window dispatcher must be attached first.");
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_windows.ContainsKey(windowId)) throw new InvalidOperationException("The dialog window is already attached.");
            var window = new WindowQueue(this, windowId, dispatcher, presenter, _capacity);
            _windows.Add(windowId, window);
            return window;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiDialogService 处理 Find Window 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiDialogService path for find window.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <returns>可用时返回 IDfuiDialogWindow，否则为空。 / A IDfuiDialogWindow when available, otherwise null.</returns>
    public IDfuiDialogWindow? FindWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        lock (_gate) return _windows.GetValueOrDefault(windowId);
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        WindowQueue[] windows;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            windows = [.. _windows.Values];
            _windows.Clear();
        }
        foreach (var window in windows)
        {
            try { window.Dispose(); }
            catch (Exception error) { _logger.LogWarning(error, "Could not release dialog window {WindowId}", window.WindowId); }
        }
    }

    private void Remove(WindowQueue window)
    {
        lock (_gate)
            if (ReferenceEquals(_windows.GetValueOrDefault(window.WindowId), window)) _windows.Remove(window.WindowId);
    }

    private sealed class WindowQueue(DfuiDialogService owner, string id, IDfuiDispatcher dispatcher,
        IDfuiDialogPresenter presenter, int capacity) : IDfuiDialogWindow, IDfuiReAuthQueue
    {
        private readonly object _gate = new();
        private readonly LinkedList<Entry> _waiting = [];
        private readonly CancellationTokenSource _closing = new();
        private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private IDfuiDispatcher? _dispatcher = dispatcher;
        private IDfuiDialogPresenter? _presenter = presenter;
        private Entry? _active;
        private bool _running, _disposed, _cancelIssued;
        /// <summary>
        /// 限定窗口级服务或事件的归属，防止跨窗口投递。
        /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
        /// </summary>
        public string WindowId => id;

        /// <summary>
        /// 在 WindowQueue 中调度 Enqueue Re Auth，调用方需要观察异步结果及异常。
        /// <para>Coordinates enqueue re auth in WindowQueue. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="verify">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 EnqueueReAuthAsync 的处理结果。 / Await for the result of enqueue re auth.</returns>
        public Task<DfuiReAuthResult> EnqueueReAuthAsync(DfuiReAuthRequest request,
            Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
            => Enqueue(new Entry<DfuiReAuthResult>((presenter, token) => DfuiReAuthOperation.PresentAsync(presenter, request, verify, token, owner._logger),
                static status => new(status == DfuiDialogStatus.QueueFull ? DfuiReAuthStatus.QueueFull : DfuiReAuthStatus.WindowClosed), cancellationToken));

        /// <summary>
        /// 在 WindowQueue 中调度 Show，调用方需要观察异步结果及异常。
        /// <para>Coordinates show in WindowQueue. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 ShowAsync 的处理结果。 / Await for the result of show.</returns>
        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken = default)
        {
            Validate(request);
            return Enqueue(new Entry<DfuiDialogResult>((presenter, token) => presenter.ShowAsync(request, token),
                static status => new(status), cancellationToken));
        }

        /// <summary>
        /// 在 WindowQueue 中调度 Pick，调用方需要观察异步结果及异常。
        /// <para>Coordinates pick in WindowQueue. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 PickAsync 的处理结果。 / Await for the result of pick.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 PickAsync 所要求的操作。 / The current state prevents completion of pick async.</exception>
        /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var captured = request.Capture();
            return Enqueue(new Entry<DfuiFilePickerResult>((presenter, token) => presenter is IDfuiInteractionPresenter interactions
                ? interactions.PickAsync(captured, token)
                : throw new NotSupportedException("The window presenter does not support file pickers."), static status => new(status), cancellationToken));
        }

        /// <summary>
        /// 在 WindowQueue 中调度 Run Busy，调用方需要观察异步结果及异常。
        /// <para>Coordinates run busy in WindowQueue. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。不可为空。 / Request data and context for this invocation. Required.</param>
        /// <param name="operation">传播取消请求，不代表底层工作已结束。不可为空。 / Requests cancellation without certifying completion. Required.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 RunBusyAsync 的处理结果。 / Await for the result of run busy.</returns>
        /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>string.IsNullOrWhiteSpace(request.Title) || request.Message is null</c>。 / Rejected when a guard holds, including <c>string.IsNullOrWhiteSpace(request.Title) || request.Message is null</c>.</exception>
        /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
        public Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(operation);
            if (string.IsNullOrWhiteSpace(request.Title) || request.Message is null) throw new ArgumentException("The busy request is invalid.", nameof(request));
            return Enqueue(new Entry<DfuiDialogStatus>((presenter, token) => DfuiBusyOperation.PresentAsync(presenter, request, operation, token, owner._logger),
                static status => status, cancellationToken));
        }

        private Task<T> Enqueue<T>(Entry<T> entry)
        {
            var cancellationToken = entry.Cancellation;
            cancellationToken.ThrowIfCancellationRequested();
            lock (_gate)
            {
                if (_disposed || _waiting.Count >= capacity)
                {
                    entry.CompleteStatus(_disposed ? DfuiDialogStatus.WindowClosed : DfuiDialogStatus.QueueFull);
                    entry.ReleasePayload();
                    return entry.Completion.Task;
                }
                entry.Node = _waiting.AddLast(entry);
                entry.Registration = cancellationToken.Register(() => CancelWaiting(entry));
                // Register can synchronously invoke its callback before assignment.
                if (entry.Completion.Task.IsCompleted) entry.Registration.Dispose();
                if (!_running)
                {
                    _running = true;
                    _ = Task.Run(DrainAsync);
                }
            }
            return entry.Completion.Task;
        }

        private void CancelWaiting(Entry entry)
        {
            lock (_gate)
            {
                if (entry.Node?.List is null) return;
                _waiting.Remove(entry.Node);
                entry.Node = null;
            }
            entry.Cancel();
            entry.Registration.Dispose();
            entry.ReleasePayload();
        }

        private async Task DrainAsync()
        {
            try
            {
                while (true)
                {
                    Entry entry;
                    IDfuiDispatcher owningDispatcher;
                    IDfuiDialogPresenter owningPresenter;
                    lock (_gate)
                    {
                        if (_disposed || _waiting.First is null) return;
                        entry = _waiting.First.Value;
                        _waiting.RemoveFirst();
                        entry.Node = null;
                        _active = entry;
                        owningDispatcher = _dispatcher!;
                        owningPresenter = _presenter!;
                    }
                    // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
                    // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(entry.Cancellation, _closing.Token);
                    var presentationToken = linked.Token;
                    try
                    {
                        // Never abandon this await on cancellation: native dismissal must finish
                        // before the next request enters ContentDialog.ShowAsync.
                        var presentation = owningDispatcher.EnqueueAsync(async () =>
                        {
                            presentationToken.ThrowIfCancellationRequested();
                            using var suppression = owner.SuppressShortcuts(id);
                            await entry.PresentAsync(owningPresenter, presentationToken).ConfigureAwait(true);
                        });
                        // Closing a window must also release the pump if its dispatcher has
                        // stopped accepting callbacks. Observe a late native failure separately.
                        _ = presentation.ContinueWith(task => _ = task.Exception, CancellationToken.None,
                            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                        if (await Task.WhenAny(presentation, _closed.Task).ConfigureAwait(false) == _closed.Task)
                            throw new OperationCanceledException(presentationToken);
                        await presentation.ConfigureAwait(false);
                        presentationToken.ThrowIfCancellationRequested();
                        entry.Complete();
                    }
                    catch (OperationCanceledException) when (_closing.IsCancellationRequested || entry.Cancellation.IsCancellationRequested)
                    {
                        if (_closing.IsCancellationRequested) entry.CompleteStatus(DfuiDialogStatus.WindowClosed);
                        else entry.Cancel();
                    }
                    catch (Exception error) { entry.Fail(error); }
                    finally
                    {
                        entry.Registration.Dispose();
                        entry.ReleasePayload();
                        lock (_gate) _active = null;
                    }
                }
            }
            finally
            {
                lock (_gate)
                {
                    _running = false;
                    if (_disposed && _cancelIssued) _closing.Dispose();
                    else if (_waiting.Count != 0)
                    {
                        _running = true;
                        _ = Task.Run(DrainAsync);
                    }
                }
            }
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            Entry[] waiting;
            lock (_gate)
            {
                if (_disposed) return;
                _disposed = true;
                _dispatcher = null;
                _presenter = null;
                waiting = [.. _waiting];
                _waiting.Clear();
                foreach (var entry in waiting) entry.Node = null;
                _active?.CompleteStatus(DfuiDialogStatus.WindowClosed);
            }
            owner.Remove(this);
            // Callbacks can enqueue UI work, so cancellation must run outside our queue lock.
            try { _closing.Cancel(); }
            catch (AggregateException error) { owner._logger.LogWarning(error, "A dialog operation cancellation callback failed in {WindowId}", WindowId); }
            finally
            {
                // Complete only after cancellation has propagated to the presenter. Otherwise
                // the pump could dispose its linked token before the native Hide callback runs.
                _closed.TrySetResult();
                foreach (var entry in waiting)
                {
                    entry.CompleteStatus(DfuiDialogStatus.WindowClosed);
                    entry.Registration.Dispose();
                    entry.ReleasePayload();
                }
                lock (_gate)
                {
                    _cancelIssued = true;
                    if (!_running) _closing.Dispose();
                }
            }
        }

        private static void Validate(DfuiDialogRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!Enum.IsDefined(request.Kind) || string.IsNullOrWhiteSpace(request.Title) || request.Message is null ||
                request.InitialText is null || request.MaxLength < 1 || request.InitialText.Length > request.MaxLength ||
                !double.IsFinite(request.InitialNumber) || !double.IsFinite(request.Minimum) || !double.IsFinite(request.Maximum) ||
                request.Minimum > request.Maximum || request.InitialNumber < request.Minimum || request.InitialNumber > request.Maximum)
                throw new ArgumentException("The dialog request is invalid.", nameof(request));
        }

        private abstract class Entry(CancellationToken cancellation)
        {
            /// <summary>
            /// 供 Entry 处理窗口对话框队列时使用的 Cancellation，按 CancellationToken 契约传递。
            /// <para>Carries cancellation as CancellationToken for window dialog queues in Entry.</para>
            /// </summary>
            public CancellationToken Cancellation { get; } = cancellation;
            /// <summary>
            /// 供 Entry 处理窗口对话框队列时使用的 Node，按 LinkedListNode&lt;Entry&gt;? 契约传递。
            /// <para>Carries node as LinkedListNode&lt;Entry&gt;? for window dialog queues in Entry.</para>
            /// </summary>
            public LinkedListNode<Entry>? Node { get; set; }
            /// <summary>
            /// 供 Entry 处理窗口对话框队列时使用的 Registration，按 CancellationTokenRegistration 契约传递。
            /// <para>Carries registration as CancellationTokenRegistration for window dialog queues in Entry.</para>
            /// </summary>
            public CancellationTokenRegistration Registration { get; set; }
            /// <summary>
            /// 在 Entry 中调度 Present，调用方需要观察异步结果及异常。
            /// <para>Coordinates present in Entry. Observe completion and failures through the returned operation.</para>
            /// </summary>
            /// <param name="presenter">传给 PresentAsync 的 IDfuiDialogPresenter 输入。 / IDfuiDialogPresenter input to PresentAsync.</param>
            /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
            /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
            public abstract Task PresentAsync(IDfuiDialogPresenter presenter, CancellationToken token);
            /// <summary>
            /// 为 Entry 约定 Complete 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the complete operation for window dialog queues within Entry.</para>
            /// </summary>
            public abstract void Complete();
            /// <summary>
            /// 为 Entry 约定 Complete Status 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the complete status operation for window dialog queues within Entry.</para>
            /// </summary>
            /// <param name="status">传给 CompleteStatus 的 DfuiDialogStatus 输入。 / DfuiDialogStatus input to CompleteStatus.</param>
            public abstract void CompleteStatus(DfuiDialogStatus status);
            /// <summary>
            /// 为 Entry 约定 Cancel 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the cancel operation for window dialog queues within Entry.</para>
            /// </summary>
            public abstract void Cancel();
            /// <summary>
            /// 为 Entry 约定 Fail 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the fail operation for window dialog queues within Entry.</para>
            /// </summary>
            /// <param name="error">传给 Fail 的 Exception 输入。 / Exception input to Fail.</param>
            public abstract void Fail(Exception error);
            /// <summary>
            /// 为 Entry 约定 Release Payload 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the release payload operation for window dialog queues within Entry.</para>
            /// </summary>
            public abstract void ReleasePayload();
        }

        private sealed class Entry<T>(Func<IDfuiDialogPresenter, CancellationToken, Task<T>> presentation,
            Func<DfuiDialogStatus, T> statusResult, CancellationToken cancellation) : Entry(cancellation)
        {
            private Func<IDfuiDialogPresenter, CancellationToken, Task<T>>? _presentation = presentation;
            private T? _result;
            /// <summary>
            /// 供所有者观察最终结果，不能用任务已创建来推断成功。
            /// <para>Lets the owner observe the final outcome independently of task creation.</para>
            /// </summary>
            public TaskCompletionSource<T> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            /// <inheritdoc />
            /// <remarks>
            /// 在 Entry 中执行 Present，等待 show 返回后再继续后续处理。
            /// <para>Coordinates present in Entry, awaiting show before continuing.</para>
            /// </remarks>
            /// <exception cref="ObjectDisposedException">实例已经释放。 / The instance has been disposed.</exception>
            /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_result is null</c>。 / Rejected when a guard holds, including <c>_result is null</c>.</exception>
            public override async Task PresentAsync(IDfuiDialogPresenter presenter, CancellationToken token)
            {
                var show = _presentation ?? throw new ObjectDisposedException(nameof(IDfuiDialogWindow));
                _result = await show(presenter, token).ConfigureAwait(true);
                if (_result is null) throw new InvalidOperationException("The dialog presenter returned no result.");
            }
            /// <inheritdoc />
            /// <remarks>
            /// Entry 处理 Complete 时使用 TrySetResult，结果受本次调用上下文约束。
            /// <para>Uses TrySetResult in the Entry path for complete.</para>
            /// </remarks>
            public override void Complete() => Completion.TrySetResult(_result!);
            /// <inheritdoc />
            /// <remarks>
            /// Entry 处理 Complete Status 时使用 TrySetResult，结果受本次调用上下文约束。
            /// <para>Uses TrySetResult in the Entry path for complete status.</para>
            /// </remarks>
            public override void CompleteStatus(DfuiDialogStatus status) => Completion.TrySetResult(statusResult(status));
            /// <inheritdoc />
            /// <remarks>
            /// Entry 处理 Cancel 时使用 TrySetCanceled，结果受本次调用上下文约束。
            /// <para>Uses TrySetCanceled in the Entry path for cancel.</para>
            /// </remarks>
            public override void Cancel() => Completion.TrySetCanceled(Cancellation);
            /// <inheritdoc />
            /// <remarks>
            /// 为 Entry 约定 Fail 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the fail operation for window dialog queues within Entry.</para>
            /// </remarks>
            public override void Fail(Exception error) => Completion.TrySetException(error);
            /// <inheritdoc />
            /// <remarks>
            /// 为 Entry 约定 Release Payload 的调用边界，依据窗口对话框队列的当前状态处理。
            /// <para>Defines the release payload operation for window dialog queues within Entry.</para>
            /// </remarks>
            public override void ReleasePayload() { _presentation = null; _result = default; }
        }
    }
}
