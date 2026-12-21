// ============================================================================
// 文件名称 / File Name   : DfuiThemeService.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiThemeService.cs 拆分 / Extracted from IDfuiThemeService.cs
// 功能说明 / Description : 为 IDfuiThemeService 提供 ThemeSubscription, EnsureResourcesLoaded, VerifyUiThread 操作，调用范围由 DfuiThemeService 限定。
//                          Provides ThemeSubscription, EnsureResourcesLoaded, VerifyUiThread operations for IDfuiThemeService through DfuiThemeService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 ThemeService 的数据边界。
//                          Coordinates data exchanged with ThemeService in Hosting.
// 关键约束 / Constraints : 主题资源由所属窗口解析，不能缓存其他窗口的画刷。
//                          Resolve brushes in the owning window rather than sharing theme state across windows.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

    /// <summary>
    /// 为 DfuiThemeService 绑定本次使用的依赖与初始条件（options, contributions）。
    /// <para>Initializes DfuiThemeService with the supplied options, contributions context.</para>
    /// </summary>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <param name="contributions">本次处理使用的 contributions 集合，调用期间保持内容稳定。 / Input sequence for contributions. Keep it stable during the call.</param>
    public DfuiThemeService(IOptions<DfuiHostOptions> options, IEnumerable<IDfuiThemeContribution> contributions)
    {
        _options = options.Value;
        _contributions = contributions.ToArray();
        _mode = _options.DefaultTheme;
        _accentColor = _options.AccentColor ?? DfuiAccentPresets.SignalYellow;
    }

    /// <summary>
    /// 由当前实例的 <c>_mode</c> 计算，读取时以 DfuiThemeService 的状态为准。
    /// <para>Derived from <c>_mode</c> in the current DfuiThemeService context.</para>
    /// </summary>
    public DfuiThemeMode CurrentMode => _mode;
    /// <summary>
    /// 由当前实例的 <c>_actualTheme</c> 计算，读取时以 DfuiThemeService 的状态为准。
    /// <para>Derived from <c>_actualTheme</c> in the current DfuiThemeService context.</para>
    /// </summary>
    public ElementTheme ActualTheme => _actualTheme;
    /// <summary>
    /// 由当前实例的 <c>_accentColor</c> 计算，读取时以 DfuiThemeService 的状态为准。
    /// <para>Derived from <c>_accentColor</c> in the current DfuiThemeService context.</para>
    /// </summary>
    public Color AccentColor => _accentColor;

    /// <summary>
    /// 在 DfuiThemeService 的 Theme Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiThemeService subscribers of Theme Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<ElementTheme>? ThemeChanged;
    /// <summary>
    /// 在 DfuiThemeService 的 Accent Color Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiThemeService subscribers of Accent Color Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<Color>? AccentColorChanged;

    /// <summary>
    /// DfuiThemeService 处理 Ensure Resources Loaded 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Uses ThrowIf in the DfuiThemeService path for ensure resources loaded.</para>
    /// </summary>
    /// <param name="application">传给 EnsureResourcesLoaded 的 Application? 输入。省略时为 <c>null</c>。 / Application? input to EnsureResourcesLoaded. Defaults to <c>null</c>.</param>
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

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        // [AI-Note] 并发退出只允许一个调用方执行清理。
        // [AI-Note] Allow only one caller to perform cleanup during concurrent shutdown.
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;
        if (Volatile.Read(ref _uiQueue) is { } queue)
        {
            // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
            // [AI-Note] Check thread affinity before touching UI state from background work.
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

    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。不可为空。 / Window owning the current UI context. Required.</param>
    /// <param name="root">限定查找范围的根对象。省略时为 <c>null</c>。 / Root that bounds the lookup. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    /// <summary>
    /// DfuiThemeService 处理 Detach Window 时使用 VerifyUiThread，结果受本次调用上下文约束。
    /// <para>Uses VerifyUiThread in the DfuiThemeService path for detach window.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。省略时为 <c>null</c>。 / Root that bounds the lookup. Defaults to <c>null</c>.</param>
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

    /// <summary>
    /// DfuiThemeService 处理 Register Element 时使用 BindUiThread，结果受本次调用上下文约束。
    /// <para>Uses BindUiThread in the DfuiThemeService path for register element.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void RegisterElement(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        BindUiThread(element.DispatcherQueue);
        TrackWeak(_elements, element);
        element.RequestedTheme = ToElementTheme(_mode);
    }

    /// <summary>
    /// DfuiThemeService 处理 Set Theme 时使用 VerifyUiThread，结果受本次调用上下文约束。
    /// <para>Uses VerifyUiThread in the DfuiThemeService path for set theme.</para>
    /// </summary>
    /// <param name="mode">传给 ToElementTheme 的 DfuiThemeMode 输入。 / DfuiThemeMode input to ToElementTheme.</param>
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

    /// <summary>
    /// DfuiThemeService 处理 Set Accent Color 时使用 VerifyUiThread，结果受本次调用上下文约束。
    /// <para>Uses VerifyUiThread in the DfuiThemeService path for set accent color.</para>
    /// </summary>
    /// <param name="accentColor">传给 Invoke 的 Color 输入。 / Color input to Invoke.</param>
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
