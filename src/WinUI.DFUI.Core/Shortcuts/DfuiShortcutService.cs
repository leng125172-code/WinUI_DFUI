// ============================================================================
// 文件名称 / File Name   : DfuiShortcutService.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ShortcutService 中的快捷键路由。
//                          Handles shortcut dispatch in ShortcutService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Shortcuts 内协调调用方和 ShortcutService 的数据边界。
//                          Coordinates data exchanged with ShortcutService in Shortcuts.
// 关键约束 / Constraints : 按活动窗口和焦点匹配，避免一次按键触发多个操作。
//                          Scope dispatch to the active window and focus to prevent duplicate execution.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Shortcuts;

internal sealed class DfuiShortcutService(ILogger<DfuiShortcutService> logger) : IDfuiShortcutService, IDisposable
{
    private readonly ILogger _logger = logger;
    private readonly object _gate = new();
    private readonly Dictionary<string, ShortcutWindow> _windows = new(StringComparer.Ordinal);
    private bool _disposed;
    private volatile bool _stopped;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <param name="dispatcher">传给 ShortcutWindow 的 IDfuiDispatcher 输入。不可为空。 / IDfuiDispatcher input to ShortcutWindow. Required.</param>
    /// <returns>供调用方继续处理的 IDfuiShortcutWindow 结果。 / IDfuiShortcutWindow result for the caller of attach window.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!dispatcher.IsAttached</c>, <c>_stopped</c>, <c>_windows.ContainsKey(windowId)</c>。 / Rejected when a guard holds, including <c>!dispatcher.IsAttached</c>, <c>_stopped</c>, <c>_windows.ContainsKey(windowId)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public IDfuiShortcutWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (!dispatcher.IsAttached) throw new InvalidOperationException("Attach the window dispatcher before registering shortcuts.");
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_stopped) throw new InvalidOperationException("The shortcut service is stopping.");
            if (_windows.ContainsKey(windowId)) throw new InvalidOperationException("The shortcut window is already attached.");
            var window = new ShortcutWindow(this, windowId, dispatcher);
            _windows.Add(windowId, window);
            return window;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiShortcutService 处理 Find Window 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiShortcutService path for find window.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。不可为空。 / Window identity delimiting the operation. Required.</param>
    /// <returns>可用时返回 IDfuiShortcutWindow，否则为空。 / A IDfuiShortcutWindow when available, otherwise null.</returns>
    public IDfuiShortcutWindow? FindWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        lock (_gate) return _windows.GetValueOrDefault(windowId);
    }

    private void Remove(ShortcutWindow window)
    {
        lock (_gate)
            if (ReferenceEquals(_windows.GetValueOrDefault(window.WindowId), window)) _windows.Remove(window.WindowId);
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
        Stop();
        ShortcutWindow[] windows;
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            windows = [.. _windows.Values];
            _windows.Clear();
        }
        foreach (var window in windows) window.Dispose();
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// DfuiShortcutService 处理 Stop 时使用 foreach，结果受本次调用上下文约束。
    /// <para>Uses foreach in the DfuiShortcutService path for stop.</para>
    /// </summary>
    public void Stop()
    {
        ShortcutWindow[] windows;
        lock (_gate)
        {
            if (_stopped) return;
            _stopped = true; windows = [.. _windows.Values];
        }
        foreach (var window in windows) window.Stop();
    }

    private sealed class ShortcutWindow(DfuiShortcutService owner, string id, IDfuiDispatcher dispatcher) : IDfuiShortcutWindow, IDfuiShortcutInputRouter
    {
        private readonly object _gate = new();
        private readonly Dictionary<DfuiShortcutGesture, Registration> _registrations = [];
        private readonly HashSet<Scope> _scopes = [];
        private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private IDfuiDispatcher? _dispatcher = dispatcher;
        private bool _disposed;
        private int _suppressed;
        /// <summary>
        /// 限定窗口级服务或事件的归属，防止跨窗口投递。
        /// <para>Scopes services or events to a window to prevent cross-window delivery.</para>
        /// </summary>
        public string WindowId => id;

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 建立独立的依赖解析范围，关联服务使用完毕后由调用方释放。
        /// <para>Creates a dependency scope that the caller releases after its services are no longer needed.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IDfuiShortcutScope 结果。 / IDfuiShortcutScope result for the caller of create scope.</returns>
        public IDfuiShortcutScope CreateScope()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (owner._stopped) return InactiveScope.Instance;
                var scope = new Scope(this);
                _scopes.Add(scope);
                return scope;
            }
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// ShortcutWindow 处理 Suppress 时使用 ThrowIf，结果受本次调用上下文约束。
        /// <para>Uses ThrowIf in the ShortcutWindow path for suppress.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of suppress.</returns>
        public IDisposable Suppress()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _suppressed++;
                return new Suppression(this);
            }
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// 在 ShortcutWindow 中执行 Invoke，等待 ConfigureAwait 返回后再继续后续处理。
        /// <para>Coordinates invoke in ShortcutWindow, awaiting ConfigureAwait before continuing.</para>
        /// </summary>
        /// <param name="gesture">传给 StartOnUi 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to StartOnUi.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 InvokeAsync 的处理结果。 / Await for the result of invoke.</returns>
        public async Task<DfuiShortcutStatus> InvokeAsync(DfuiShortcutGesture gesture, CancellationToken cancellationToken = default)
        {
            gesture.Validate();
            cancellationToken.ThrowIfCancellationRequested();
            IDfuiDispatcher owningDispatcher;
            Registration? expected;
            lock (_gate)
            {
                if (_disposed) return DfuiShortcutStatus.WindowClosed;
                if (owner._stopped) return DfuiShortcutStatus.Suppressed;
                if (!_registrations.TryGetValue(gesture, out expected) || expected.Disposed || expected.Scope.Disposed)
                    return DfuiShortcutStatus.NotFound;
                owningDispatcher = _dispatcher!;
            }
            try
            {
                var result = DfuiShortcutStatus.NotFound;
                var delivery = owningDispatcher.EnqueueAsync(async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    StartOnUi(gesture, false, cancellationToken, expected, out var execution);
                    result = await execution.ConfigureAwait(true);
                });
                // A dispatcher can stop after accepting work. A closed window still completes
                // its callers, and any late delivery failure remains observed.
                _ = delivery.ContinueWith(task => _ = task.Exception, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                var completed = await Task.WhenAny(delivery, _closed.Task, _stopped.Task).WaitAsync(cancellationToken).ConfigureAwait(false);
                if (completed == _closed.Task)
                    return DfuiShortcutStatus.WindowClosed;
                if (completed == _stopped.Task) return DfuiShortcutStatus.Suppressed;
                await delivery.WaitAsync(cancellationToken).ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                return result;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception error)
            {
                lock (_gate) if (_disposed) return DfuiShortcutStatus.WindowClosed;
                owner._logger.LogError(error, "DFUI shortcut dispatcher failed");
                return DfuiShortcutStatus.Failed;
            }
        }

        /// <summary>
        /// 尝试在 ShortcutWindow 中执行 Invoke On Ui，调用方须检查返回结果再推进状态。
        /// <para>Attempts to invoke on ui in ShortcutWindow. Check the outcome before advancing state.</para>
        /// </summary>
        /// <param name="gesture">传给 StartOnUi 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to StartOnUi.</param>
        /// <param name="textInput">传给 StartOnUi 的 bool 输入。 / bool input to StartOnUi.</param>
        /// <param name="execution">传给 StartOnUi 的 Task&lt;DfuiShortcutStatus&gt; 输入。 / Task&lt;DfuiShortcutStatus&gt; input to StartOnUi.</param>
        /// <returns>满足 TryInvokeOnUi 判定条件时为真。 / True when the try invoke on ui condition holds.</returns>
        public bool TryInvokeOnUi(DfuiShortcutGesture gesture, bool textInput, out Task<DfuiShortcutStatus> execution)
            => StartOnUi(gesture, textInput, CancellationToken.None, null, out execution);

        private bool StartOnUi(DfuiShortcutGesture gesture, bool textInput, CancellationToken caller, Registration? expected,
            out Task<DfuiShortcutStatus> execution)
        {
            Registration? registration;
            Func<bool>? predicate;
            lock (_gate)
            {
                var status = Check(gesture, textInput, out registration);
                if (status is { } blocked) { execution = Task.FromResult(blocked); return false; }
                if (expected is not null && !ReferenceEquals(expected, registration))
                { execution = Task.FromResult(DfuiShortcutStatus.NotFound); return false; }
                // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
                // [AI-Note] Check thread affinity before touching UI state from background work.
                if (_dispatcher?.HasThreadAccess != true) throw new InvalidOperationException("Invoke native shortcuts on their owning dispatcher.");
                caller.ThrowIfCancellationRequested();
                registration!.Busy = true; // Reserve before calling user predicates, which may reenter routing.
                predicate = registration.CanExecute;
            }
            bool canExecute;
            try { canExecute = predicate?.Invoke() ?? true; }
            catch (Exception error)
            {
                Finish(registration!);
                owner._logger.LogError(error, "DFUI shortcut CanExecute failed");
                execution = Task.FromResult(DfuiShortcutStatus.Failed); return false;
            }
            lock (_gate)
            {
                var status = Check(gesture, textInput, out var current, registration);
                if (status is { } blocked || !ReferenceEquals(current, registration))
                {
                    Finish(registration!);
                    execution = Task.FromResult(status ?? DfuiShortcutStatus.NotFound); return false;
                }
                if (!canExecute) { Finish(registration!); execution = Task.FromResult(DfuiShortcutStatus.Disabled); return false; }
                if (caller.IsCancellationRequested)
                { Finish(registration!); execution = Task.FromCanceled<DfuiShortcutStatus>(caller); return false; }
            }
            execution = ExecuteAsync(registration!, caller);
            return true;
        }

        private DfuiShortcutStatus? Check(DfuiShortcutGesture gesture, bool textInput, out Registration? registration, Registration? reserved = null)
        {
            registration = null;
            if (_disposed) return DfuiShortcutStatus.WindowClosed;
            if (owner._stopped) return DfuiShortcutStatus.Suppressed;
            if (_suppressed > 0) return DfuiShortcutStatus.Suppressed;
            if (!_registrations.TryGetValue(gesture, out registration) || registration.Disposed || registration.Scope.Disposed) return DfuiShortcutStatus.NotFound;
            if (textInput && (!registration.AllowInTextInput || gesture.IsProtectedEditingGesture)) return DfuiShortcutStatus.Suppressed;
            return registration.Busy && !ReferenceEquals(registration, reserved) ? DfuiShortcutStatus.Busy : null;
        }

        private async Task<DfuiShortcutStatus> ExecuteAsync(Registration registration, CancellationToken caller)
        {
            try
            {
                Func<CancellationToken, Task>? execute;
                CancellationToken lifetime;
                lock (_gate)
                {
                    if (registration.Disposed || registration.Scope.Disposed || _disposed) return DfuiShortcutStatus.Cancelled;
                    if (owner._stopped) return DfuiShortcutStatus.Suppressed;
                    execute = registration.Execute;
                    lifetime = registration.Lifetime.Token;
                }
                // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
                // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, lifetime);
                linked.Token.ThrowIfCancellationRequested();
                await execute!(linked.Token).ConfigureAwait(true);
                linked.Token.ThrowIfCancellationRequested();
                return DfuiShortcutStatus.Executed;
            }
            catch (OperationCanceledException) when (caller.IsCancellationRequested) { throw; }
            catch (OperationCanceledException) when (registration.Disposed) { return DfuiShortcutStatus.Cancelled; }
            catch (Exception error)
            {
                owner._logger.LogError(error, "DFUI shortcut command failed");
                return DfuiShortcutStatus.Failed;
            }
            finally
            {
                Finish(registration);
            }
        }

        private void Finish(Registration registration)
        {
            lock (_gate)
            {
                registration.Busy = false;
                if (registration.Disposed && registration.CancellationFinished) registration.Lifetime.Dispose();
            }
        }

        private IDisposable Register(Scope scope, DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
            Func<bool>? canExecute, DfuiShortcutOptions? options)
        {
            gesture.Validate(); ArgumentNullException.ThrowIfNull(execute);
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed || scope.Disposed, scope);
                if (owner._stopped) return InactiveScope.Instance;
                if (_registrations.ContainsKey(gesture)) throw new InvalidOperationException("This gesture is already registered in the window or an active page.");
                var registration = new Registration(this, scope, gesture, execute, canExecute, options?.AllowInTextInput == true);
                _registrations.Add(gesture, registration); scope.Registrations.Add(registration);
                return registration;
            }
        }

        private void Unregister(Registration registration)
        {
            lock (_gate)
            {
                if (registration.Disposed) return;
                Revoke(registration);
            }
            Cancel(registration);
        }

        private void Revoke(Registration registration)
        {
            registration.Disposed = true;
            if (ReferenceEquals(_registrations.GetValueOrDefault(registration.Gesture), registration)) _registrations.Remove(registration.Gesture);
            registration.Scope.Registrations.Remove(registration);
            registration.Execute = null; registration.CanExecute = null;
        }

        private void Cancel(Registration registration)
        {
            try { registration.Lifetime.Cancel(); }
            catch (AggregateException error) { owner._logger.LogWarning(error, "A DFUI shortcut cancellation callback failed"); }
            finally
            {
                lock (_gate)
                {
                    registration.CancellationFinished = true;
                    if (!registration.Busy) registration.Lifetime.Dispose();
                }
            }
        }

        private void CloseScope(Scope scope)
        {
            Registration[] entries;
            lock (_gate)
            {
                if (scope.Disposed) return;
                scope.Disposed = true; _scopes.Remove(scope);
                entries = [.. scope.Registrations];
                foreach (var entry in entries) Revoke(entry);
            }
            foreach (var entry in entries) Cancel(entry);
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
            Scope[] scopes;
            lock (_gate)
            {
                if (_disposed) return;
                _disposed = true; _dispatcher = null; _suppressed = 0;
                scopes = [.. _scopes]; _scopes.Clear();
                _closed.TrySetResult();
            }
            owner.Remove(this);
            foreach (var scope in scopes) CloseScope(scope);
        }

        // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
        // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
        /// <summary>
        /// ShortcutWindow 处理 Stop 时使用 TrySetResult，结果受本次调用上下文约束。
        /// <para>Uses TrySetResult in the ShortcutWindow path for stop.</para>
        /// </summary>
        public void Stop()
        {
            Scope[] scopes;
            lock (_gate) { _stopped.TrySetResult(); scopes = [.. _scopes]; }
            foreach (var scope in scopes) CloseScope(scope);
        }

        private sealed class Suppression(ShortcutWindow window) : IDisposable
        {
            private ShortcutWindow? _window = window;
            // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
            // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose()
            {
                var current = Interlocked.Exchange(ref _window, null);
                if (current is null) return;
                lock (current._gate) if (current._suppressed > 0) current._suppressed--;
            }
        }

        private sealed class Scope(ShortcutWindow window) : IDfuiShortcutScope
        {
            /// <summary>
            /// 供 Scope 在处理 Disposed 条件时选择分支，状态变化后需重新判断。
            /// <para>Branch condition for disposed in Scope. Re-evaluate after a state change.</para>
            /// </summary>
            public bool Disposed;
            /// <summary>
            /// 供 Scope 处理快捷键路由时使用的 Registrations，按 HashSet&lt;Registration&gt; 契约传递。
            /// <para>Carries registrations as HashSet&lt;Registration&gt; for shortcut dispatch in Scope.</para>
            /// </summary>
            public HashSet<Registration> Registrations { get; } = [];
            /// <summary>
            /// 为 Scope 约定 Register 的调用边界，依据快捷键路由的当前状态处理。
            /// <para>Defines the register operation for shortcut dispatch within Scope.</para>
            /// </summary>
            /// <param name="gesture">传给 Register 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to Register.</param>
            /// <param name="execute">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
            /// <param name="canExecute">本次调用使用的 canExecute 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for can execute. Defaults to <c>null</c>.</param>
            /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
            /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of register.</returns>
            public IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
                Func<bool>? canExecute = null, DfuiShortcutOptions? options = null) => window.Register(this, gesture, execute, canExecute, options);
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose() => window.CloseScope(this);
        }

        private sealed class InactiveScope : IDfuiShortcutScope
        {
            internal static readonly InactiveScope Instance = new();
            /// <summary>
            /// InactiveScope 处理 Register 时使用 Validate，结果受本次调用上下文约束。
            /// <para>Uses Validate in the InactiveScope path for register.</para>
            /// </summary>
            /// <param name="gesture">传给 Register 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to Register.</param>
            /// <param name="execute">传播取消请求，不代表底层工作已结束。不可为空。 / Requests cancellation without certifying completion. Required.</param>
            /// <param name="canExecute">本次调用使用的 canExecute 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for can execute. Defaults to <c>null</c>.</param>
            /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
            /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of register.</returns>
            /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
            public IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
                Func<bool>? canExecute = null, DfuiShortcutOptions? options = null)
            { gesture.Validate(); ArgumentNullException.ThrowIfNull(execute); return this; }
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose() { }
        }

        private sealed class Registration(ShortcutWindow window, Scope scope, DfuiShortcutGesture gesture,
            Func<CancellationToken, Task> execute, Func<bool>? canExecute, bool allowInTextInput) : IDisposable
        {
            /// <summary>
            /// 供 Registration 处理快捷键路由时使用的 Scope，按 Scope 契约传递。
            /// <para>Carries scope as Scope for shortcut dispatch in Registration.</para>
            /// </summary>
            public Scope Scope { get; } = scope;
            /// <summary>
            /// 供 Registration 处理快捷键路由时使用的 Gesture，按 DfuiShortcutGesture 契约传递。
            /// <para>Carries gesture as DfuiShortcutGesture for shortcut dispatch in Registration.</para>
            /// </summary>
            public DfuiShortcutGesture Gesture { get; } = gesture;
            /// <summary>
            /// 执行当前命令，调用前应核对参数和可执行状态。
            /// <para>Invokes the command with its current context after checking availability and input.</para>
            /// </summary>
            public Func<CancellationToken, Task>? Execute = execute;
            /// <summary>
            /// 判断当前上下文能否触发命令，结果仅对检查时刻有效。
            /// <para>Checks command availability for the current context at the time of the call.</para>
            /// </summary>
            public Func<bool>? CanExecute = canExecute;
            /// <summary>
            /// 供 Registration 在处理 Allow In Text Input 条件时选择分支，状态变化后需重新判断。
            /// <para>Branch condition for allow in text input in Registration. Re-evaluate after a state change.</para>
            /// </summary>
            public bool AllowInTextInput { get; } = allowInTextInput;
            /// <summary>
            /// 供 Registration 处理快捷键路由时使用的 Lifetime，按 CancellationTokenSource 契约传递。
            /// <para>Carries lifetime as CancellationTokenSource for shortcut dispatch in Registration.</para>
            /// </summary>
            public CancellationTokenSource Lifetime { get; } = new();
            /// <summary>
            /// 供 Registration 在处理 Busy 条件时选择分支，状态变化后需重新判断。
            /// <para>Branch condition for busy in Registration. Re-evaluate after a state change.</para>
            /// </summary>
            public bool Busy;
            /// <summary>
            /// 供 Registration 在处理 Cancellation Finished 条件时选择分支，状态变化后需重新判断。
            /// <para>Branch condition for cancellation finished in Registration. Re-evaluate after a state change.</para>
            /// </summary>
            public bool CancellationFinished;
            /// <summary>
            /// 供 Registration 在处理 Disposed 条件时选择分支，状态变化后需重新判断。
            /// <para>Branch condition for disposed in Registration. Re-evaluate after a state change.</para>
            /// </summary>
            public volatile bool Disposed;
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose() => window.Unregister(this);
        }
    }
}
