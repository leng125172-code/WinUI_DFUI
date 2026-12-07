using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace DFUI_APP_NAMESPACE.Pages;

public sealed partial class SettingsPage : Page
{
    private static readonly Windows.UI.Color[] Accents = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange,
        DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
    private readonly IDfuiThemeService _theme;
    private readonly IDfuiConfigStore _config;
    private readonly ILogger<SettingsPage> _logger;
    private bool _syncing;
    private CancellationTokenSource? _viewLifetime;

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
