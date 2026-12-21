// ============================================================================
// 文件名称 / File Name   : DemoBackdropService.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-14
// 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoBackdropService 的窗口背景材质。
//                          Coordinates window backdrop materials for DemoBackdropService in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-14
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoBackdropService。
//                          Map view data and interaction results to DemoBackdropService.
// 关键约束 / Constraints : 系统不支持请求的材质时仍需保证内容可读。
//                          Keep content legible when the requested material is unavailable.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.Foundation;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 DemoBackdropService 的窗口背景材质。
/// <para>Applies the Demo window background without changing the framework's shipped theme API.</para>
/// </summary>
public sealed class DemoBackdropService
{
    private const string PreferenceKey = "demo.windowBackdrop";
    private readonly IDfuiConfigStore _config;
    private readonly IDfuiThemeService _theme;
    private readonly ILogger<DemoBackdropService> _logger;
    private readonly DemoMaterialPalette _palette = new();
    private readonly AccessibilitySettings _accessibility = new();
    private MainWindow? _window;
    private Grid? _root;
    private TitleBar? _titleBar;
    private IndustrialNavigationRail? _rail;
    private StartupOverlay? _startup;
    private Brush? _initialRootBrush;
    private Brush? _initialStartupBrush;
    private ThemeSettings? _systemTheme;
    private TypedEventHandler<ThemeSettings, object>? _systemThemeChanged;

    /// <summary>
    /// 为 DemoBackdropService 绑定本次使用的依赖与初始条件（config, theme, logger）。
    /// <para>Initializes DemoBackdropService with the supplied config, theme, logger context.</para>
    /// </summary>
    /// <param name="config">传给 DemoBackdropService 的 IDfuiConfigStore 输入。 / IDfuiConfigStore input to DemoBackdropService.</param>
    /// <param name="theme">传给 DemoBackdropService 的 IDfuiThemeService 输入。 / IDfuiThemeService input to DemoBackdropService.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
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

    internal void Attach(MainWindow window, Grid root, TitleBar titleBar, IndustrialNavigationRail rail,
        StartupOverlay startup)
    {
        if (_window is not null)
            throw new InvalidOperationException("The Demo backdrop is already attached to a window.");
        _window = window;
        _root = root;
        _titleBar = titleBar;
        _rail = rail;
        _startup = startup;
        _initialRootBrush = root.Background;
        _initialStartupBrush = startup.Background;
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
        _palette.Restore();
        if (_systemTheme is not null && _systemThemeChanged is not null)
            _systemTheme.Changed -= _systemThemeChanged;
        _systemTheme = null;
        _systemThemeChanged = null;
        _window = null;
        _root = null;
        _titleBar = null;
        _rail = null;
        _startup = null;
        _initialRootBrush = null;
        _initialStartupBrush = null;
    }

    internal async Task SelectAsync(DemoBackdropMode mode)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        RequestedMode = mode;
        Apply();
        await _config.SetSectionAsync(PreferenceKey, mode.ToString());
    }

    private void OnThemeChanged(object? sender, ElementTheme theme)
    {
        if (_window is { } window)
            window.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, Apply);
    }

    private void Apply()
    {
        if (_window is not { } window || _root is not { } root || _titleBar is not { } titleBar || _startup is not { } startup) return;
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
                _palette.Apply(root, candidate != DemoBackdropMode.Default);
                titleBar.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
                startup.Background = candidate == DemoBackdropMode.Default
                    ? DfuiThemeResources.GetBrush(root, "DfLoader") ?? _initialStartupBrush
                    : new SolidColorBrush(Color.FromArgb(0xB8, 0x12, 0x14, 0x18));
                RefreshRailChrome();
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

    internal void RefreshRailChrome()
    {
        if (_rail is not { } rail) return;
        // The template fades in its opaque rounded hover surface. The pane itself
        // stays transparent in compact and pinned modes, including during theme changes.
        rail.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));
    }

    private static bool TryIsSupported(Func<bool> check)
    {
        try { return check(); }
        catch { return false; }
    }
}
