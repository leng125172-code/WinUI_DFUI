using Microsoft.Extensions.Logging;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.Foundation;

namespace WinUI.DFUI.Demo;

/// <summary>Applies the Demo window background without changing the framework's shipped theme API.</summary>
public sealed class DemoBackdropService
{
    private const string PreferenceKey = "demo.windowBackdrop";
    private readonly IDfuiConfigStore _config;
    private readonly IDfuiThemeService _theme;
    private readonly ILogger<DemoBackdropService> _logger;
    private readonly AccessibilitySettings _accessibility = new();
    private MainWindow? _window;
    private Grid? _root;
    private TitleBar? _titleBar;
    private Brush? _initialRootBrush;
    private Brush? _initialTitleBrush;
    private ThemeSettings? _systemTheme;
    private TypedEventHandler<ThemeSettings, object>? _systemThemeChanged;

    public DemoBackdropService(IDfuiConfigStore config, IDfuiThemeService theme, ILogger<DemoBackdropService> logger)
    {
        _config = config;
        _theme = theme;
        _logger = logger;
        _config.ReadStartupSnapshot();
        var stored = _config.GetSection(PreferenceKey, DemoBackdropMode.Default.ToString());
        RequestedMode = Enum.TryParse<DemoBackdropMode>(stored, ignoreCase: true, out var mode) &&
            Enum.IsDefined(mode) ? mode : DemoBackdropMode.Default;
    }

    internal DemoBackdropMode RequestedMode { get; private set; }
    internal DemoBackdropMode AppliedMode { get; private set; } = DemoBackdropMode.Default;
    internal bool HighContrastOverride { get; private set; }
    internal event EventHandler? Changed;

    internal void Attach(MainWindow window, Grid root, TitleBar titleBar)
    {
        if (_window is not null)
            throw new InvalidOperationException("The Demo backdrop is already attached to a window.");
        _window = window;
        _root = root;
        _titleBar = titleBar;
        _initialRootBrush = root.Background;
        _initialTitleBrush = titleBar.Background;
        _theme.ThemeChanged += OnThemeChanged;
        _systemTheme = ThemeSettings.CreateForWindowId(window.AppWindow.Id);
        _systemThemeChanged = (_, _) =>
        {
            if (_window is { } current)
                current.DispatcherQueue.TryEnqueue(Apply);
        };
        _systemTheme.Changed += _systemThemeChanged;
        Apply();
    }

    internal void Detach(MainWindow window)
    {
        if (!ReferenceEquals(_window, window)) return;
        _theme.ThemeChanged -= OnThemeChanged;
        if (_systemTheme is not null && _systemThemeChanged is not null)
            _systemTheme.Changed -= _systemThemeChanged;
        _systemTheme = null;
        _systemThemeChanged = null;
        _window = null;
        _root = null;
        _titleBar = null;
        _initialRootBrush = null;
        _initialTitleBrush = null;
    }

    internal async Task SelectAsync(DemoBackdropMode mode)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        RequestedMode = mode;
        Apply();
        await _config.SetSectionAsync(PreferenceKey, mode.ToString());
    }

    private void OnThemeChanged(object? sender, ElementTheme theme) => Apply();

    private void Apply()
    {
        if (_window is not { } window || _root is not { } root || _titleBar is not { } titleBar) return;
        bool highContrast = _accessibility.HighContrast;
        HighContrastOverride = highContrast && RequestedMode != DemoBackdropMode.Default;
        bool acrylicSupported = TryIsSupported(DesktopAcrylicController.IsSupported);
        bool micaSupported = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) &&
            TryIsSupported(MicaController.IsSupported);
        var preferred = DemoBackdropPolicy.Resolve(RequestedMode, OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000),
            micaSupported, acrylicSupported, highContrast);
        var candidates = preferred switch
        {
            DemoBackdropMode.Mica => new[] { DemoBackdropMode.Mica, DemoBackdropMode.Acrylic, DemoBackdropMode.Default },
            DemoBackdropMode.Acrylic => new[] { DemoBackdropMode.Acrylic, DemoBackdropMode.Default },
            _ => new[] { DemoBackdropMode.Default }
        };
        foreach (var candidate in candidates)
        {
            if (candidate == DemoBackdropMode.Acrylic && !acrylicSupported) continue;
            try
            {
                window.SystemBackdrop = candidate switch
                {
                    DemoBackdropMode.Mica => new MicaBackdrop(),
                    DemoBackdropMode.Acrylic => new DesktopAcrylicBackdrop(),
                    _ => null
                };
                root.Background = candidate == DemoBackdropMode.Default
                    ? DfuiThemeResources.GetBrush(root, "DfCanvas") ?? _initialRootBrush
                    : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
                titleBar.Background = candidate == DemoBackdropMode.Default
                    ? DfuiThemeResources.GetBrush(root, "DfSurface") ?? _initialTitleBrush
                    : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
                AppliedMode = candidate;
                Changed?.Invoke(this, EventArgs.Empty);
                return;
            }
            catch (Exception error)
            {
                _logger.LogWarning(error, "Could not apply Demo backdrop {Backdrop}", candidate);
            }
        }
    }

    private static bool TryIsSupported(Func<bool> check)
    {
        try { return check(); }
        catch { return false; }
    }
}
