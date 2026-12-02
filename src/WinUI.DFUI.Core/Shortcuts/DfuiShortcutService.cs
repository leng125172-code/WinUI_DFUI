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
        public string WindowId => id;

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

        public IDisposable Suppress()
        {
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _suppressed++;
                return new Suppression(this);
            }
        }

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

        public void Stop()
        {
            Scope[] scopes;
            lock (_gate) { _stopped.TrySetResult(); scopes = [.. _scopes]; }
            foreach (var scope in scopes) CloseScope(scope);
        }

        private sealed class Suppression(ShortcutWindow window) : IDisposable
        {
            private ShortcutWindow? _window = window;
            public void Dispose()
            {
                var current = Interlocked.Exchange(ref _window, null);
                if (current is null) return;
                lock (current._gate) if (current._suppressed > 0) current._suppressed--;
            }
        }

        private sealed class Scope(ShortcutWindow window) : IDfuiShortcutScope
        {
            public bool Disposed;
            public HashSet<Registration> Registrations { get; } = [];
            public IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
                Func<bool>? canExecute = null, DfuiShortcutOptions? options = null) => window.Register(this, gesture, execute, canExecute, options);
            public void Dispose() => window.CloseScope(this);
        }

        private sealed class InactiveScope : IDfuiShortcutScope
        {
            internal static readonly InactiveScope Instance = new();
            public IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
                Func<bool>? canExecute = null, DfuiShortcutOptions? options = null)
            { gesture.Validate(); ArgumentNullException.ThrowIfNull(execute); return this; }
            public void Dispose() { }
        }

        private sealed class Registration(ShortcutWindow window, Scope scope, DfuiShortcutGesture gesture,
            Func<CancellationToken, Task> execute, Func<bool>? canExecute, bool allowInTextInput) : IDisposable
        {
            public Scope Scope { get; } = scope;
            public DfuiShortcutGesture Gesture { get; } = gesture;
            public Func<CancellationToken, Task>? Execute = execute;
            public Func<bool>? CanExecute = canExecute;
            public bool AllowInTextInput { get; } = allowInTextInput;
            public CancellationTokenSource Lifetime { get; } = new();
            public bool Busy;
            public bool CancellationFinished;
            public volatile bool Disposed;
            public void Dispose() => window.Unregister(this);
        }
    }
}
