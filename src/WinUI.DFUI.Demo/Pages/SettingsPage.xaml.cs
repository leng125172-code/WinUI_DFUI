using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Demo.Localization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;
using Windows.UI;
using WinUI.DFUI.Dialogs;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// DI-injected WinUI 3 Gallery–style Settings page showcasing global theme/accent switching,
/// role-based Access control, atomic JSON config persistence, and high-performance WAL SQLite diagnostics.
/// </summary>
public sealed partial class SettingsPage : Page, IWorkbenchPage
{
    private readonly IDfuiThemeService _themeService;
    private readonly IDfuiAuthService _authService;
    private readonly IDfuiAuthorizationService _authorization;
    private readonly IDfuiConfigStore _configStore;
    private readonly IDfuiSqliteStore _sqliteStore;
    private readonly IDfuiAuditStore _auditStore;
    private readonly IDfuiWindowManager _windows;
    private readonly DemoBackdropService _backdrop;
    private readonly ILogger<SettingsPage> _logger;
    // XAML's initial selection must not overwrite the active application theme.
    private bool _syncing = true;
    private bool _syncingBackdrop = true;
    private bool _backdropSaveFailed;
    private bool _benchmarkRunning;
    private readonly IDfuiDiagnosticsBundleService _diagnostics;
    private CancellationTokenSource? _diagnosticsLifetime;
    private bool _exporting;
    private int _storageDisplayVersion;

    public SettingsPage(
        IDfuiThemeService themeService,
        IDfuiAuthService authService,
        IDfuiAuthorizationService authorization,
        IDfuiConfigStore configStore,
        IDfuiSqliteStore sqliteStore,
        IDfuiAuditStore auditStore,
        IDfuiWindowManager windows,
        DemoBackdropService backdrop,
        IDfuiDiagnosticsBundleService diagnostics,
        ILogger<SettingsPage> logger)
    {
        _themeService = themeService;
        _authService = authService;
        _authorization = authorization;
        _configStore = configStore;
        _sqliteStore = sqliteStore;
        _auditStore = auditStore;
        _windows = windows;
        _backdrop = backdrop;
        _diagnostics = diagnostics;
        _logger = logger;
        InitializeComponent();

        var version = typeof(IndustrialNavigationRail).Assembly.GetName().Version?.ToString(3) ?? "—";
        VersionBadge.Label = $"v{version}";
        ConfigPathLabel.Text = $"CONFIG // {_configStore.FilePath}";
        SqlitePathLabel.Text = $"SQLITE // {_sqliteStore.DatabasePath}";

        SyncThemeSelector();
        SyncBackdropSelector();
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(BackdropSelector, DemoText.Get("BackdropSelectorName"));
        RenderBackdropStatus();
        UpdateAccentBorders(_themeService.AccentColor);
        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
        ActualThemeChanged += (_, _) => UpdateAccentBorders(_themeService.AccentColor);
    }

    private void OnPageLoaded(object sender, RoutedEventArgs args)
    {
        SyncThemeSelector();
        SyncBackdropSelector();
        RenderBackdropStatus();
        _backdrop.Changed += OnBackdropStateChanged;
        UpdateAccentBorders(_themeService.AccentColor);
        _diagnosticsLifetime?.Cancel(); _diagnosticsLifetime?.Dispose(); _diagnosticsLifetime = new();
        _exporting = false; DiagnosticsExportButton.IsEnabled = true;
        _authService.SessionChanged += OnSessionChanged;
        _ = RefreshStorageStatsAsync();
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs args)
    {
        _diagnosticsLifetime?.Cancel(); _diagnosticsLifetime?.Dispose(); _diagnosticsLifetime = null;
        _authService.SessionChanged -= OnSessionChanged;
        _backdrop.Changed -= OnBackdropStateChanged;
    }

    private async void OnExportDiagnosticsClick(object sender, RoutedEventArgs args)
    {
        if (_exporting || _diagnosticsLifetime is not { } page) return;
        var window = DfuiDialogs.FindWindowContext(this);
        if (window is null) return;
        _exporting = true; DiagnosticsExportButton.IsEnabled = false;
        DfuiDiagnosticsBundleResult? result = null;
        try
        {
            if (XamlRoot is not { } root) return;
            var context = new DfuiDiagnosticsContext { RasterizationScale = root.RasterizationScale, IsHighContrast = new AccessibilitySettings().HighContrast };
            var picked = await window.PickAsync(new() { Kind = DfuiFilePickerKind.SaveFilePath, Extensions = [".zip"],
                SuggestedFileName = "dfui-support-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".zip",
                FileTypeDescription = DemoText.Get("DiagnosticsZipType") }, page.Token);
            if (!ReferenceEquals(page, _diagnosticsLifetime)) return;
            if (picked.Status != DfuiDialogStatus.Accepted)
            { DiagnosticsExportStatus.Text = DemoText.Get(picked.Status == DfuiDialogStatus.Dismissed ? "DiagnosticsExportCancelled" : "DiagnosticsExportNotStarted"); return; }
            var status = await window.RunBusyAsync(new() { Title = DemoText.Get("DiagnosticsBusyTitle"), Message = DemoText.Get("DiagnosticsBusyMessage") },
                async token => { result = await _diagnostics.ExportAsync(picked.Paths[0], context, overwrite: true, cancellationToken: token).ConfigureAwait(false); }, page.Token);
            if (!ReferenceEquals(page, _diagnosticsLifetime)) return;
            DiagnosticsExportStatus.Text = result is null ? DemoText.Get(status == DfuiDialogStatus.Dismissed ? "DiagnosticsExportCancelled" : "DiagnosticsExportNotStarted") : FormatDiagnosticsResult(result);
        }
        catch (OperationCanceledException)
        { if (ReferenceEquals(page, _diagnosticsLifetime)) DiagnosticsExportStatus.Text = result is null ? DemoText.Get("DiagnosticsExportCancelled") : FormatDiagnosticsResult(result); }
        catch (Exception error)
        {
            _logger.LogError(error, "Support bundle export failed");
            if (ReferenceEquals(page, _diagnosticsLifetime)) DiagnosticsExportStatus.Text = result is null ? DemoText.Get("DiagnosticsExportFailed") : FormatDiagnosticsResult(result);
        }
        finally { if (ReferenceEquals(page, _diagnosticsLifetime)) { _exporting = false; DiagnosticsExportButton.IsEnabled = true; } }
    }
    private static string FormatDiagnosticsResult(DfuiDiagnosticsBundleResult result) => string.Format(System.Globalization.CultureInfo.CurrentCulture,
        DemoText.Get(result.Warnings.Count == 0 ? "DiagnosticsExportCompleted" : "DiagnosticsExportPartial"), result.EntryCount, result.Warnings.Count, result.FilePath);

    public event EventHandler<bool>? PinRailToggled;
    public event EventHandler? ReplayStartupRequested;
    public event EventHandler? LockRequested;

    public void SetViewportWidth(double width) => SettingsWrap.Padding = IWorkbenchPage.PaddingFor(width);

    public void ScrollToTop()
    {
        SettingsScroll.UpdateLayout();
        SettingsScroll.ChangeView(null, 0, null, disableAnimation: true);
    }

    public void SyncPinState(bool isPinned)
    {
        _syncing = true;
        try { PinRailSwitch.IsOn = isPinned; }
        finally { _syncing = false; }
    }

    private void SyncThemeSelector()
    {
        _syncing = true;
        try
        {
            ThemeSelector.SelectedIndex = _themeService.CurrentMode switch
            {
                DfuiThemeMode.Dark => 1,
                DfuiThemeMode.System => 2,
                _ => 0
            };
        }
        finally { _syncing = false; }
    }

    private void SyncBackdropSelector()
    {
        _syncingBackdrop = true;
        try { BackdropSelector.SelectedIndex = (int)_backdrop.RequestedMode; }
        finally { _syncingBackdrop = false; }
    }

    private void OnBackdropStateChanged(object? sender, EventArgs args) => RenderBackdropStatus();

    private void RenderBackdropStatus()
    {
        string key = _backdrop.HighContrastOverride ? "BackdropHighContrast" :
            _backdrop.RequestedMode switch
            {
                DemoBackdropMode.Default => "BackdropDefaultActive",
                DemoBackdropMode.Mica when _backdrop.AppliedMode == DemoBackdropMode.Mica => "BackdropMicaRequested",
                DemoBackdropMode.Mica when _backdrop.AppliedMode == DemoBackdropMode.Acrylic => "BackdropMicaFallbackAcrylic",
                DemoBackdropMode.Acrylic when _backdrop.AppliedMode == DemoBackdropMode.Acrylic => "BackdropAcrylicRequested",
                _ => "BackdropUnavailable"
            };
        BackdropStatusText.Text = DemoText.Get(key) + (_backdropSaveFailed ? " " + DemoText.Get("BackdropSaveFailed") : "");
    }

    private async void OnBackdropChanged(object sender, SelectionChangedEventArgs args)
    {
        if (_syncingBackdrop || BackdropSelector.SelectedIndex < 0) return;
        _backdropSaveFailed = false;
        try { await _backdrop.SelectAsync((DemoBackdropMode)BackdropSelector.SelectedIndex); }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not save the Demo window backdrop preference");
            _backdropSaveFailed = true;
        }
        RenderBackdropStatus();
    }

    private void OnSessionChanged(object? sender, DfuiUserSession? session) => _ = RefreshStorageStatsAsync();

    private void OnThemeChanged(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || ThemeSelector is null)
            return;
        var mode = ThemeSelector.SelectedIndex switch
        {
            1 => DfuiThemeMode.Dark,
            2 => DfuiThemeMode.System,
            _ => DfuiThemeMode.Light
        };
        _themeService.SetTheme(mode);
        var acct = _authService.CurrentSession?.Account ?? "system";
        var role = _authService.CurrentSession?.Role.ToString() ?? "None";
        _auditStore.EnqueueAudit(acct, role, "ThemeChanged", "Settings", string.Format(
            System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("SettingsAuditThemeChanged"), mode));
    }

    private void OnAccentClicked(object sender, RoutedEventArgs args)
    {
        if (sender is not Button { Tag: string tag })
            return;
        Color color = tag switch
        {
            "Orange" => DfuiAccentPresets.SafetyOrange,
            "Cyan" => DfuiAccentPresets.ProtocolCyan,
            "Green" => DfuiAccentPresets.PrecisionGreen,
            "Blue" => DfuiAccentPresets.CobaltBlue,
            _ => DfuiAccentPresets.SignalYellow
        };
        _themeService.SetAccentColor(color);
        UpdateAccentBorders(color);
        var acct = _authService.CurrentSession?.Account ?? "system";
        var role = _authService.CurrentSession?.Role.ToString() ?? "None";
        _auditStore.EnqueueAudit(acct, role, "AccentChanged", "Settings", string.Format(
            System.Globalization.CultureInfo.CurrentCulture, DemoText.Get("SettingsAuditAccentChanged"), DfuiAppSettings.ToHex(color)));
    }

    private void UpdateAccentBorders(Color active)
    {
        var activeBrush = DfuiThemeResources.GetBrush(this, "DfInk");
        var idleBrush = DfuiThemeResources.GetBrush(this, "DfLineStrong");
        (Button btn, Color preset)[] swatches =
        [
            (AccentYellow, DfuiAccentPresets.SignalYellow),
            (AccentOrange, DfuiAccentPresets.SafetyOrange),
            (AccentCyan, DfuiAccentPresets.ProtocolCyan),
            (AccentGreen, DfuiAccentPresets.PrecisionGreen),
            (AccentBlue, DfuiAccentPresets.CobaltBlue)
        ];
        foreach (var (btn, preset) in swatches)
        {
            bool selected = preset == active;
            btn.BorderThickness = new Thickness(selected ? 2 : 1);
            btn.BorderBrush = selected ? activeBrush : idleBrush;
        }
    }

    private async void OnSaveConfigClick(object sender, RoutedEventArgs args)
    {
        try
        {
            await _configStore.SaveAsync();
            ConfigStatusText.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                DemoText.Get("SettingsConfigSaved"), DateTime.Now);
        }
        catch (Exception error)
        {
            _logger.LogError(error, "Could not save workbench settings");
            ConfigStatusText.Text = DemoText.Get("SettingsConfigSaveFailed");
        }
    }

    private async void OnSqliteBenchmarkClick(object sender, RoutedEventArgs args)
    {
        if (_benchmarkRunning) return;
        _benchmarkRunning = true;
        _storageDisplayVersion++;
        SqliteBenchmarkButton.IsEnabled = false;
        SqliteBenchmarkProgress.Visibility = Visibility.Visible;
        SqliteBenchmarkProgress.IsActive = true;
        SqliteStatsText.Text = DemoText.Get("SettingsSqliteRunning");
        var account = _authService.CurrentSession?.Account ?? "system";
        var role = _authService.CurrentSession?.Role.ToString() ?? "None";
        try
        {
            // Keep audit submission and synchronous file logging off the UI thread too.
            var result = await Task.Run(async () =>
            {
                try
                {
                    var measured = await DfuiSqliteBenchmark.RunAsync(5_000).ConfigureAwait(false);
                    _auditStore.EnqueueAudit(account, role, "SqliteBenchmark", "TemporaryDatabase",
                        $"{measured.RowCount} rows; transaction {measured.ElapsedMilliseconds:F1} ms; total {measured.TotalElapsedMilliseconds:F1} ms");
                    return measured;
                }
                catch (Exception error)
                {
                    _logger.LogError(error, "Workbench SQLite benchmark failed");
                    throw;
                }
            });
            SqliteStatsText.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                DemoText.Get("SettingsSqliteResult"), result.JournalMode.ToUpperInvariant(), result.RowCount,
                result.ElapsedMilliseconds, result.TotalElapsedMilliseconds);
        }
        catch (Exception)
        {
            SqliteStatsText.Text = DemoText.Get("SettingsSqliteFailed");
        }
        finally
        {
            _benchmarkRunning = false;
            SqliteBenchmarkProgress.IsActive = false;
            SqliteBenchmarkProgress.Visibility = Visibility.Collapsed;
            SqliteBenchmarkButton.IsEnabled = true;
        }
    }

    private async void OnRefreshStorageClick(object sender, RoutedEventArgs args) => await RefreshStorageStatsAsync();

    private async Task RefreshStorageStatsAsync()
    {
        int displayVersion = _storageDisplayVersion;
        try
        {
            await _sqliteStore.FlushAsync();
            var stats = await _sqliteStore.GetStatsAsync();
            double sizeKb = stats.FileSizeBytes / 1024.0;
            if (!_benchmarkRunning && displayVersion == _storageDisplayVersion)
                SqliteStatsText.Text = string.Format(System.Globalization.CultureInfo.CurrentCulture,
                    DemoText.Get("SettingsStorageStats"), stats.JournalMode.ToUpperInvariant(),
                    stats.TelemetryRowCount, stats.AuditRowCount, sizeKb);

            var audits = await _auditStore.QueryRecentAuditAsync(5);
            AuditPreviewText.Text = audits.Count == 0
                ? DemoText.Get("SettingsAuditEmpty.Text")
                : string.Join("\n", audits.Select(a =>
                    $"[{a.TimestampUtc.ToLocalTime():HH:mm:ss}] {a.Account} ({a.Role}) · {a.Action} · {a.Detail}"));
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not refresh workbench storage statistics");
            if (!_benchmarkRunning && displayVersion == _storageDisplayVersion)
                SqliteStatsText.Text = DemoText.Get("SettingsStorageUnavailable");
        }
    }

    private void OnPinRailToggled(object sender, RoutedEventArgs args)
    {
        if (!_syncing)
            PinRailToggled?.Invoke(this, PinRailSwitch.IsOn);
    }

    private void OnOpenTelemetryWindow(object sender, RoutedEventArgs args)
    {
        if (_authService.HasRole(DfuiRole.Operator))
            _windows.OpenSecondary<TelemetryWindow>("telemetry");
    }

    private void OnReplayClick(object sender, RoutedEventArgs args) =>
        ReplayStartupRequested?.Invoke(this, EventArgs.Empty);

    private void OnLockClick(object sender, RoutedEventArgs args) =>
        LockRequested?.Invoke(this, EventArgs.Empty);

    private void OnEngineerCalibrateClick(object sender, RoutedEventArgs args)
    {
        if (_authService.CurrentSession is not { } session
            || DataContext is not SettingsViewModel { CanCalibrateLine: true }
            || !_authorization.IsAuthorized(DfuiRole.Engineer, "Recipe.Edit"))
            return;

        bool recorded = _auditStore.EnqueueAudit(session.Account, session.Role.ToString(), "SimulatedCalibration", "DemoLine-A",
            DemoText.Get("SettingsAuditCalibrationDetail"));
        EngineerParamButton.Content = DemoText.Get(recorded ? "SettingsCalibrationRecorded" : "SettingsCalibrationFailed");
    }
}
