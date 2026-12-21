// ============================================================================
// 文件名称 / File Name   : SettingsPage.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 SettingsPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for SettingsPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 SettingsPage。
//                          Map view data and interaction results to SettingsPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace DFUI_APP_NAMESPACE.Pages;

/// <summary>
/// 在 Pages 中组织 SettingsPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for SettingsPage in Pages.</para>
/// </summary>
public sealed partial class SettingsPage : Page
{
    private static readonly Windows.UI.Color[] Accents = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange,
        DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
    private readonly IDfuiThemeService _theme;
    private readonly IDfuiConfigStore _config;
    private readonly ILogger<SettingsPage> _logger;
    private bool _syncing;
    private CancellationTokenSource? _viewLifetime;

    /// <summary>
    /// 载入 SettingsPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for SettingsPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="theme">传给 SettingsPage 的 IDfuiThemeService 输入。 / IDfuiThemeService input to SettingsPage.</param>
    /// <param name="config">传给 SettingsPage 的 IDfuiConfigStore 输入。 / IDfuiConfigStore input to SettingsPage.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    public SettingsPage(IDfuiThemeService theme, IDfuiConfigStore config, ILogger<SettingsPage> logger)
    {
        _theme = theme; _config = config; _logger = logger;
        InitializeComponent();
        Loaded += (_, _) => { _viewLifetime = new(); WorkbenchText.Changed += Localize; SaveButton.IsEnabled = true; Localize(); };
        Unloaded += (_, _) => { WorkbenchText.Changed -= Localize; _viewLifetime?.Cancel(); _viewLifetime?.Dispose(); _viewLifetime = null; };
    }
    private void Localize()
    {
        _syncing = true;
        try
        {
            Heading.Text = WorkbenchText.Get("Settings"); Hint.Text = WorkbenchText.Get("SettingsHint");
            Theme.Header = WorkbenchText.Get("Theme"); Accent.Header = WorkbenchText.Get("Accent"); LanguageChoice.Header = WorkbenchText.Get("Language");
            Theme.ItemsSource = new[] { WorkbenchText.Get("System"), WorkbenchText.Get("Light"), WorkbenchText.Get("Dark") };
            Accent.ItemsSource = new[] { WorkbenchText.Get("Yellow"), WorkbenchText.Get("Orange"), WorkbenchText.Get("Cyan"), WorkbenchText.Get("Green"), WorkbenchText.Get("Blue") };
            LanguageChoice.ItemsSource = new[] { "简体中文", "English" };
            Theme.SelectedIndex = (int)_theme.CurrentMode;
            Accent.SelectedIndex = Array.FindIndex(Accents, value => value.Equals(_theme.AccentColor));
            LanguageChoice.SelectedIndex = WorkbenchText.Language == "zh-CN" ? 0 : 1;
            SaveButton.Content = WorkbenchText.Get("SaveSettings");
        }
        finally { _syncing = false; }
    }
    private void OnTheme(object sender, SelectionChangedEventArgs args) { if (!_syncing && Theme.SelectedIndex >= 0) _theme.SetTheme((DfuiThemeMode)Theme.SelectedIndex); }
    private void OnAccent(object sender, SelectionChangedEventArgs args) { if (!_syncing && Accent.SelectedIndex >= 0) _theme.SetAccentColor(Accents[Accent.SelectedIndex]); }
    private void OnLanguage(object sender, SelectionChangedEventArgs args) { if (!_syncing && LanguageChoice.SelectedIndex >= 0) WorkbenchText.SetLanguage(LanguageChoice.SelectedIndex == 0 ? "zh-CN" : "en-US"); }
    private async void OnSave(object sender, RoutedEventArgs args)
    {
        var lifetime = _viewLifetime;
        if (lifetime is null) return;
        var token = lifetime.Token;
        var mode = _theme.CurrentMode; var accent = DfuiAppSettings.ToHex(_theme.AccentColor); var language = WorkbenchText.Language;
        bool pinned = FindRail()?.IsPinned ?? _config.Snapshot.IsNavigationRailPinned;
        SaveButton.IsEnabled = false;
        try
        {
            await _config.UpdateAsync(settings =>
            {
                settings.ThemeMode = mode; settings.AccentColorHex = accent; settings.IsNavigationRailPinned = pinned;
                settings.CustomSections["workbench.language"] = JsonSerializer.SerializeToElement(language);
            }, token);
            if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) { Outcome.Title = WorkbenchText.Get("Saved"); Outcome.Severity = InfoBarSeverity.Success; Outcome.IsOpen = true; }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception error)
        {
            _logger.LogError(error, "Could not save workbench settings");
            if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) { Outcome.Title = WorkbenchText.Get("OperationFailed"); Outcome.Severity = InfoBarSeverity.Error; Outcome.IsOpen = true; }
        }
        finally { if (IsLoaded && ReferenceEquals(_viewLifetime, lifetime) && !token.IsCancellationRequested) SaveButton.IsEnabled = true; }
    }
    private IndustrialNavigationRail? FindRail()
    {
        for (DependencyObject? node = this; node is not null; node = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetParent(node))
            if (node is IndustrialNavigationRail rail) return rail;
        return null;
    }
}
