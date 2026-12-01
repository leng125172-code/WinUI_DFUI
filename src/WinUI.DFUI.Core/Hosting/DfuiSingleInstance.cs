using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiSingleInstance(string key, ILogger logger, Action<AppActivationArguments> onActivated) : IDisposable
{
    private readonly object _gate = new();
    private readonly Queue<AppActivationArguments> _pending = new();
    private AppInstance? _current;
    private Window? _window;
    private DispatcherQueue? _dispatcher;
    private bool _disposed;

    public string Key => key;

    public async Task<bool> ClaimAsync()
    {
        var current = AppInstance.GetCurrent();
        // Subscribe before registering the key so an early redirect can wait for the first window.
        current.Activated += OnActivated;
        var retain = false;
        try
        {
            var owner = AppInstance.FindOrRegisterForKey(key);
            if (!owner.IsCurrent)
            {
                var arguments = current.GetActivatedEventArgs();
                _ = AllowSetForegroundWindow(owner.ProcessId);
                try
                {
                    await owner.RedirectActivationToAsync(arguments).AsTask()
                        .WaitAsync(TimeSpan.FromSeconds(8)).ConfigureAwait(false);
                    return false;
                }
                catch (Exception error)
                {
                    owner = AppInstance.FindOrRegisterForKey(key);
                    if (!owner.IsCurrent)
                    {
                        logger.LogError(error, "Could not redirect activation to the existing {AppId} instance", key);
                        throw;
                    }
                    logger.LogInformation("Previous {AppId} instance exited during activation; acquired the key", key);
                }
            }

            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _current = current;
                retain = true;
            }
            return true;
        }
        finally
        {
            if (!retain)
                current.Activated -= OnActivated;
        }
    }

    public void Attach(Window window)
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _window = window;
            _dispatcher = window.DispatcherQueue;
        }
        DrainPending();
    }

    private void OnActivated(object? sender, AppActivationArguments arguments)
    {
        DispatcherQueue? dispatcher;
        lock (_gate)
        {
            if (_disposed)
                return;
            _pending.Enqueue(arguments);
            dispatcher = _dispatcher;
        }

        if (dispatcher is not null && !dispatcher.TryEnqueue(DrainPending))
            logger.LogWarning("The window dispatcher stopped before a redirected activation could be delivered");
    }

    private void DrainPending()
    {
        AppActivationArguments[] batch;
        Window? window;
        lock (_gate)
        {
            window = _window;
            if (_disposed || window is null || _pending.Count == 0)
                return;
            batch = [.. _pending];
            _pending.Clear();
        }

        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        window.Activate();
        _ = SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));

        foreach (var arguments in batch)
            onActivated(arguments);
    }

    public void Dispose()
    {
        AppInstance? current;
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            current = _current;
            _current = null;
            _window = null;
            _dispatcher = null;
            _pending.Clear();
        }

        if (current is not null)
        {
            current.Activated -= OnActivated;
            current.UnregisterKey();
        }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);
}
