// ============================================================================
// 文件名称 / File Name   : DfuiHostLifecycle.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 HostLifecycle 中的宿主服务与生命周期。
//                          Handles host service lifetime in HostLifecycle.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostLifecycle 的数据边界。
//                          Coordinates data exchanged with HostLifecycle in Hosting.
// 关键约束 / Constraints : 按作用域持有依赖，退出时等待所属任务结束。
//                          Keep dependencies within their scope and drain owned work on shutdown.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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
/// 处理 HostLifecycle 中的宿主服务与生命周期。
/// <para>Manages the Microsoft Generic Host (<see cref="IHost"/>) lifecycle bound to a WinUI 3 main <see cref="Window"/>. Automatically initializes DFUI theme resources, attaches <see cref="IDfuiThemeService"/> and <see cref="IDfuiDispatcher"/>, starts the host, and performs graceful shutdown on window close.</para>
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

    /// <summary>
    /// 为 DfuiHostLifecycle 绑定本次使用的依赖与初始条件（host, application）。
    /// <para>Initializes DfuiHostLifecycle with the supplied host, application context.</para>
    /// </summary>
    /// <param name="host">用于初始化 Host 的 IHost 值。不可为空。 / IHost value used to initialize Host. Required.</param>
    /// <param name="application">传给 DfuiExceptionMonitor 的 Application? 输入。省略时为 <c>null</c>。 / Application? input to DfuiExceptionMonitor. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// 为 DfuiHostLifecycle 约定 Use Fatal Error Page 的调用边界，依据宿主服务与生命周期的当前状态处理。
    /// <para>Optionally shows a terminal error surface for an unhandled WinUI exception.</para>
    /// </summary>
    /// <param name="showPage">本次调用使用的 showPage 委托，由调用方提供。不可为空。 / Caller-provided delegate for show page. Required.</param>
    /// <returns>供调用方继续处理的 DfuiHostLifecycle 结果。 / DfuiHostLifecycle result for the caller of use fatal error page.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
    /// 在 DfuiHostLifecycle 中调度 Use Single Instance，调用方需要观察异步结果及异常。
    /// <para>Claims the application's Windows App SDK activation key before creating the main window. A false result means activation was redirected and the caller should exit.</para>
    /// </summary>
    /// <param name="key">传给 DfuiSingleInstance 的 string? 输入。不可为空。省略时为 <c>null</c>。 / string? input to DfuiSingleInstance. Required. Defaults to <c>null</c>.</param>
    /// <returns>异步完成后提供 UseSingleInstance 的处理结果。 / Await for the result of use single instance.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_initializedResources || _window is not null</c>。 / Rejected when a guard holds, including <c>_initializedResources || _window is not null</c>.</exception>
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

    /// <summary>
    /// 在 DfuiHostLifecycle 的 Activation Redirected 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>A redirected launch, protocol or file activation, delivered on the main window UI thread.</para>
    /// </summary>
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
    /// DfuiHostLifecycle 处理 Initialize Resources 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Ensures registered theme resources and the initial global accent color are loaded. Must be called on the WinUI UI thread (e.g., inside <c>OnLaunched</c>) before creating windows.</para>
    /// </summary>
    /// <param name="application">传给 EnsureResourcesLoaded 的 Application? 输入。省略时为 <c>null</c>。 / Application? input to EnsureResourcesLoaded. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 DfuiHostLifecycle 结果。 / DfuiHostLifecycle result for the caller of initialize resources.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_instanceClaim is { } claim &amp;&amp; (!claim.IsCompletedSuccessfully || !claim.Result)</c>。 / Rejected when a guard holds, including <c>_instanceClaim is { } claim &amp;&amp; (!claim.IsCompletedSuccessfully || !claim.Result)</c>.</exception>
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
        if (Host.Services.GetService<IOptions<DfuiStorageOptions>>()?.Value is not { AutoPersistPreferences: true } ||
            Host.Services.GetService<IDfuiConfigStore>() is not { } config)
            return;
        try
        {
            var saved = config.ReadStartupSnapshot();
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

    /// <summary>
    /// 供 DfuiHostLifecycle 处理宿主服务与生命周期时使用的 Host，按 IHost 契约传递。
    /// <para>Carries host as IHost for host service lifetime in DfuiHostLifecycle.</para>
    /// </summary>
    public IHost Host { get; }
    /// <summary>
    /// 由当前实例的 <c>_window</c> 计算，读取时以 DfuiHostLifecycle 的状态为准。
    /// <para>Derived from <c>_window</c> in the current DfuiHostLifecycle context.</para>
    /// </summary>
    public Window? MainWindow => _window;
    /// <summary>
    /// 由当前实例的 <c>_shutdownToken</c> 计算，读取时以 DfuiHostLifecycle 的状态为准。
    /// <para>Derived from <c>_shutdownToken</c> in the current DfuiHostLifecycle context.</para>
    /// </summary>
    public CancellationToken ShutdownToken => _shutdownToken;
    /// <summary>
    /// 供 DfuiHostLifecycle 在处理 Is Host Started 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is host started in DfuiHostLifecycle. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsHostStarted => _hostStart is { IsCompletedSuccessfully: true };
    /// <summary>
    /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;IDfuiThemeService&gt;()</c> 计算，读取时以 DfuiHostLifecycle 的状态为准。
    /// <para>Derived from <c>Host.Services.GetRequiredService&lt;IDfuiThemeService&gt;()</c> in the current DfuiHostLifecycle context.</para>
    /// </summary>
    public IDfuiThemeService ThemeService => Host.Services.GetRequiredService<IDfuiThemeService>();
    /// <summary>
    /// 由当前实例的 <c>Host.Services.GetRequiredService&lt;IDfuiWindowManager&gt;()</c> 计算，读取时以 DfuiHostLifecycle 的状态为准。
    /// <para>Derived from <c>Host.Services.GetRequiredService&lt;IDfuiWindowManager&gt;()</c> in the current DfuiHostLifecycle context.</para>
    /// </summary>
    public IDfuiWindowManager WindowManager => Host.Services.GetRequiredService<IDfuiWindowManager>();

    /// <summary>
    /// 为 DfuiHostLifecycle 约定 Get Required Service 的调用边界，依据宿主服务与生命周期的当前状态处理。
    /// <para>Defines the get required service operation for host service lifetime within DfuiHostLifecycle.</para>
    /// </summary>
    /// <typeparam name="T">约束 GetRequiredService 所用的 T 类型。 / Type used for the T contract in GetRequiredService.</typeparam>
    /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get required service.</returns>
    public T GetRequiredService<T>() where T : notnull => Host.Services.GetRequiredService<T>();

    /// <summary>
    /// 为 DfuiHostLifecycle 约定 Get Service 的调用边界，依据宿主服务与生命周期的当前状态处理。
    /// <para>Defines the get service operation for host service lifetime within DfuiHostLifecycle.</para>
    /// </summary>
    /// <typeparam name="T">约束 GetService 所用的 T 类型。 / Type used for the T contract in GetService.</typeparam>
    /// <returns>可用时返回 T，否则为空。 / A T when available, otherwise null.</returns>
    public T? GetService<T>() where T : class => Host.Services.GetService<T>();

    /// <summary>
    /// DfuiHostLifecycle 处理 Use Theme 时使用 SetTheme，结果受本次调用上下文约束。
    /// <para>Updates global theme mode across all attached windows and DI-created pages.</para>
    /// </summary>
    /// <param name="mode">传给 SetTheme 的 DfuiThemeMode 输入。 / DfuiThemeMode input to SetTheme.</param>
    /// <returns>供调用方继续处理的 DfuiHostLifecycle 结果。 / DfuiHostLifecycle result for the caller of use theme.</returns>
    public DfuiHostLifecycle UseTheme(DfuiThemeMode mode)
    {
        ThemeService.SetTheme(mode);
        return this;
    }

    /// <summary>
    /// DfuiHostLifecycle 处理 Use Accent Color 时使用 SetAccentColor，结果受本次调用上下文约束。
    /// <para>Updates global accent color across all DFUI controls and theme dictionaries.</para>
    /// </summary>
    /// <param name="accentColor">传给 SetAccentColor 的 Color 输入。 / Color input to SetAccentColor.</param>
    /// <returns>供调用方继续处理的 DfuiHostLifecycle 结果。 / DfuiHostLifecycle result for the caller of use accent color.</returns>
    public DfuiHostLifecycle UseAccentColor(Color accentColor)
    {
        ThemeService.SetAccentColor(accentColor);
        return this;
    }

    /// <summary>
    /// DfuiHostLifecycle 处理 Launch Window 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Resolves <typeparamref name="TWindow"/> from <see cref="Host"/>, automatically initializes DFUI resources &amp; theme, activates the window, starts <see cref="IHost"/>, and wires graceful shutdown.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 LaunchWindow 所用的 TWindow 类型。 / Type used for the TWindow contract in LaunchWindow.</typeparam>
    /// <param name="onWindowStarted">传播取消请求，不代表底层工作已结束。省略时为 <c>null</c>。 / Requests cancellation without certifying completion. Defaults to <c>null</c>.</param>
    /// <param name="onHostStartFailed">本次调用使用的 onHostStartFailed 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for on host start failed. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of launch window.</returns>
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

    /// <summary>
    /// 在 DfuiHostLifecycle 中执行 Launch Window，等待 LoadPlacementsAsync 返回后再继续后续处理。
    /// <para>Loads placement preferences in the background before creating and activating the primary window.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 LaunchWindowAsync 所用的 TWindow 类型。 / Type used for the TWindow contract in LaunchWindowAsync.</typeparam>
    /// <param name="onWindowStarted">传播取消请求，不代表底层工作已结束。省略时为 <c>null</c>。 / Requests cancellation without certifying completion. Defaults to <c>null</c>.</param>
    /// <param name="onHostStartFailed">本次调用使用的 onHostStartFailed 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for on host start failed. Defaults to <c>null</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 LaunchWindowAsync 的处理结果。 / Await for the result of launch window.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 LaunchWindowAsync 所要求的操作。 / The current state prevents completion of launch window async.</exception>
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
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (queue.HasThreadAccess)
            Launch();
        else if (!queue.TryEnqueue(Launch))
            completion.TrySetException(new InvalidOperationException("The primary window dispatcher is unavailable."));
        return await completion.Task.ConfigureAwait(false);
    }

    /// <summary>
    /// DfuiHostLifecycle 处理 Launch Window 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Attaches an existing/passed-in <paramref name="window"/> instance, automatically initializes DFUI resources &amp; theme, activates the window, starts <see cref="IHost"/>, and wires graceful shutdown.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 LaunchWindow 所用的 TWindow 类型。 / Type used for the TWindow contract in LaunchWindow.</typeparam>
    /// <param name="window">持有本次界面上下文的窗口。不可为空。 / Window owning the current UI context. Required.</param>
    /// <param name="onWindowStarted">传播取消请求，不代表底层工作已结束。省略时为 <c>null</c>。 / Requests cancellation without certifying completion. Defaults to <c>null</c>.</param>
    /// <param name="onHostStartFailed">本次调用使用的 onHostStartFailed 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for on host start failed. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of launch window.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
    /// 在 DfuiHostLifecycle 中调度 Run Startup，调用方需要观察异步结果及异常。
    /// <para>Ensures <see cref="IHost"/> is started and invokes the configured window startup routine.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 结束当前通道的使用，保留关闭结果供所有者核对。
    /// <para>Closes the hosted windows after draining preferences, audit and background services.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public ValueTask DisposeAsync()
    {
        if (Volatile.Read(ref _shutdownRoutine) is { } shutdown)
            return new ValueTask(shutdown);
        return _window is not null ? new ValueTask(CloseAsync()) : DisposeHostAsync();
    }

    private async ValueTask DisposeHostAsync(bool keepExceptionMonitor = false)
    {
        // [AI-Note] 并发退出只允许一个调用方执行清理。
        // [AI-Note] Allow only one caller to perform cleanup during concurrent shutdown.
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
