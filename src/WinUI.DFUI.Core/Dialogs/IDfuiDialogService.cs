using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Dialogs;

public enum DfuiDialogKind { Confirmation, TextInput, NumberInput }
public enum DfuiDialogStatus { Accepted, Dismissed, QueueFull, WindowClosed }

/// <summary>Immutable input captured at enqueue time. Captions are supplied by the caller.</summary>
public sealed class DfuiDialogRequest
{
    public DfuiDialogKind Kind { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public bool IsDangerous { get; init; }
    public string InitialText { get; init; } = "";
    public int MaxLength { get; init; } = 4096;
    public double InitialNumber { get; init; }
    public double Minimum { get; init; } = double.MinValue;
    public double Maximum { get; init; } = double.MaxValue;
}

public sealed class DfuiDialogResult
{
    public DfuiDialogResult(DfuiDialogStatus status, string? text = null, double? number = null)
    { Status = status; Text = text; Number = number; }
    public DfuiDialogStatus Status { get; }
    public string? Text { get; }
    public double? Number { get; }
}

public sealed class DfuiDialogOptions
{
    /// <summary>Waiting requests per window, excluding its currently displayed dialog.</summary>
    public int QueueCapacity { get; set; } = 32;
}

/// <summary>Invoked on the owning dispatcher. Cancellation must close the native dialog;
/// the task must complete only after the dialog has actually closed.</summary>
public interface IDfuiDialogPresenter
{
    Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken);
}

/// <summary>FIFO queue for one window. Disposing closes the active dialog and rejects new work.</summary>
public interface IDfuiDialogWindow : IDisposable
{
    string WindowId { get; }
    Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken = default);
    Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken = default);
    /// <summary>Runs user work on the thread pool after the busy dialog opens. Work must
    /// cooperate with cancellation. Success, failure and cancellation all await native closure.</summary>
    Task<DfuiDialogStatus> RunBusyAsync(DfuiBusyRequest request, Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default);
}

public interface IDfuiDialogService
{
    IDfuiDialogWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher, IDfuiDialogPresenter presenter);
    IDfuiDialogWindow? FindWindow(string windowId);
}

public static class DfuiDialogRegistration
{
    public static IServiceCollection AddDfuiDialogs(this IServiceCollection services, Action<DfuiDialogOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddOptions<DfuiDialogOptions>();
        services.AddLogging();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton<IDfuiDialogService, DfuiDialogService>();
        return services;
    }
}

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

    public IDfuiDialogWindow? FindWindow(string windowId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(windowId);
        lock (_gate) return _windows.GetValueOrDefault(windowId);
    }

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
        public string WindowId => id;

        public Task<DfuiReAuthResult> EnqueueReAuthAsync(DfuiReAuthRequest request,
            Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken)
            => Enqueue(new Entry<DfuiReAuthResult>((presenter, token) => DfuiReAuthOperation.PresentAsync(presenter, request, verify, token, owner._logger),
                static status => new(status == DfuiDialogStatus.QueueFull ? DfuiReAuthStatus.QueueFull : DfuiReAuthStatus.WindowClosed), cancellationToken));

        public Task<DfuiDialogResult> ShowAsync(DfuiDialogRequest request, CancellationToken cancellationToken = default)
        {
            Validate(request);
            return Enqueue(new Entry<DfuiDialogResult>((presenter, token) => presenter.ShowAsync(request, token),
                static status => new(status), cancellationToken));
        }

        public Task<DfuiFilePickerResult> PickAsync(DfuiFilePickerRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var captured = request.Capture();
            return Enqueue(new Entry<DfuiFilePickerResult>((presenter, token) => presenter is IDfuiInteractionPresenter interactions
                ? interactions.PickAsync(captured, token)
                : throw new NotSupportedException("The window presenter does not support file pickers."), static status => new(status), cancellationToken));
        }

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
            public CancellationToken Cancellation { get; } = cancellation;
            public LinkedListNode<Entry>? Node { get; set; }
            public CancellationTokenRegistration Registration { get; set; }
            public abstract Task PresentAsync(IDfuiDialogPresenter presenter, CancellationToken token);
            public abstract void Complete();
            public abstract void CompleteStatus(DfuiDialogStatus status);
            public abstract void Cancel();
            public abstract void Fail(Exception error);
            public abstract void ReleasePayload();
        }

        private sealed class Entry<T>(Func<IDfuiDialogPresenter, CancellationToken, Task<T>> presentation,
            Func<DfuiDialogStatus, T> statusResult, CancellationToken cancellation) : Entry(cancellation)
        {
            private Func<IDfuiDialogPresenter, CancellationToken, Task<T>>? _presentation = presentation;
            private T? _result;
            public TaskCompletionSource<T> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public override async Task PresentAsync(IDfuiDialogPresenter presenter, CancellationToken token)
            {
                var show = _presentation ?? throw new ObjectDisposedException(nameof(IDfuiDialogWindow));
                _result = await show(presenter, token).ConfigureAwait(true);
                if (_result is null) throw new InvalidOperationException("The dialog presenter returned no result.");
            }
            public override void Complete() => Completion.TrySetResult(_result!);
            public override void CompleteStatus(DfuiDialogStatus status) => Completion.TrySetResult(statusResult(status));
            public override void Cancel() => Completion.TrySetCanceled(Cancellation);
            public override void Fail(Exception error) => Completion.TrySetException(error);
            public override void ReleasePayload() { _presentation = null; _result = default; }
        }
    }
}
