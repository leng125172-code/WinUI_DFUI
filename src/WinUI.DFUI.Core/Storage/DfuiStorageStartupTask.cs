// ============================================================================
// 文件名称 / File Name   : DfuiStorageStartupTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 StorageStartupTask 中的启动过程。
//                          Handles startup sequencing in StorageStartupTask.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 StorageStartupTask 的数据边界。
//                          Coordinates data exchanged with StorageStartupTask in Storage.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using Windows.UI;

namespace WinUI.DFUI.Storage;

/// <summary>Initializes local preferences and persists theme and account selections.</summary>
internal sealed class DfuiStorageStartupTask(
    IDfuiConfigStore configStore,
    IDfuiThemeService themeService,
    IDfuiAuthService authService,
    IDfuiDispatcher dispatcher,
    IOptions<DfuiStorageOptions> storageOptions,
    ILogger<DfuiStorageStartupTask> logger) : IDfuiStartupTask, IHostedService, IDisposable
{
    private int _hooksAttached;
    private readonly object _preferenceGate = new();
    private CancellationTokenSource? _debounce;
    private ThemePreference? _pendingTheme;
    private Task _themeWrite = Task.CompletedTask;
    private Task _accountWrite = Task.CompletedTask;
    private bool _stopping;

    private sealed record ThemePreference(DfuiThemeMode Mode, string Accent);

    /// <summary>
    /// 供 DfuiStorageStartupTask 呈现 Stage Name，不作为持久化标识。
    /// <para>Presentation text for DfuiStorageStartupTask stage name. Do not use it as a persisted key.</para>
    /// </summary>
    public const string StageName = "DfuiStorage";
    /// <summary>
    /// 供 DfuiStorageStartupTask 呈现 Name，不作为持久化标识。
    /// <para>Presentation text for DfuiStorageStartupTask name. Do not use it as a persisted key.</para>
    /// </summary>
    public string Name => StageName;
    /// <summary>
    /// 由当前实例的 <c>0</c> 计算，读取时以 DfuiStorageStartupTask 的状态为准。
    /// <para>Derived from <c>0</c> in the current DfuiStorageStartupTask context.</para>
    /// </summary>
    public int Order => 0;

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiStorageStartupTask 中执行 Execute，等待 LoadAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in DfuiStorageStartupTask, awaiting LoadAsync before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new DfuiStartupProgress(0.25, DfuiStringCatalog.Core.Get("SettingsLoading")));
        var settings = await configStore.LoadAsync(cancellationToken).ConfigureAwait(false);

        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (dispatcher.IsAttached && !dispatcher.HasThreadAccess)
            await dispatcher.EnqueueAsync(() => Attach(settings)).ConfigureAwait(false);
        else
            Attach(settings);
        progress.Report(new DfuiStartupProgress(1.0, DfuiStringCatalog.Core.Get("SettingsReady")));
    }

    private void Attach(DfuiAppSettings settings)
    {
        if (Interlocked.Exchange(ref _hooksAttached, 1) != 0)
            return;

        if (storageOptions.Value.AutoPersistPreferences)
        {
            if (configStore is not DfuiJsonConfigStore { StartupSnapshotRead: true })
            {
                if (themeService.CurrentMode != settings.ThemeMode)
                    themeService.SetTheme(settings.ThemeMode);
                if (DfuiAppSettings.TryParseHex(settings.AccentColorHex, out var savedAccent) && savedAccent != themeService.AccentColor)
                    themeService.SetAccentColor(savedAccent);
            }
            themeService.ThemeChanged += OnThemeChanged;
            themeService.AccentColorChanged += OnAccentChanged;
        }

        if (storageOptions.Value is { AutoPersistPreferences: true, RememberLastSignedInAccount: true })
            authService.SessionChanged += OnSessionChanged;
    }

    private void OnThemeChanged(object? sender, ElementTheme theme) => QueueThemeWrite();

    private void OnAccentChanged(object? sender, Color color) => QueueThemeWrite();

    private void QueueThemeWrite()
    {
        var selected = new ThemePreference(themeService.CurrentMode, DfuiAppSettings.ToHex(themeService.AccentColor));
        lock (_preferenceGate)
        {
            if (_stopping || selected == _pendingTheme)
                return;

            // Reverting to the saved value should also cancel a pending intermediate preference.
            _pendingTheme = selected;
            _debounce?.Cancel();
            var delay = new CancellationTokenSource();
            _debounce = delay;
            _themeWrite = PersistThemeAfterDelayAsync(selected, delay);
        }
    }

    private async Task PersistThemeAfterDelayAsync(ThemePreference selected, CancellationTokenSource delay)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(300), delay.Token).ConfigureAwait(false);
            await PersistSafeAsync(settings =>
            {
                settings.ThemeMode = selected.Mode;
                settings.AccentColorHex = selected.Accent;
            }, delay.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (delay.IsCancellationRequested)
        {
        }
        finally
        {
            lock (_preferenceGate)
            {
                if (ReferenceEquals(_debounce, delay))
                {
                    _debounce = null;
                    _pendingTheme = null;
                }
            }
            delay.Dispose();
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        ThemePreference? pending;
        Task themeWrite;
        Task accountWrite;
        lock (_preferenceGate)
        {
            _stopping = true;
            pending = _pendingTheme;
            themeWrite = _themeWrite;
            accountWrite = _accountWrite;
            _debounce?.Cancel();
        }
        await themeWrite.ConfigureAwait(false);
        await accountWrite.ConfigureAwait(false);
        if (pending is { } latest)
        {
            await PersistSafeAsync(settings =>
            {
                settings.ThemeMode = latest.Mode;
                settings.AccentColorHex = latest.Accent;
            }).ConfigureAwait(false);
        }
        if (configStore is DfuiJsonConfigStore config)
            await config.WaitForPendingWritesAsync().ConfigureAwait(false);
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session)
    {
        if (session is null)
            return;
        lock (_preferenceGate)
        {
            if (!_stopping)
                _accountWrite = PersistSafeAsync(settings => settings.LastSignedInAccount = session.Account);
        }
    }

    private async Task PersistSafeAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default)
    {
        try
        {
            await configStore.UpdateAsync(mutate, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to persist DFUI preference update");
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
        if (Interlocked.Exchange(ref _hooksAttached, 0) == 0)
            return;
        lock (_preferenceGate)
            _debounce?.Cancel();
        themeService.ThemeChanged -= OnThemeChanged;
        themeService.AccentColorChanged -= OnAccentChanged;
        authService.SessionChanged -= OnSessionChanged;
    }
}
