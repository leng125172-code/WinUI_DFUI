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
    private readonly ILogger<SettingsPage> _logger;
    private bool _syncing;
    private bool _benchmarkRunning;
    private int _storageDisplayVersion;

    public SettingsPage(
        IDfuiThemeService themeService,
        IDfuiAuthService authService,
        IDfuiAuthorizationService authorization,
        IDfuiConfigStore configStore,
        IDfuiSqliteStore sqliteStore,
        IDfuiAuditStore auditStore,
        IDfuiWindowManager windows,
        ILogger<SettingsPage> logger)
    {
        _themeService = themeService;
        _authService = authService;
        _authorization = authorization;
        _configStore = configStore;
        _sqliteStore = sqliteStore;
        _auditStore = auditStore;
        _windows = windows;
        _logger = logger;
        InitializeComponent();

        var version = typeof(IndustrialNavigationRail).Assembly.GetName().Version?.ToString(3) ?? "—";
        VersionBadge.Label = $"v{version}";
        ConfigPathLabel.Text = $"CONFIG // {_configStore.FilePath}";
        SqlitePathLabel.Text = $"SQLITE // {_sqliteStore.DatabasePath}";

        SyncThemeSelector();
        UpdateAccentBorders(_themeService.AccentColor);
        Loaded += OnPageLoaded;
        Unloaded += OnPageUnloaded;
        ActualThemeChanged += (_, _) => UpdateAccentBorders(_themeService.AccentColor);
    }

    private void OnPageLoaded(object sender, RoutedEventArgs args)
    {
        _authService.SessionChanged += OnSessionChanged;
        _ = RefreshStorageStatsAsync();
    }

    private void OnPageUnloaded(object sender, RoutedEventArgs args)
    {
        _authService.SessionChanged -= OnSessionChanged;
    }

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
        _auditStore.EnqueueAudit(acct, role, "ThemeChanged", "Settings", $"切换主题为 {mode}");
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
        _auditStore.EnqueueAudit(acct, role, "AccentChanged", "Settings", $"切换主题色为 {DfuiAppSettings.ToHex(color)}");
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
            ConfigStatusText.Text = $"已原子保存 ({DateTime.Now:HH:mm:ss})";
        }
        catch (Exception error)
        {
            _logger.LogError(error, "Could not save workbench settings");
            ConfigStatusText.Text = "偏好保存失败";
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
                SqliteStatsText.Text = $"{stats.JournalMode.ToUpperInvariant()} · 遥测 {stats.TelemetryRowCount} 条 · 审计 {stats.AuditRowCount} 条 · {sizeKb:F0} KB";

            var audits = await _auditStore.QueryRecentAuditAsync(5);
            AuditPreviewText.Text = audits.Count == 0
                ? "暂无审计记录"
                : string.Join("\n", audits.Select(a =>
                    $"[{a.TimestampUtc.ToLocalTime():HH:mm:ss}] {a.Account} ({a.Role}) · {a.Action} · {a.Detail}"));
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not refresh workbench storage statistics");
            if (!_benchmarkRunning && displayVersion == _storageDisplayVersion)
                SqliteStatsText.Text = "存储统计不可用";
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

        EngineerParamButton.Content = "已触发参数校准";
        _auditStore.EnqueueAudit(session.Account, session.Role.ToString(), "CalibrateLine", "AssemblyLine-A", "触发工程师工艺参数校准");
    }
}
