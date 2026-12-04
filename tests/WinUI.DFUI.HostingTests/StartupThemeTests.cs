using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Windows.UI;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class StartupThemeTests
{
    [TestMethod]
    public async Task CustomCommittedSnapshotIsAppliedBeforeResourceLoadingAndOnlyReadOnce()
    {
        var order = new List<string>();
        var store = new StartupStore(order);
        var theme = new ThemeProbe(order);
        await using var lifecycle = Create(store, theme);
        Assert.AreEqual(DfuiThemeMode.Light, store.Snapshot.ThemeMode);
        lifecycle.InitializeResources().InitializeResources();
        CollectionAssert.AreEqual(new[] { "read", "theme", "accent", "resources" }, order);
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.ProtocolCyan, theme.AccentColor);
        Assert.AreEqual(1, store.Reads);
        Assert.IsFalse(lifecycle.IsHostStarted);
        Assert.IsNull(lifecycle.MainWindow);
    }

    [TestMethod]
    public async Task ExistingCustomStoreUsesDefaultInterfaceSnapshot()
    {
        var store = new LegacyStore(new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "#FF00D9F5" });
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme, loadResources: false);
        lifecycle.InitializeResources();
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.ProtocolCyan, theme.AccentColor);
    }

    [TestMethod]
    public async Task DisabledAutomaticPreferencesDoNotReadOrApplyStartupSettings()
    {
        var store = new StartupStore([]);
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme, persist: false);
        lifecycle.InitializeResources();
        Assert.AreEqual(0, store.Reads);
        Assert.AreEqual(DfuiThemeMode.Light, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task ExpectedStartupReadFailureRetainsDefaultsAndStillInitializesResources(int kind)
    {
        var order = new List<string>();
        var store = new StartupStore(order) { Failure = kind switch
        {
            0 => new IOException("startup read fixture"),
            1 => new UnauthorizedAccessException("startup access fixture"),
            _ => new InvalidDataException("startup data fixture")
        } };
        var theme = new ThemeProbe(order);
        await using var lifecycle = Create(store, theme);
        lifecycle.InitializeResources();
        CollectionAssert.AreEqual(new[] { "read", "resources" }, order);
        Assert.AreEqual(DfuiThemeMode.Light, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    [TestMethod]
    public async Task InvalidSavedAccentDoesNotPreventSavedModeRestoration()
    {
        var store = new StartupStore([]) { Saved = new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "invalid" } };
        var theme = new ThemeProbe([]);
        await using var lifecycle = Create(store, theme);
        lifecycle.InitializeResources();
        Assert.AreEqual(DfuiThemeMode.Dark, theme.CurrentMode);
        Assert.AreEqual(DfuiAccentPresets.SignalYellow, theme.AccentColor);
    }

    private static DfuiHostLifecycle Create(IDfuiConfigStore store, ThemeProbe theme, bool persist = true, bool loadResources = true)
    {
        var builder = DfuiHost.CreateApplicationBuilder(configure: options => options.AutoLoadThemeResources = loadResources);
        builder.Logging.ClearProviders();
        builder.Services.ConfigureDfuiStorage(options => options.AutoPersistPreferences = persist);
        builder.Services.Replace(ServiceDescriptor.Singleton(store));
        builder.Services.Replace(ServiceDescriptor.Singleton<IDfuiThemeService>(theme));
        return new(builder.Build());
    }

    // This implementation predates ReadStartupSnapshot and deliberately relies on its default.
    private class LegacyStore(DfuiAppSettings settings) : IDfuiConfigStore
    {
        protected DfuiAppSettings Settings = settings;
        public string FilePath => "unused-custom-config";
        public DfuiAppSettings Current => Settings;
        public event EventHandler<DfuiAppSettings>? SettingsChanged { add { } remove { } }
        public Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(Current);
        public Task SaveAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public T GetSection<T>(string key, T defaultValue) => defaultValue;
        public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class StartupStore(List<string> order) : LegacyStore(new() { ThemeMode = DfuiThemeMode.Light }), IDfuiConfigStore
    {
        public DfuiAppSettingsSnapshot Snapshot => Settings.ToSnapshot();
        public int Reads { get; private set; }
        public Exception? Failure { get; init; }
        public DfuiAppSettings Saved { get; init; } = new() { ThemeMode = DfuiThemeMode.Dark, AccentColorHex = "#FF00D9F5" };
        public DfuiAppSettingsSnapshot ReadStartupSnapshot()
        {
            Reads++; order.Add("read");
            if (Failure is { } error) throw error;
            Settings = Saved;
            return Snapshot;
        }
    }

    private sealed class ThemeProbe(List<string> order) : IDfuiThemeService
    {
        public DfuiThemeMode CurrentMode { get; private set; } = DfuiThemeMode.Light;
        public ElementTheme ActualTheme => CurrentMode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light;
        public Color AccentColor { get; private set; } = DfuiAccentPresets.SignalYellow;
        public event EventHandler<ElementTheme>? ThemeChanged { add { } remove { } }
        public event EventHandler<Color>? AccentColorChanged { add { } remove { } }
        public void SetTheme(DfuiThemeMode mode) { CurrentMode = mode; order.Add("theme"); }
        public void SetAccentColor(Color color) { AccentColor = color; order.Add("accent"); }
        public void EnsureResourcesLoaded(Application? application = null) => order.Add("resources");
        public void AttachWindow(Window window, FrameworkElement? root = null) => throw new NotSupportedException();
        public void RegisterElement(FrameworkElement element) => throw new NotSupportedException();
    }
}
