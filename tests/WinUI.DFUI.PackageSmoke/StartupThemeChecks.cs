using System.Collections.Immutable;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    private void LaunchStartupThemeProbe(string report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(report)!);
        var store = (StartupThemeConfigStore)_lifecycle.GetRequiredService<IDfuiConfigStore>();
        var theme = _lifecycle.ThemeService;
        Require(store.Snapshot.ThemeMode == DfuiThemeMode.Light && theme.CurrentMode == DfuiThemeMode.Light,
            "The custom store and host must begin with unsaved defaults.");
        _lifecycle.InitializeResources(this);
        Require(store.Reads == 1 && theme.CurrentMode == DfuiThemeMode.Dark && theme.AccentColor == DfuiAccentPresets.ProtocolCyan,
            "The packed Core must use the custom startup snapshot before constructing the first window.");
        Require(_lifecycle.MainWindow is null && !_lifecycle.IsHostStarted, "The theme was restored after window/host startup.");
        var status = new TextBlock { Text = "Custom startup theme restored before first window", FontSize = 22, TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(status, "StartupThemeStatus");
        var details = new TextBlock { Text = "Saved: Dark / #FF00D9F5; default: Light. Startup reads: 1.", TextWrapping = TextWrapping.Wrap };
        var verify = new Button { Content = "Verify startup theme", IsEnabled = false };
        AutomationProperties.SetAutomationId(verify, "StartupThemeVerify");
        var toggle = new ToggleSwitch { Header = "Native accent sample", IsOn = true };
        var root = (StackPanel)Microsoft.UI.Xaml.Markup.XamlReader.Load(
            "<StackPanel xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Padding='24' Spacing='16' Background='{ThemeResource ApplicationPageBackgroundThemeBrush}' />");
        root.Children.Add(status); root.Children.Add(details); root.Children.Add(toggle); root.Children.Add(verify);
        var window = new Window { Title = "DFUI Custom Startup Theme", Content = root };
        string? firstTheme = null;
        root.Loaded += (_, _) => firstTheme ??= root.ActualTheme.ToString();
        _lifecycle.LaunchWindow(window, onWindowStarted: (_, _) =>
        {
            verify.IsEnabled = true;
            verify.Click += (_, _) =>
            {
                try
                {
                    _lifecycle.InitializeResources(this);
                    Require(store.Reads == 1 && firstTheme == "Dark" && root.ActualTheme == ElementTheme.Dark,
                        "The first loaded root did not inherit the custom saved theme or startup was reread.");
                    Require(theme.AccentColor == DfuiAccentPresets.ProtocolCyan && _lifecycle.IsHostStarted,
                        "Starting background services changed the saved accent or did not finish.");
                    WriteReport(report, new { Result = "PASS", CustomStore = true, BeforeWindow = true, FirstLoadedTheme = firstTheme,
                        StartupReads = store.Reads, Theme = theme.CurrentMode.ToString(), Accent = DfuiAppSettings.ToHex(theme.AccentColor),
                        RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new Windows.UI.ViewManagement.AccessibilitySettings().HighContrast });
                    status.Text = "CUSTOM STARTUP THEME PASSED";
                    verify.IsEnabled = false;
                }
                catch (Exception error)
                {
                    WriteReport(report, new { Result = "FAIL", Error = error.ToString() });
                    status.Text = "CUSTOM STARTUP THEME FAILED"; details.Text = error.Message;
                }
            };
            WriteReport(report, new { Result = "READY", CustomStore = true, BeforeWindow = true, StartupReads = store.Reads });
            return Task.CompletedTask;
        });
    }
}

// Real external implementation: compiles using only the packed public Core API.
internal sealed class StartupThemeConfigStore : IDfuiConfigStore
{
    private DfuiAppSettingsSnapshot _snapshot = SnapshotFor(DfuiThemeMode.Light, "#FFFFF044");
    private int _reads;
    public int Reads => Volatile.Read(ref _reads);
    public string FilePath => "unused-custom-startup-config";
    public DfuiAppSettingsSnapshot Snapshot => Volatile.Read(ref _snapshot);
    public DfuiAppSettings Current => new() { ThemeMode = Snapshot.ThemeMode, AccentColorHex = Snapshot.AccentColorHex };
    public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
    public DfuiAppSettingsSnapshot ReadStartupSnapshot()
    {
        Interlocked.Increment(ref _reads);
        var saved = SnapshotFor(DfuiThemeMode.Dark, "#FF00D9F5");
        Volatile.Write(ref _snapshot, saved);
        return saved;
    }
    public Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Current);
    public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public T GetSection<T>(string key, T defaultValue) => defaultValue;
    public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    private static DfuiAppSettingsSnapshot SnapshotFor(DfuiThemeMode mode, string accent) =>
        new(1, mode, accent, false, null, ImmutableDictionary<string, JsonElement>.Empty, ImmutableDictionary<string, JsonElement>.Empty);
}
