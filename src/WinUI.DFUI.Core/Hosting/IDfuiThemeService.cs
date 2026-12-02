using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Windows.Foundation;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Application theme mode selectable at startup or runtime.
/// </summary>
public enum DfuiThemeMode
{
    System,
    Light,
    Dark
}

/// <summary>
/// Global theme &amp; accent service registered in <see cref="Microsoft.Extensions.Hosting.IHost"/>.
/// Automatically initializes DFUI resources, binds windows (including native TitleBar caption contrast),
/// applies an application accent palette, and lets pages inherit the theme from their window.
/// </summary>
public interface IDfuiThemeService
{
    DfuiThemeMode CurrentMode { get; }
    ElementTheme ActualTheme { get; }
    Color AccentColor { get; }
    event EventHandler<ElementTheme>? ThemeChanged;
    event EventHandler<Color>? AccentColorChanged;

    /// <summary>
    /// Loads standard WinUI resources and any registered theme contributions into the application.
    /// Safe to call multiple times (idempotent) from <c>OnLaunched</c> or UI thread.
    /// </summary>
    void EnsureResourcesLoaded(Application? application = null);

    /// <summary>
    /// Attaches a WinUI <see cref="Window"/> so theme mode, accent color, and native TitleBar caption colors
    /// are initialized and synchronized automatically.
    /// </summary>
    void AttachWindow(Window window, FrameworkElement? root = null);

    /// <summary>Detaches a closed window and its original XAML root.</summary>
    void DetachWindow(Window window, FrameworkElement? root = null) { }

    /// <summary>
    /// Registers any <see cref="FrameworkElement"/> (such as a DI-injected <see cref="Page"/> or <see cref="UserControl"/>)
    /// to immediately receive and track global theme changes without holding strong references.
    /// </summary>
    void RegisterElement(FrameworkElement element);

    /// <summary>Changes the theme on the attached UI thread once the application is initialized.</summary>
    void SetTheme(DfuiThemeMode mode);

    /// <summary>Changes the application accent on the attached UI thread.</summary>
    void SetAccentColor(Color accentColor);
}

/// <summary>Applies an optional module's application resources and accent on the UI thread.</summary>
public interface IDfuiThemeContribution
{
    /// <summary>Initializes resources or updates their accent. Repeat calls must be safe.</summary>
    void ApplyResources(ResourceDictionary resources, Color accent);
}

internal sealed class DfuiThemeService : IDfuiThemeService, IDisposable
{
    private readonly List<WeakReference<Window>> _windows = [];
    private readonly ConditionalWeakTable<Window, FrameworkElement> _windowRoots = new();
    private readonly ConditionalWeakTable<Window, TypedEventHandler<FrameworkElement, object>> _rootHandlers = new();
    private sealed record ThemeSubscription(ThemeSettings Settings, TypedEventHandler<ThemeSettings, object> Handler);
    private readonly ConditionalWeakTable<Window, ThemeSubscription> _windowThemes = new();
    private readonly List<WeakReference<FrameworkElement>> _elements = [];
    private readonly DfuiHostOptions _options;
    private readonly IDfuiThemeContribution[] _contributions;
    private static readonly Uri WindowThemeUri = new("ms-appx:///WinUI.DFUI.Core/Hosting/WindowTheme.xaml");
    private ResourceDictionary? _resources;
    private DispatcherQueue? _uiQueue;
    private DfuiNativeAccentResources? _nativeAccent;
    private bool _refreshingPalette;
    private bool _settingTheme;
    private DfuiThemeMode _mode;
    private Color _accentColor;
    private ElementTheme _actualTheme = ElementTheme.Light;
    private int _systemPaletteQueued;
    private int _disposed;

    public DfuiThemeService(IOptions<DfuiHostOptions> options, IEnumerable<IDfuiThemeContribution> contributions)
    {
        _options = options.Value;
        _contributions = contributions.ToArray();
        _mode = _options.DefaultTheme;
        _accentColor = _options.AccentColor ?? DfuiAccentPresets.SignalYellow;
    }

    public DfuiThemeMode CurrentMode => _mode;
    public ElementTheme ActualTheme => _actualTheme;
    public Color AccentColor => _accentColor;

    public event EventHandler<ElementTheme>? ThemeChanged;
    public event EventHandler<Color>? AccentColorChanged;

    public void EnsureResourcesLoaded(Application? application = null)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        VerifyUiThread();
        var app = application ?? Application.Current;
        if (app?.Resources is not { } resources)
            return;

        BindUiThread(resources.DispatcherQueue);
        if (ReferenceEquals(_resources, resources))
            return;

        if (!resources.MergedDictionaries.Any(dictionary => dictionary is XamlControlsResources))
            resources.MergedDictionaries.Insert(0, new XamlControlsResources());

        if (!resources.MergedDictionaries.Any(dictionary => dictionary.Source == WindowThemeUri))
            resources.MergedDictionaries.Add(new ResourceDictionary { Source = WindowThemeUri });

        _resources = resources;
        _nativeAccent = DfuiNativeAccentResources.GetOrCreate(resources);
        ApplyAccentResources(resources);
    }

    private void ObserveWindowTheme(Window window)
    {
        if (Volatile.Read(ref _disposed) != 0 || _windowThemes.TryGetValue(window, out _))
            return;
        // Desktop theme notifications belong to a live top-level WindowId.
        // The legacy UWP UISettings/AccessibilitySettings events need CoreWindow.
        var settings = ThemeSettings.CreateForWindowId(window.AppWindow.Id);
        var weakOwner = new WeakReference<DfuiThemeService>(this);
        TypedEventHandler<ThemeSettings, object> handler = (_, _) =>
        {
            if (weakOwner.TryGetTarget(out var owner))
                owner.QueueSystemPalette();
        };
        settings.Changed += handler;
        _windowThemes.Add(window, new ThemeSubscription(settings, handler));
    }

    private void QueueSystemPalette()
    {
        if (Volatile.Read(ref _disposed) != 0 || Volatile.Read(ref _uiQueue) is not { } queue
            || Interlocked.Exchange(ref _systemPaletteQueued, 1) != 0)
            return;
        if (!queue.TryEnqueue(() =>
        {
            Volatile.Write(ref _systemPaletteQueued, 0);
            if (Volatile.Read(ref _disposed) != 0)
                return;
            // OS callbacks may arrive off-thread and in bursts. Read the current
            // palette on our UI queue; do not change the user's mode or emit the
            // preference events that persist application theme choices.
            _nativeAccent?.Update(_accentColor);
            PruneAndVisit(_windows, window => UpdateWindowCaptionColors(window, GetWindowRoot(window)));
        }))
            Volatile.Write(ref _systemPaletteQueued, 0);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        if (Volatile.Read(ref _uiQueue) is { } queue)
        {
            if (queue.HasThreadAccess)
                ClearSubscriptions();
            else
                queue.TryEnqueue(ClearSubscriptions);
        }
    }

    private void ClearSubscriptions()
    {
        foreach (var reference in _windows.ToArray())
            if (reference.TryGetTarget(out var window))
                DetachWindow(window);
        _windowThemes.Clear();
        _windowRoots.Clear();
        _rootHandlers.Clear();
        _windows.Clear();
        _elements.Clear();
    }

    private void ApplyAccentResources(ResourceDictionary resources)
    {
        _nativeAccent?.Update(_accentColor);
        foreach (var contribution in _contributions)
            contribution.ApplyResources(resources, _accentColor);
    }

    public void AttachWindow(Window window, FrameworkElement? root = null)
    {
        ArgumentNullException.ThrowIfNull(window);
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        BindUiThread(window.DispatcherQueue);
        if (_options.AutoLoadThemeResources)
            EnsureResourcesLoaded();

        TrackWeak(_windows, window);
        var targetRoot = root ?? window.Content as FrameworkElement;
        if (_windowRoots.TryGetValue(window, out var previous))
        {
            if (_rootHandlers.TryGetValue(window, out var oldHandler))
                previous.ActualThemeChanged -= oldHandler;
            _windowRoots.Remove(window);
            _rootHandlers.Remove(window);
        }
        if (targetRoot is not null)
        {
            targetRoot.RequestedTheme = ToElementTheme(_mode);
            _windowRoots.Add(window, targetRoot);
            var weakOwner = new WeakReference<DfuiThemeService>(this);
            TypedEventHandler<FrameworkElement, object> handler = (sender, args) =>
            {
                if (weakOwner.TryGetTarget(out var owner))
                    owner.OnRootActualThemeChanged(sender, args);
            };
            _rootHandlers.Add(window, handler);
            targetRoot.ActualThemeChanged += handler;
            _actualTheme = targetRoot.ActualTheme;
        }

        _nativeAccent?.Update(_accentColor);
        UpdateWindowCaptionColors(window, targetRoot);
        ObserveWindowTheme(window);
    }

    public void DetachWindow(Window window, FrameworkElement? root = null)
    {
        VerifyUiThread();
        _windows.RemoveAll(reference => !reference.TryGetTarget(out var value) || ReferenceEquals(value, window));
        if (_windowRoots.TryGetValue(window, out var original))
        {
            if (_rootHandlers.TryGetValue(window, out var handler))
                original.ActualThemeChanged -= handler;
            _windowRoots.Remove(window);
            _rootHandlers.Remove(window);
        }
        if (_windowThemes.TryGetValue(window, out var settings))
        {
            settings.Settings.Changed -= settings.Handler;
            _windowThemes.Remove(window);
        }
    }

    public void RegisterElement(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        BindUiThread(element.DispatcherQueue);
        TrackWeak(_elements, element);
        element.RequestedTheme = ToElementTheme(_mode);
    }

    public void SetTheme(DfuiThemeMode mode)
    {
        VerifyUiThread();
        _mode = mode;
        var requested = ToElementTheme(mode);

        FrameworkElement? primaryRoot = null;
        _settingTheme = true;
        try
        {
            PruneAndVisit(_windows, window =>
            {
                var root = GetWindowRoot(window);
                if (root is not null)
                {
                    root.RequestedTheme = requested;
                    primaryRoot ??= root;
                }
                UpdateWindowCaptionColors(window, root);
            });
            PruneAndVisit(_elements, element =>
            {
                element.RequestedTheme = requested;
                primaryRoot ??= element;
            });
        }
        finally { _settingTheme = false; }

        _actualTheme = primaryRoot?.ActualTheme ?? (mode == DfuiThemeMode.Dark ? ElementTheme.Dark : ElementTheme.Light);
        ThemeChanged?.Invoke(this, _actualTheme);
    }

    public void SetAccentColor(Color accentColor)
    {
        VerifyUiThread();
        if (_accentColor == accentColor)
            return;

        _accentColor = accentColor;
        if (_resources is { } resources)
        {
            ApplyAccentResources(resources);
            RefreshNativePalette();
        }

        AccentColorChanged?.Invoke(this, accentColor);
    }

    private void OnRootActualThemeChanged(FrameworkElement sender, object args)
    {
        if (Volatile.Read(ref _disposed) != 0 || _refreshingPalette || _settingTheme)
            return;
        _actualTheme = sender.ActualTheme;
        PruneAndVisit(_windows, window => UpdateWindowCaptionColors(window, GetWindowRoot(window)));
        ThemeChanged?.Invoke(this, _actualTheme);
    }

    private FrameworkElement? GetWindowRoot(Window window) =>
        _windowRoots.TryGetValue(window, out var root) ? root : window.Content as FrameworkElement;

    private void BindUiThread(DispatcherQueue queue)
    {
        if (!queue.HasThreadAccess)
            throw new InvalidOperationException("Initialize the DFUI theme on the application's UI thread.");
        Interlocked.CompareExchange(ref _uiQueue, queue, null);
        VerifyUiThread();
    }

    private void VerifyUiThread()
    {
        if (Volatile.Read(ref _uiQueue) is { HasThreadAccess: false })
            throw new InvalidOperationException("Change the DFUI theme on the application's UI thread.");
    }

    private void RefreshNativePalette()
    {
        _refreshingPalette = true;
        try
        {
            PruneAndVisit(_windows, window =>
            {
                if (GetWindowRoot(window) is { } root)
                    Reload(root);
            });
            PruneAndVisit(_elements, Reload);
        }
        finally { _refreshingPalette = false; }

        static void Reload(FrameworkElement element)
        {
            var requested = element.RequestedTheme;
            element.RequestedTheme = element.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
            element.RequestedTheme = requested;
        }
    }

    private static ElementTheme ToElementTheme(DfuiThemeMode mode) => mode switch
    {
        DfuiThemeMode.Light => ElementTheme.Light,
        DfuiThemeMode.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default
    };

    private static void UpdateWindowCaptionColors(Window window, FrameworkElement? root)
    {
        AppWindowTitleBar titleBar;
        try { titleBar = window.AppWindow.TitleBar; }
        catch (Exception error) when (error is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            System.Diagnostics.Trace.TraceWarning("Could not access the DFUI window caption: {0}", error);
            return;
        }

        Color? GetColor(string key) => root is not null && !DfuiThemeResources.IsHighContrast
            && DfuiThemeResources.GetBrush(root, key) is SolidColorBrush brush ? brush.Color : null;

        titleBar.ButtonBackgroundColor = GetColor("DfuiCaptionBackground");
        titleBar.ButtonInactiveBackgroundColor = GetColor("DfuiCaptionInactiveBackground");
        titleBar.ButtonForegroundColor = GetColor("DfuiCaptionForeground");
        titleBar.ButtonHoverForegroundColor = GetColor("DfuiCaptionHoverForeground");
        titleBar.ButtonPressedForegroundColor = GetColor("DfuiCaptionPressedForeground");
        titleBar.ButtonHoverBackgroundColor = GetColor("DfuiCaptionHoverBackground");
        titleBar.ButtonPressedBackgroundColor = GetColor("DfuiCaptionPressedBackground");
        titleBar.ButtonInactiveForegroundColor = GetColor("DfuiCaptionInactiveForeground");
    }

    private static void TrackWeak<T>(List<WeakReference<T>> list, T item) where T : class
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (!list[i].TryGetTarget(out var existing))
                list.RemoveAt(i);
            else if (ReferenceEquals(existing, item))
                return;
        }
        list.Add(new WeakReference<T>(item));
    }

    private static void PruneAndVisit<T>(List<WeakReference<T>> list, Action<T> action) where T : class
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            if (list[i].TryGetTarget(out var target))
                action(target);
            else
                list.RemoveAt(i);
        }
    }
}
