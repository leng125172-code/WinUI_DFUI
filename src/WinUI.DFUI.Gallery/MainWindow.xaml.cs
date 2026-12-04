using Microsoft.Extensions.Logging;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Gallery;

public sealed partial class MainWindow : Window
{
    private readonly GallerySession _session;
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiThemeService _themes;
    private readonly ILogger<MainWindow> _logger;
    private readonly ThemeSettings _settings;
    private bool _syncing;
    public MainWindow(IDfuiNavigationServiceFactory navigation, GallerySession session, IDfuiThemeService themes, ILogger<MainWindow> logger)
    {
        _session = session; _themes = themes; _logger = logger;
        InitializeComponent();
        ExtendsContentIntoTitleBar = true; SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.Resize(new(1280, 860));
        _navigation = navigation.Create(PageFrame); _session.Navigation = _navigation;
        _navigation.Navigated += OnNavigated;
        _settings = ThemeSettings.CreateForWindowId(AppWindow.Id); _settings.Changed += OnSettings;
        _themes.ThemeChanged += OnThemeChanged;
        _session.LanguageChanged += OnLanguageChanged;
        Color[] colors = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange, DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
        for (int i = 0; i < colors.Length; i++)
        {
            var button = new Button { Width = 28, Height = 28, Padding = new Thickness(3), Tag = i, Content = new Border { Background = new SolidColorBrush(colors[i]), Width = 18, Height = 18 } };
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(button, "GalleryAccent" + i);
            button.Click += (_, _) => _themes.SetAccentColor(colors[(int)button.Tag]);
            AccentButtons.Children.Add(button);
        }
        Localize(); Closed += OnClosed;
    }
    public async Task StartAsync(CancellationToken token)
    { token.ThrowIfCancellationRequested(); await Go("home"); }
    private void OnSettings(ThemeSettings sender, object args) => Root.DispatcherQueue.TryEnqueue(() => _session.RefreshAppearance());
    private void OnThemeChanged(object? sender, ElementTheme theme) { LocalizeThemes(); _session.RefreshAppearance(); }
    private void OnLanguageChanged(object? sender, EventArgs args) => Localize();
    private void LocalizeThemes()
    {
        _syncing = true; Theme.Items.Clear();
        foreach (string mode in new[] { "System", "Light", "Dark" }) Theme.Items.Add(_session.Get("Theme" + mode));
        Theme.SelectedIndex = (int)_themes.CurrentMode; _syncing = false;
    }
    private void Localize()
    {
        Title = AppTitleBar.Title = _session.Get("Title"); Search.PlaceholderText = _session.Get("Search");
        Language.Content = _session.Language == "zh-CN" ? "English" : "中文";
        LocalizeThemes(); Navigation.MenuItems.Clear();
        Navigation.MenuItems.Add(new NavigationViewItem { Content = _session.Get("Home"), Tag = "home", Icon = new SymbolIcon(Symbol.Home) });
        foreach (string category in GalleryCatalog.Categories)
        {
            var group = new NavigationViewItem { Content = _session.Get("Category_" + category), Tag = "category:" + category, IsExpanded = false };
            foreach (var entry in GalleryCatalog.Entries.Where(e => e.Category == category))
                group.MenuItems.Add(new NavigationViewItem { Content = _session.Get(entry.TitleKey), Tag = entry.Id });
            Navigation.MenuItems.Add(group);
        }
        OnSearch(Search, null!);
        string[] labels = ["Yellow", "Orange", "Cyan", "Green", "Blue"];
        for (int i = 0; i < labels.Length; i++)
        { var button = (Button)AccentButtons.Children[i]; string name = _session.Get("Accent" + labels[i]); ToolTipService.SetToolTip(button, name); Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name); }
    }
    private void OnSearch(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) =>
        sender.ItemsSource = GalleryCatalog.Search(sender.Text, null, GallerySession.SearchText).Take(12).Select(e => new GalleryTile(e, _session)).ToArray();
    private void OnSuggestion(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    { if (args.SelectedItem is GalleryTile item) sender.Text = item.Title; }
    private async void OnQuery(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var selected = args.ChosenSuggestion as GalleryTile;
        var entry = selected is null ? GalleryCatalog.Search(args.QueryText, null, GallerySession.SearchText).FirstOrDefault() : GalleryCatalog.Find(selected.Id);
        if (entry is not null) await Go("sample", entry.Id);
        sender.IsSuggestionListOpen = false;
    }
    private async void OnNavigate(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is not NavigationViewItem { Tag: string id }) return;
        if (id.StartsWith("category:", StringComparison.Ordinal)) await Go("home", id[9..]);
        else await Go(id == "home" ? "home" : "sample", id == "home" ? null : id);
    }
    private async Task Go(string route, object? parameter = null)
    {
        try { if (!await _navigation.NavigateAsync(route, parameter)) _logger.LogWarning("Gallery navigation rejected: {Route}", route); }
        catch (Exception error) { _logger.LogError(error, "Gallery navigation failed: {Route}", route); NavigationError.Title = _session.Get("Failed"); NavigationError.IsOpen = true; }
        Navigation.IsBackEnabled = _navigation.CanGoBack;
    }
    private void OnNavigated(object? sender, DfuiNavigationContext context) => Navigation.IsBackEnabled = _navigation.CanGoBack;
    private void OnBack(NavigationView sender, NavigationViewBackRequestedEventArgs args) { _navigation.GoBack(); Navigation.IsBackEnabled = _navigation.CanGoBack; }
    private void OnTheme(object sender, SelectionChangedEventArgs args) { if (!_syncing && Theme.SelectedIndex >= 0) _themes.SetTheme((DfuiThemeMode)Theme.SelectedIndex); }
    private void OnLanguage(object sender, RoutedEventArgs args) => _session.ToggleLanguage();
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _settings.Changed -= OnSettings; _themes.ThemeChanged -= OnThemeChanged;
        _session.LanguageChanged -= OnLanguageChanged; _session.Navigation = null;
        _navigation.Navigated -= OnNavigated; _navigation.Dispose(); Closed -= OnClosed;
    }
}

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class GalleryTile
{
    internal GalleryTile(GalleryEntry entry, GallerySession session)
    { Id = entry.Id; Title = session.Get(entry.TitleKey); Description = session.Get(entry.DescriptionKey); TypeName = entry.TypeName; Package = "WinUI.DFUI." + entry.Package; }
    public string Id { get; }
    public string Title { get; }
    public string TypeName { get; }
    public string Description { get; }
    public string Package { get; }
    public override string ToString() => Title;
}
