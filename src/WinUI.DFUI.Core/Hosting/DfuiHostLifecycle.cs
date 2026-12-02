using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using WinUI.DFUI.Storage;
using Windows.UI;
using WinUI.DFUI.Security;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Manages the Microsoft Generic Host (<see cref="IHost"/>) lifecycle bound to a WinUI 3 main <see cref="Window"/>.
/// Automatically initializes DFUI theme resources, attaches <see cref="IDfuiThemeService"/> and <see cref="IDfuiDispatcher"/>,
/// starts the host, and performs graceful shutdown on window close.
/// </summary>
public sealed class DfuiHostLifecycle : IAsyncDisposable
{
    private readonly Application? _application;
    private readonly CancellationTokenSource _closing = new();
    private readonly CancellationToken _shutdownToken;
    private readonly CancellationToken _hostStoppingToken;
    private CancellationTokenRegistration _hostStoppingRegistration;
    private readonly ILogger _logger;
    private readonly DfuiExceptionMonitor _exceptions;
    private Func<Exception, UIElement>? _fatalPage;
    private bool _fatalPageShown;
    private DfuiSingleInstance? _instance;
    private Task<bool>? _instanceClaim;
    private int _disposed;
    private Window? _window;
    private Func<CancellationToken, Task>? _onStarted;
    private Action<Exception>? _onHostStartFailed;
    private Task? _hostStart;
    private Task? _startupRoutine;
    private bool _allowClose;
    private bool _initializedResources;
    private DfuiWindowManager? _windows;
    private Task? _shutdownRoutine;

    public DfuiHostLifecycle(IHost host, Application? application = null)
    {
        ArgumentNullException.ThrowIfNull(host);
        Host = host;
        _application = application;
        _shutdownToken = _closing.Token;
        _hostStoppingToken = host.Services.GetService<IHostApplicationLifetime>()?.ApplicationStopping ?? CancellationToken.None;
        _logger = host.Services.GetService<ILogger<DfuiHostLifecycle>>() ?? NullLogger<DfuiHostLifecycle>.Instance;
        _exceptions = new DfuiExceptionMonitor(application, _logger, ShowFatalError);
    }

    /// <summary>Optionally shows a terminal error surface for an unhandled WinUI exception.</summary>
    public DfuiHostLifecycle UseFatalErrorPage(Func<Exception, UIElement> showPage)
    {
        ArgumentNullException.ThrowIfNull(showPage);
        _fatalPage = showPage;
        return this;
    }

    private bool ShowFatalError(Exception error)
    {
        if (_fatalPageShown || _window is null || _fatalPage is null || _shutdownToken.IsCancellationRequested)
            return false;
        var page = _fatalPage(error);
        _windows?.DetachInput(_window);
        _window.Content = page;
        _fatalPageShown = true;
        return true;
    }

    /// <summary>
    /// Claims the application's Windows App SDK activation key before creating the main window.
    /// A false result means activation was redirected and the caller should exit.
    /// </summary>
    public Task<bool> UseSingleInstance(string? key = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_initializedResources || _window is not null)
            throw new InvalidOperationException("Claim the DFUI instance before loading resources or creating a window.");

        key ??= Host.Services.GetService<IOptions<DfuiHostOptions>>()?.Value.AppId ?? DfuiHostOptions.DefaultAppId;
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (_instance is { } existing)
        {
            if (!string.Equals(key, existing.Key, StringComparison.Ordinal))
                throw new InvalidOperationException("Only one activation key can be claimed per DFUI lifecycle.");
            return _instanceClaim!;
        }

        _instance = new DfuiSingleInstance(key, _logger, DeliverActivation);
        return _instanceClaim = _instance.ClaimAsync();
    }

    /// <summary>A redirected launch, protocol or file activation, delivered on the main window UI thread.</summary>
    public event EventHandler<AppActivationArguments>? ActivationRedirected;

    private void DeliverActivation(AppActivationArguments arguments)
    {
        if (ActivationRedirected is not { } subscribers)
            return;

        foreach (EventHandler<AppActivationArguments> subscriber in subscribers.GetInvocationList())
        {
            try { subscriber(this, arguments); }
            catch (Exception error) { _exceptions.Report(LogLevel.Error, error, "DfuiHostLifecycle.ActivationRedirected"); }
        }
    }

    /// <summary>
    /// Ensures registered theme resources and the initial global accent color are loaded.
    /// Must be called on the WinUI UI thread (e.g., inside <c>OnLaunched</c>) before creating windows.
    /// </summary>
    public DfuiHostLifecycle InitializeResources(Application? application = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_instanceClaim is { } claim && (!claim.IsCompletedSuccessfully || !claim.Result))
            throw new InvalidOperationException("Only the primary DFUI instance may load window resources.");
        if (_initializedResources)
            return this;
        _exceptions.AttachApplication(application ?? _application ?? Application.Current);
        var options = Host.Services.GetService<IOptions<DfuiHostOptions>>()?.Value;
        var theme = Host.Services.GetService<IDfuiThemeService>();
        if (theme is not null)
        {
            RestoreInitialTheme(theme);
            if (options is null || options.AutoLoadThemeResources)
                theme.EnsureResourcesLoaded(application ?? _application);
        }
        _initializedResources = true;
        return this;
    }

    private void RestoreInitialTheme(IDfuiThemeService theme)
    {
        if (Host.Services.GetService<IDfuiConfigStore>() is not DfuiJsonConfigStore config)
            return;
        try
        {
            var saved = config.ReadStartupSnapshot();
            if (Host.Services.GetService<IOptions<DfuiStorageOptions>>()?.Value is not { AutoPersistPreferences: true })
                return;
            if (theme.CurrentMode != saved.ThemeMode)
                theme.SetTheme(saved.ThemeMode);
            if (DfuiAppSettings.TryParseHex(saved.AccentColorHex, out var accent) && accent != theme.AccentColor)
                theme.SetAccentColor(accent);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Host.Services.GetService<ILogger<DfuiHostLifecycle>>()?.LogWarning(error, "Could not restore the initial DFUI theme");
        }
    }

    public IHost Host { get; }
    public Window? MainWindow => _window;
    public CancellationToken ShutdownToken => _shutdownToken;
    public bool IsHostStarted => _hostStart is { IsCompletedSuccessfully: true };
    public IDfuiThemeService ThemeService => Host.Services.GetRequiredService<IDfuiThemeService>();
    public IDfuiWindowManager WindowManager => Host.Services.GetRequiredService<IDfuiWindowManager>();

    public T GetRequiredService<T>() where T : notnull => Host.Services.GetRequiredService<T>();

    public T? GetService<T>() where T : class => Host.Services.GetService<T>();

    /// <summary>
    /// Updates global theme mode across all attached windows and DI-created pages.
    /// </summary>
    public DfuiHostLifecycle UseTheme(DfuiThemeMode mode)
    {
        ThemeService.SetTheme(mode);
        return this;
    }

    /// <summary>
    /// Updates global accent color across all DFUI controls and theme dictionaries.
    /// </summary>
    public DfuiHostLifecycle UseAccentColor(Color accentColor)
    {
        ThemeService.SetAccentColor(accentColor);
        return this;
    }

    /// <summary>
    /// Resolves <typeparamref name="TWindow"/> from <see cref="Host"/>, automatically initializes DFUI resources &amp; theme,
    /// activates the window, starts <see cref="IHost"/>, and wires graceful shutdown.
    /// </summary>
    public TWindow LaunchWindow<TWindow>(
        Func<TWindow, CancellationToken, Task>? onWindowStarted = null,
        Action<TWindow, Exception>? onHostStartFailed = null)
        where TWindow : Window
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_window is TWindow existing)
        {
            existing.Activate();
            return existing;
        }

        PreparePrimaryWindow();
        var window = Host.Services.GetRequiredService<TWindow>();
        return LaunchWindow(window, onWindowStarted, onHostStartFailed);
    }

    /// <summary>Loads placement preferences in the background before creating and activating the primary window.</summary>
    public async Task<TWindow> LaunchWindowAsync<TWindow>(
        Func<TWindow, CancellationToken, Task>? onWindowStarted = null,
        Action<TWindow, Exception>? onHostStartFailed = null,
        CancellationToken cancellationToken = default) where TWindow : Window
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var queue = DispatcherQueue.GetForCurrentThread()
            ?? throw new InvalidOperationException("Launch DFUI windows on their owning WinUI thread.");
        // Use the same built-in attachment manager as the existing launch path.
        if (Host.Services.GetService<DfuiWindowManager>() is { } manager)
        {
            try { await manager.LoadPlacementsAsync(cancellationToken).ConfigureAwait(false); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(error, "DFUI will launch with default window bounds because layout preferences could not be loaded");
            }
        }
        var completion = new TaskCompletionSource<TWindow>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Launch()
        {
            try
            {
                cancellationToken.ThrowIfCancellationRequested();
                _shutdownToken.ThrowIfCancellationRequested();
                completion.TrySetResult(LaunchWindow(onWindowStarted, onHostStartFailed));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { completion.TrySetCanceled(cancellationToken); }
            catch (Exception error) { completion.TrySetException(error); }
        }
        if (queue.HasThreadAccess)
            Launch();
        else if (!queue.TryEnqueue(Launch))
            completion.TrySetException(new InvalidOperationException("The primary window dispatcher is unavailable."));
        return await completion.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// Attaches an existing/passed-in <paramref name="window"/> instance, automatically initializes DFUI resources &amp; theme,
    /// activates the window, starts <see cref="IHost"/>, and wires graceful shutdown.
    /// </summary>
    public TWindow LaunchWindow<TWindow>(
        TWindow window,
        Func<TWindow, CancellationToken, Task>? onWindowStarted = null,
        Action<TWindow, Exception>? onHostStartFailed = null)
        where TWindow : Window
    {
        ArgumentNullException.ThrowIfNull(window);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_window is TWindow existing && ReferenceEquals(existing, window))
        {
            existing.Activate();
            return existing;
        }

        PreparePrimaryWindow();
        if (Host.Services.GetService<IDfuiDispatcher>() is { } dispatcher)
            dispatcher.Attach(window.DispatcherQueue);

        _windows = Host.Services.GetService<DfuiWindowManager>();
        if (_windows is null)
            Host.Services.GetService<IDfuiThemeService>()?.AttachWindow(window);
        else
            _windows.AttachPrimary(window);
        _window = window;

        _onStarted = onWindowStarted is null ? null : token => onWindowStarted(window, token);
        _onHostStartFailed = onHostStartFailed is null ? null : ex => onHostStartFailed(window, ex);

        window.AppWindow.Closing += OnWindowClosing;
        var dispatcherQueue = window.DispatcherQueue;
        _hostStoppingRegistration = _hostStoppingToken.Register(() => ScheduleHostShutdown(dispatcherQueue));
        _windows?.PrepareActivation(window);
        window.Activate();
        _instance?.Attach(window);
        _ = RunStartupAsync();
        return window;
    }

    private void PreparePrimaryWindow()
    {
        if (_window is not null)
            throw new InvalidOperationException("The DFUI primary window has already been launched. Use the window manager for secondary windows.");
        if (!_initializedResources)
            InitializeResources();
    }

    /// <summary>
    /// Ensures <see cref="IHost"/> is started and invokes the configured window startup routine.
    /// </summary>
    public Task RunStartupAsync()
    {
        if (_shutdownToken.IsCancellationRequested || _hostStoppingToken.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            return Task.CompletedTask;
        if (_startupRoutine is { IsCompleted: false } running)
            return running;
        return _startupRoutine = RunStartupCoreAsync();
    }

    private async Task RunStartupCoreAsync()
    {
        try
        {
            _hostStart ??= Host.StartAsync(_shutdownToken);
            await _hostStart.ConfigureAwait(true);
            if (_onStarted is not null && !_hostStoppingToken.IsCancellationRequested && !_shutdownToken.IsCancellationRequested)
                await _onStarted(_shutdownToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (_shutdownToken.IsCancellationRequested || _hostStoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            _logger.LogError(error, "WinUI.DFUI host startup failed");
            _onHostStartFailed?.Invoke(error);
        }
    }

    private void ScheduleHostShutdown(DispatcherQueue dispatcher)
    {
        if (_shutdownToken.IsCancellationRequested || Volatile.Read(ref _disposed) != 0)
            return;

        // ApplicationStopping can run inline in Generic Host startup or shutdown.
        if (!dispatcher.TryEnqueue(() =>
        {
            if (!_shutdownToken.IsCancellationRequested && Volatile.Read(ref _disposed) == 0)
                _ = CloseAsync();
        }))
            _logger.LogWarning("Could not dispatch the DFUI host shutdown to the window thread");
    }

    private void OnWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_allowClose)
            return;
        args.Cancel = true;
        _ = CloseAsync();
    }

    /// <summary>Closes the hosted windows after draining preferences, audit and background services.</summary>
    public Task CloseAsync()
    {
        if (Volatile.Read(ref _shutdownRoutine) is { } shutdown)
            return shutdown;
        if (Volatile.Read(ref _disposed) != 0)
            return Task.CompletedTask;
        if (_window is { } primary && !primary.DispatcherQueue.HasThreadAccess)
            return Host.Services.GetRequiredService<IDfuiDispatcher>().EnqueueAsync(CloseAsync);

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (Interlocked.CompareExchange(ref _shutdownRoutine, completion.Task, null) is { } existing)
            return existing;
        _ = ShutdownCoreAsync(completion);
        return completion.Task;
    }

    private async Task ShutdownCoreAsync(TaskCompletionSource completion)
    {
        try
        {
            try { _closing.Cancel(); }
            catch (AggregateException error)
            {
                // Cancellation invokes consumer callbacks synchronously. Their faults must not skip the drain.
                _exceptions.Report(LogLevel.Error, error, "DfuiHostLifecycle.ShutdownCancellation");
            }
            var timeout = Host.Services.GetService<IOptions<DfuiHostOptions>>()?.Value.ShutdownTimeout
                ?? TimeSpan.FromSeconds(5);

            try { Host.Services.GetService<IDfuiShortcutService>()?.Stop(); }
            catch (Exception error) { _logger.LogWarning(error, "DFUI could not stop window shortcuts"); }
            _windows?.CloseSecondaryWindows();
            if (_windows is { } placementWindows)
            {
                try { await placementWindows.SavePlacementsBeforeShutdownAsync(timeout).ConfigureAwait(true); }
                catch (Exception error) { _logger.LogWarning(error, "DFUI could not persist the final window placements"); }
            }
            if (_window is { } primary)
                _windows?.DetachInput(primary);
            await SignOutBeforeShutdownAsync().ConfigureAwait(true);

            if (_hostStart is not null)
            {
                try { await _hostStart.ConfigureAwait(true); }
                catch (Exception error) { _logger.LogDebug(error, "Stop requested after the host did not start successfully"); }
            }
            if (_startupRoutine is { IsCompleted: false } startup)
            {
                try { await startup.WaitAsync(timeout).ConfigureAwait(true); }
                catch (TimeoutException error) { _logger.LogWarning(error, "A DFUI startup task exceeded the shutdown deadline"); }
            }
            await Host.StopAsync(timeout).ConfigureAwait(true);
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "WinUI.DFUI host shutdown encountered an error");
        }
        finally
        {
            // Closed can arrive after the service provider has been disposed. Release the window
            // attachments on the UI thread while their dependency instances are still usable.
            try
            {
                if (_windows is { } windows)
                    windows.DetachWindows();
                else if (_window is { } themedWindow)
                    Host.Services.GetService<IDfuiThemeService>()?.DetachWindow(themedWindow);
            }
            catch (Exception error)
            {
                _logger.LogWarning(error, "WinUI.DFUI could not detach window resources during shutdown");
            }

            BeginFinalShutdownLogging();
            try
            {
                await DisposeHostAsync(keepExceptionMonitor: true).ConfigureAwait(true);
            }
            catch (Exception error)
            {
                _exceptions.Report(LogLevel.Critical, error, "DfuiHostLifecycle.HostDisposal");
            }

            _allowClose = true;
            try
            {
                if (_window is { } window)
                {
                    window.AppWindow.Closing -= OnWindowClosing;
                    window.Close();
                }
            }
            catch (Exception error) { _exceptions.Report(LogLevel.Critical, error, "DfuiHostLifecycle.PrimaryWindowClose"); }
            finally
            {
                try { _exceptions.Dispose(); }
                catch (Exception error) { _exceptions.Report(LogLevel.Error, error, "DfuiHostLifecycle.ExceptionMonitorDisposal"); }
                _window = null;
                _windows = null;
                _onStarted = null;
                _onHostStartFailed = null;
                completion.TrySetResult();
            }
        }
    }

    private void BeginFinalShutdownLogging()
    {
        DfuiFileLoggerProvider? fileLog = null;
        try
        {
            var provider = Host.Services.GetServices<ILoggerProvider>().OfType<DfuiFileLoggerProvider>().FirstOrDefault();
            provider?.PrepareForShutdown();
            fileLog = provider;
        }
        catch (Exception error)
        {
            _exceptions.Report(LogLevel.Error, error, "DfuiHostLifecycle.PrepareShutdownLogging");
        }
        _exceptions.BeginFinalShutdown(fileLog);
    }

    public ValueTask DisposeAsync()
    {
        if (Volatile.Read(ref _shutdownRoutine) is { } shutdown)
            return new ValueTask(shutdown);
        return _window is not null ? new ValueTask(CloseAsync()) : DisposeHostAsync();
    }

    private async ValueTask DisposeHostAsync(bool keepExceptionMonitor = false)
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        try
        {
            _hostStoppingRegistration.Dispose();
            if (Host is IAsyncDisposable asyncDisposable)
                await asyncDisposable.DisposeAsync().ConfigureAwait(true);
            else
                Host.Dispose();
        }
        finally
        {
            try { _instance?.Dispose(); }
            finally
            {
                _closing.Dispose();
                if (!keepExceptionMonitor)
                    _exceptions.Dispose();
            }
        }
    }

    private async Task SignOutBeforeShutdownAsync()
    {
        try
        {
            switch (Host.Services.GetService<IDfuiAuthService>())
            {
                case DfuiAuthService builtIn:
                    await builtIn.CloseSessionAsync().ConfigureAwait(true);
                    break;
                case { } authService:
                    authService.SignOut();
                    break;
            }
        }
        catch (Exception error)
        {
            _logger.LogError(error, "WinUI.DFUI could not end the active session during shutdown");
        }
    }
}
