using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Notifications;

public enum DfuiNotificationSeverity { Information, Success, Warning, Error }
public enum DfuiNotificationStatus { Accepted, NoActiveWindow, WindowUnavailable, QueueFull, Stopped }
public enum DfuiNotificationState { Queued, Visible, ActionRunning, Dismissed, Expired, ActionCompleted, ActionFailed, ActionCanceled, WindowClosed, HostStopped }
public enum DfuiNotificationActionResult { NotAvailable, Completed, Failed, Canceled }

public sealed class DfuiNotification
{
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public DfuiNotificationSeverity Severity { get; init; }
    public TimeSpan? Duration { get; init; } = TimeSpan.FromSeconds(6);
    public string? ActionLabel { get; init; }
    public Func<CancellationToken, Task>? Action { get; init; }
    public Guid? CorrelationId { get; init; }
}

public sealed class DfuiNotificationOptions
{
    public int MaxVisible { get; set; } = 3;
    public int QueueCapacity { get; set; } = 32;
    public int HistoryCapacity { get; set; } = 100;
    public TimeSpan ExpiryScanInterval { get; set; } = TimeSpan.FromMilliseconds(100);
}

public sealed class DfuiNotificationResult
{
    internal DfuiNotificationResult(DfuiNotificationStatus status, Guid? notificationId)
    { Status = status; NotificationId = notificationId; }
    public DfuiNotificationStatus Status { get; }
    public Guid? NotificationId { get; }
}

public sealed class DfuiNotificationSnapshot
{
    internal DfuiNotificationSnapshot(Guid id, string windowId, DfuiNotification request, DfuiNotificationState state,
        long revision, DateTimeOffset createdAt, DateTimeOffset? displayedAt, DateTimeOffset? expiresAt, DateTimeOffset? closedAt, string? error)
    {
        Id = id; WindowId = windowId; Title = request.Title; Message = request.Message; Severity = request.Severity;
        ActionLabel = request.ActionLabel; CorrelationId = request.CorrelationId; State = state; Revision = revision;
        CreatedAt = createdAt; DisplayedAt = displayedAt; ExpiresAt = expiresAt; ClosedAt = closedAt; Error = error;
        ActionAvailable = request.Action is not null && state == DfuiNotificationState.Visible;
    }
    public Guid Id { get; }
    public string WindowId { get; }
    public string Title { get; }
    public string Message { get; }
    public DfuiNotificationSeverity Severity { get; }
    public string? ActionLabel { get; }
    public Guid? CorrelationId { get; }
    public DfuiNotificationState State { get; }
    public long Revision { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? DisplayedAt { get; }
    public DateTimeOffset? ExpiresAt { get; }
    public DateTimeOffset? ClosedAt { get; }
    public string? Error { get; }
    public bool ActionAvailable { get; }
    public bool IsOpen => State is DfuiNotificationState.Queued or DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning;
    public override string ToString() => Title;
}

/// <summary>Owns a window registration. Changed is coalesced and delivered on its dispatcher.</summary>
public interface IDfuiNotificationWindow : IDisposable
{
    string WindowId { get; }
    event EventHandler? Changed;
    void SetActive(bool active);
    IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots();
    bool Dismiss(Guid notificationId);
    Task<DfuiNotificationActionResult> InvokeActionAsync(Guid notificationId, CancellationToken cancellationToken = default);
}

public interface IDfuiNotificationService
{
    IDfuiNotificationWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher);
    DfuiNotificationResult Show(DfuiNotification notification, string? windowId = null);
    IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots(string? windowId = null);
}

public static class DfuiNotificationRegistration
{
    public static IServiceCollection AddDfuiNotifications(this IServiceCollection services, Action<DfuiNotificationOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging();
        services.AddOptions<DfuiNotificationOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DfuiNotificationService>();
        services.TryAddSingleton<IDfuiNotificationService>(provider => provider.GetRequiredService<DfuiNotificationService>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, DfuiNotificationHostedService>());
        return services;
    }
}

internal sealed class DfuiNotificationHostedService(DfuiNotificationService notifications) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => notifications.StartAsync(cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken) => notifications.StopAsync(cancellationToken);
}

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
    public void Dispose() => BeginStop();

    private sealed class WindowScope(DfuiNotificationService owner, string id, IDfuiDispatcher dispatcher) : IDfuiNotificationWindow
    {
        public string Id { get; } = id;
        public string WindowId => Id;
        public IDfuiDispatcher Dispatcher { get; } = dispatcher;
        public CancellationTokenSource Stopping { get; } = new();
        public bool Active, Pending, Closed;
        public long ActivationOrder;
        public EventHandler? Handlers;
        public event EventHandler? Changed
        {
            add { lock (owner._gate) { if (!Closed) Handlers += value; } }
            remove { lock (owner._gate) Handlers -= value; }
        }
        public void SetActive(bool active)
        { lock (owner._gate) { if (Closed) return; Active = active; if (active) ActivationOrder = ++owner._activationOrder; } }
        public IReadOnlyList<DfuiNotificationSnapshot> GetSnapshots()
        { lock (owner._gate) return owner._entries.Values.Where(item => item.Window == this).OrderBy(item => item.CreatedAt).Select(item => item.Snapshot).ToArray(); }
        public bool Dismiss(Guid notificationId) => owner.Dismiss(this, notificationId);
        public Task<DfuiNotificationActionResult> InvokeActionAsync(Guid notificationId, CancellationToken cancellationToken = default) => owner.InvokeActionAsync(this, notificationId, cancellationToken);
        public void Dispose() => owner.Detach(this, DfuiNotificationState.WindowClosed);
    }

    private sealed class Entry(WindowScope window, DfuiNotification request, DateTimeOffset createdAt)
    {
        public Guid Id { get; } = Guid.NewGuid();
        public WindowScope Window { get; } = window;
        public DfuiNotification Request = request;
        public DateTimeOffset CreatedAt { get; } = createdAt;
        public DateTimeOffset? DisplayedAt, ExpiresAt, ClosedAt;
        public DfuiNotificationState State;
        public long Revision = 1;
        public string? Error;
        public bool OccupiesSlot => State is DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning;
        public bool IsTerminal => State is not (DfuiNotificationState.Queued or DfuiNotificationState.Visible or DfuiNotificationState.ActionRunning);
        public DfuiNotificationSnapshot Snapshot => new(Id, Window.Id, Request, State, Revision, CreatedAt, DisplayedAt, ExpiresAt, ClosedAt, Error);
        public void ReleaseAction() => Request = new DfuiNotification { Title = Request.Title, Message = Request.Message,
            Severity = Request.Severity, Duration = Request.Duration, ActionLabel = Request.ActionLabel, CorrelationId = Request.CorrelationId };
    }
}
