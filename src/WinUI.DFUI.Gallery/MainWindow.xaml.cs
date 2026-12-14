using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.UI.System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Hosting;
using Windows.UI;
using Windows.Storage.Streams;

namespace WinUI.DFUI.Gallery;

public sealed partial class MainWindow : Window
{
    private readonly GallerySession _session;
    private readonly IDfuiNavigationService _navigation;
    private readonly IDfuiThemeService _themes;
    private readonly ILogger<MainWindow> _logger;
    private readonly ThemeSettings _settings;
    private readonly string _brandSvgTemplate;
    private int _brandIconVersion;
    private bool _syncing;
    private bool _headerReady;
    private bool _closed, _dragUpdateQueued, _searchUpdateQueued;
    private GalleryHeaderLayout? _headerLayout;
    private TextBox? _searchInput;
    public MainWindow(IDfuiNavigationServiceFactory navigation, GallerySession session, IDfuiThemeService themes, ILogger<MainWindow> logger)
    {
        _session = session; _themes = themes; _logger = logger;
        InitializeComponent();
        _brandSvgTemplate = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.svg"));
        _themes.AccentColorChanged += OnAccentChanged;
        _ = RefreshBrandIconAsync();
        ExtendsContentIntoTitleBar = true; SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.ico"));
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
            TitleBar.SetIsDragRegion(button, false);
            button.Click += (_, _) => _themes.SetAccentColor(colors[(int)button.Tag]);
            AccentButtons.Children.Add(button);
        }
        Search.Loaded += OnSearchLoaded; Search.Unloaded += OnSearchUnloaded;
        Search.GotFocus += OnSearchLoaded;
        Search.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnSearchPointerPressed), true);
        Root.Loaded += OnSearchLoaded;
        _headerReady = true; Localize(); Closed += OnClosed;
    }
    public async Task StartAsync(CancellationToken token)
    { token.ThrowIfCancellationRequested(); await Go("home"); }
    private void OnSettings(ThemeSettings sender, object args) => Root.DispatcherQueue.TryEnqueue(() => _session.RefreshAppearance());
    private void OnThemeChanged(object? sender, ElementTheme theme) { LocalizeThemes(); _session.RefreshAppearance(); _ = RefreshBrandIconAsync(); }
    private void OnAccentChanged(object? sender, Color color) => _ = RefreshBrandIconAsync();

    private async Task RefreshBrandIconAsync()
    {
        int version = ++_brandIconVersion;
        var color = _themes.AccentColor;
        string svg = _brandSvgTemplate.Replace("#FFF044", $"#{color.R:X2}{color.G:X2}{color.B:X2}", StringComparison.OrdinalIgnoreCase);
        if (_themes.ActualTheme == ElementTheme.Dark)
            svg = svg.Replace("#191919", "#F5F5F5", StringComparison.OrdinalIgnoreCase)
                     .Replace("#FFFFFF", "#191919", StringComparison.OrdinalIgnoreCase);
        try
        {
            using var stream = new InMemoryRandomAccessStream();
            using var writer = new DataWriter(stream);
            writer.WriteBytes(Encoding.UTF8.GetBytes(svg));
            await writer.StoreAsync();
            stream.Seek(0);
            var source = new SvgImageSource();
            var status = await source.SetSourceAsync(stream);
            if (status != SvgImageSourceLoadStatus.Success)
                throw new InvalidOperationException($"Gallery brand SVG could not be loaded: {status}");
            if (version == _brandIconVersion)
                GalleryBrandIcon.Source = source;
        }
        catch (Exception error)
        {
            _logger.LogWarning(error, "Could not refresh the Gallery brand SVG icon.");
        }
    }
    private void OnLanguageChanged(object? sender, EventArgs args) => Localize();
    private void LocalizeThemes()
    {
        _syncing = true; Theme.Items.Clear();
        foreach (string mode in new[] { "System", "Light", "Dark" }) Theme.Items.Add(_session.Get("Theme" + mode));
        Theme.SelectedIndex = (int)_themes.CurrentMode; _syncing = false;
    }
    private void Localize()
    {
        Title = _session.Get("Title"); Search.PlaceholderText = _session.Get("Search");
        if (_searchInput is not null) Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_searchInput, _session.Get("Search"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Search, _session.Get("Search"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Theme, _session.Get("ThemeLabel"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Appearance, _session.Get("Appearance"));
        ToolTipService.SetToolTip(Appearance, _session.Get("Appearance")); AppearanceTitle.Text = _session.Get("Appearance");
        Language.Content = _session.Language == "zh-CN" ? "English" : "中文";
        LocalizeThemes(); RebuildNavigation();
        OnSearch(Search, null!);
        string[] labels = ["Yellow", "Orange", "Cyan", "Green", "Blue"];
        for (int i = 0; i < labels.Length; i++)
        { var button = (Button)AccentButtons.Children[i]; string name = _session.Get("Accent" + labels[i]); ToolTipService.SetToolTip(button, name); Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name); }
        UpdateHeader();
    }
    private void OnRootSizeChanged(object sender, SizeChangedEventArgs args) { if (_headerReady) UpdateHeader(); }
    private void UpdateHeader()
    {
        var layout = GalleryHeaderLayout.For(Root.ActualWidth);
        Search.MinWidth = Root.ActualWidth >= 600 ? 160 : 80;
        string title = _session.Get("Title");
        AppTitleBar.Title = layout.ShowTitle ? title : "";
        Title = title;
        if (_headerLayout != layout)
        {
            Navigation.PaneDisplayMode = layout.ShowTitle ? NavigationViewPaneDisplayMode.Left : NavigationViewPaneDisplayMode.LeftMinimal;
            Navigation.IsPaneOpen = layout.ShowTitle;
            Appearance.Flyout.Hide();
            InlineToolsHost.Content = null; FlyoutToolsHost.Content = null;
            AppearanceTools.Orientation = layout.UseAppearanceFlyout ? Orientation.Vertical : Orientation.Horizontal;
            if (layout.UseAppearanceFlyout) FlyoutToolsHost.Content = AppearanceTools;
            else InlineToolsHost.Content = AppearanceTools;
            InlineToolsHost.Visibility = layout.UseAppearanceFlyout ? Visibility.Collapsed : Visibility.Visible;
            Appearance.Visibility = layout.UseAppearanceFlyout ? Visibility.Visible : Visibility.Collapsed;
            _headerLayout = layout;
        }
        if (_dragUpdateQueued || _closed) return;
        _dragUpdateQueued = true;
        Root.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            _dragUpdateQueued = false;
            if (!_closed && AppTitleBar.IsLoaded) { AppTitleBar.RecomputeDragRegions(); Title = _session.Get("Title"); }
        });
    }
    private void OnSearchLoaded(object sender, RoutedEventArgs args)
    {
        AttachSearchInput(); QueueSearchResults();
    }
    private void AttachSearchInput()
    {
        Search.ApplyTemplate(); var input = FindSearchInput(Search);
        if (input is not null) Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(input, _session.Get("Search"));
        if (ReferenceEquals(input, _searchInput)) return;
        OnSearchUnloaded(Search, new()); _searchInput = input;
        if (input is not null) input.TextChanged += OnSearchInput;
    }
    private void OnSearchUnloaded(object sender, RoutedEventArgs args)
    {
        if (_searchInput is not null) _searchInput.TextChanged -= OnSearchInput;
        _searchInput = null;
    }
    private static TextBox? FindSearchInput(DependencyObject element)
    {
        if (element is TextBox input) return input;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
            if (FindSearchInput(VisualTreeHelper.GetChild(element, i)) is { } child) return child;
        return null;
    }
    private void OnSearchInput(object sender, TextChangedEventArgs args)
        => QueueSearchResults();
    private void OnSearch(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => QueueSearchResults();
    private void OnSearchPointerPressed(object sender, PointerRoutedEventArgs args) => QueueSearchResults();
    private void QueueSearchResults()
    {
        if (_closed || _searchUpdateQueued) return;
        _searchUpdateQueued = true;
        Root.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            try
            {
                if (_closed) return;
                AttachSearchInput();
                string query = _searchInput?.Text ?? Search.Text;
                if (Search.Text != query) Search.Text = query;
                ApplyNavigationSearch(query);
                var results = GalleryCatalog.Search(query, null, GallerySession.SearchText)
                    .Take(12).Select(e => new GalleryTile(e, _session)).ToArray();
                Search.ItemsSource = results;
                if (results.Length == 0) Search.IsSuggestionListOpen = false;
            }
            finally { _searchUpdateQueued = false; }
        });
    }
    private void OnSuggestion(AutoSuggestBox sender, AutoSuggestBoxSuggestionChosenEventArgs args)
    { if (args.SelectedItem is GalleryTile item) sender.Text = item.Title; }
    private async void OnQuery(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var selected = args.ChosenSuggestion as GalleryTile;
        var entry = selected is null ? GalleryCatalog.Search(args.QueryText, null, GallerySession.SearchText).FirstOrDefault() : GalleryCatalog.Find(selected.Id);
        if (entry is not null) await Go(entry.Route, entry.Route == "sample" ? entry.Id : null);
        sender.IsSuggestionListOpen = false;
    }
    private async void OnNavigate(NavigationView sender, NavigationViewItemInvokedEventArgs args)
    {
        if (args.InvokedItemContainer is not NavigationViewItem { Tag: string id }) return;
        if (id.StartsWith("category:", StringComparison.Ordinal)) await Go("home", id[9..]);
        else if (id == "home") await Go("home");
        else
        {
            var entry = GalleryCatalog.Find(id);
            await Go(entry.Route, entry.Route == "sample" ? entry.Id : null);
        }
    }
    private async Task Go(string route, object? parameter = null)
    {
        try { if (!await _navigation.NavigateAsync(route, parameter)) _logger.LogWarning("Gallery navigation rejected: {Route}", route); }
        catch (Exception error) { _logger.LogError(error, "Gallery navigation failed: {Route}", route); NavigationError.Title = _session.Get("Failed"); NavigationError.IsOpen = true; }
        Navigation.IsBackEnabled = AppTitleBar.IsBackButtonEnabled = _navigation.CanGoBack;
    }
    private void OnNavigated(object? sender, DfuiNavigationContext context)
    {
        Navigation.IsBackEnabled = AppTitleBar.IsBackButtonEnabled = _navigation.CanGoBack;
        SyncNavigationSelection(reveal: true);
    }
    private void OnBack(TitleBar sender, object args) { _navigation.GoBack(); Navigation.IsBackEnabled = AppTitleBar.IsBackButtonEnabled = _navigation.CanGoBack; }
    private void OnPaneToggle(TitleBar sender, object args) => Navigation.IsPaneOpen = !Navigation.IsPaneOpen;
    private void OnTheme(object sender, SelectionChangedEventArgs args) { if (!_syncing && Theme.SelectedIndex >= 0) _themes.SetTheme((DfuiThemeMode)Theme.SelectedIndex); }
    private void OnLanguage(object sender, RoutedEventArgs args) => _session.ToggleLanguage();
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _closed = true;
        _settings.Changed -= OnSettings; _themes.ThemeChanged -= OnThemeChanged; _themes.AccentColorChanged -= OnAccentChanged;
        _session.LanguageChanged -= OnLanguageChanged; _session.Navigation = null;
        _navigation.Navigated -= OnNavigated; _navigation.Dispose(); Closed -= OnClosed;
        Search.Loaded -= OnSearchLoaded; Search.Unloaded -= OnSearchUnloaded; OnSearchUnloaded(Search, new());
        Search.GotFocus -= OnSearchLoaded;
        Search.RemoveHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnSearchPointerPressed));
        Root.Loaded -= OnSearchLoaded;
    }
}

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class GalleryTile
{
    internal GalleryTile(GalleryEntry entry, GallerySession session)
    { Id = entry.Id; Title = session.Get(entry.TitleKey); Description = session.Get(entry.DescriptionKey); TypeName = entry.TypeName; Package = "WinUI.DFUI." + entry.Package; Glyph = entry.Glyph; }
    public string Glyph { get; }
    public string Id { get; }
    public string Title { get; }
    public string TypeName { get; }
    public string Description { get; }
    public string Package { get; }
    public override string ToString() => Title;
}
