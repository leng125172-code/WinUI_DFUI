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

    public const string StageName = "DfuiStorage";
    public string Name => StageName;
    public int Order => 0;

    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new DfuiStartupProgress(0.25, DfuiStringCatalog.Core.Get("SettingsLoading")));
        var settings = await configStore.LoadAsync(cancellationToken).ConfigureAwait(false);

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

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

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
