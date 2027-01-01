// ============================================================================
// 文件名称 / File Name   : MainWindow.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 窄窗移动搜索框并恢复输入焦点 / Move search and restore editing in narrow windows
//                          2026-12-29 Codex 移动工具行时保留标题栏内容面板 / Retain the title content panel when moving the toolbar
//                          2026-12-30 Codex 标题栏按钮跟随展厅语言 / Localize title bar buttons with the Gallery
//                          2027-01-01 Codex 切换工具行时保留原有自动化节点 / Preserve automation peers when moving the toolbar
//                          2027-01-01 Codex 导航窗格交由控件按宽度切换 / Delegate pane transitions to NavigationView
//                          2027-01-01 Codex 同步两处外观状态，避免窗口与弹层之间移动控件 / Sync appearance state without moving popup controls
//                          2027-01-01 Codex 复用导航项并在清空文本时关闭建议 / Keep navigation items and close suggestions on clear
// 功能说明 / Description : 在 Gallery 中组织 Gallery MainWindow 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for Gallery MainWindow in Gallery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 Gallery MainWindow。
//                          Map view data and interaction results to Gallery MainWindow.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Gallery MainWindow 中隔离 MainWindow 的窗口作用域与生命周期。
/// <para>Isolates window scope and lifetime for MainWindow within Gallery MainWindow.</para>
/// </summary>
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
    private (FocusState Focus, string Query, int Start, int Length, bool Open)? _resumeSearch;
    private bool _resumeAppearance;
    /// <summary>
    /// 载入 MainWindow 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for MainWindow. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="navigation">传给 MainWindow 的 IDfuiNavigationServiceFactory 输入。 / IDfuiNavigationServiceFactory input to MainWindow.</param>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="themes">本次调用的 themes 输入，按 IDfuiThemeService 约定处理。 / IDfuiThemeService input for themes in this operation.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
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
        AppTitleBar.Loaded += OnTitleBarLoaded;
        Color[] colors = [DfuiAccentPresets.SignalYellow, DfuiAccentPresets.SafetyOrange, DfuiAccentPresets.ProtocolCyan, DfuiAccentPresets.PrecisionGreen, DfuiAccentPresets.CobaltBlue];
        foreach (var panel in new[] { AccentButtons, FlyoutAccentButtons })
        {
            for (int i = 0; i < colors.Length; i++)
            {
                var button = new Button
                {
                    Width = 28, Height = 28, Padding = new Thickness(3), Tag = i,
                    Content = new Border { Background = new SolidColorBrush(colors[i]), Width = 18, Height = 18 }
                };
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetAutomationId(button, "GalleryAccent" + i);
                TitleBar.SetIsDragRegion(button, false);
                button.Click += (_, _) => _themes.SetAccentColor(colors[(int)button.Tag]);
                panel.Children.Add(button);
            }
        }
        Search.Loaded += OnSearchLoaded; Search.Unloaded += OnSearchUnloaded;
        Search.GotFocus += OnSearchLoaded;
        Search.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnSearchPointerPressed), true);
        Root.Loaded += OnSearchLoaded;
        InitializeNavigation();
        _headerReady = true;
        Localize();
        Closed += OnClosed;
    }
    /// <summary>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </summary>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 标题栏套用模板后，再写入返回和导航按钮的提示及辅助名称。
    /// <para>Set tooltips and accessible names when the title bar template has created its buttons.</para>
    /// </summary>
    /// <param name="sender">展厅标题栏。 / Gallery title bar.</param>
    /// <param name="args">加载事件。 / Load event.</param>
    private void OnTitleBarLoaded(object sender, RoutedEventArgs args) => LocalizeTitleButtons(AppTitleBar);

    /// <summary>
    /// 仅更新标题栏自带按钮，保留模板的自动化标识和键盘行为。
    /// <para>Update only the built-in title buttons. Preserve their automation IDs and keyboard behavior.</para>
    /// </summary>
    /// <param name="element">本次检查的标题栏子树。 / Title bar subtree to inspect.</param>
    private void LocalizeTitleButtons(DependencyObject element)
    {
        // [AI-Note] 展厅可单独切换语言，系统模板仍会使用 Windows 的显示语言。
        // [AI-Note] The Gallery language can change independently of the Windows template language.
        if (element is Microsoft.UI.Xaml.Controls.Primitives.ButtonBase button)
        {
            string? key = button.Name switch
            {
                "PART_BackButton" => "TitleBarBack",
                "PART_PaneToggleButton" => "TitleBarToggleNavigation",
                _ => null
            };
            if (key is null) return;
            string label = _session.Get(key);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, label);
            ToolTipService.SetToolTip(button, label);
            return;
        }

        int count = VisualTreeHelper.GetChildrenCount(element);
        for (int i = 0; i < count; i++)
            LocalizeTitleButtons(VisualTreeHelper.GetChild(element, i));
    }
    /// <summary>
    /// 两种宽度下的主题列表共用一个设置，刷新选项时不重复发布主题变更。
    /// <para>Keep both theme selectors in sync without raising a new theme change while relabeling them.</para>
    /// </summary>
    private void LocalizeThemes()
    {
        _syncing = true;
        try
        {
            foreach (var selector in new[] { Theme, FlyoutTheme })
            {
                selector.Items.Clear();
                foreach (string mode in new[] { "System", "Light", "Dark" })
                    selector.Items.Add(_session.Get("Theme" + mode));
                selector.SelectedIndex = (int)_themes.CurrentMode;
            }
        }
        finally { _syncing = false; }
    }
    private void Localize()
    {
        Title = _session.Get("Title"); Search.PlaceholderText = _session.Get("Search");
        if (AppTitleBar.IsLoaded) LocalizeTitleButtons(AppTitleBar);
        if (_searchInput is not null) Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(_searchInput, _session.Get("Search"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Search, _session.Get("Search"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Theme, _session.Get("ThemeLabel"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(FlyoutTheme, _session.Get("ThemeLabel"));
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Appearance, _session.Get("Appearance"));
        ToolTipService.SetToolTip(Appearance, _session.Get("Appearance")); AppearanceTitle.Text = _session.Get("Appearance");
        Language.Content = FlyoutLanguage.Content = _session.Language == "zh-CN" ? "English" : "中文";
        LocalizeThemes();
        LocalizeNavigation();
        OnSearch(Search, null!);
        string[] labels = ["Yellow", "Orange", "Cyan", "Green", "Blue"];
        foreach (var panel in new[] { AccentButtons, FlyoutAccentButtons })
        {
            for (int i = 0; i < labels.Length; i++)
            {
                var button = (Button)panel.Children[i];
                string name = _session.Get("Accent" + labels[i]);
                ToolTipService.SetToolTip(button, name);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, name);
            }
        }
        UpdateHeader();
    }
    private void OnRootSizeChanged(object sender, SizeChangedEventArgs args) { if (_headerReady) UpdateHeader(); }
    private void UpdateHeader()
    {
        if (_closed || Root.ActualWidth <= 0) return;
        var layout = GalleryHeaderLayout.For(Root.ActualWidth);
        string title = _session.Get("Title");
        AppTitleBar.Title = layout.ShowTitle ? title : "";
        Title = title;
        // [AI-Note] 展开搜索建议时，从 SizeChanged 强制更改窗格模式可能抛出 COM 异常。
        // [AI-Note] Forcing a pane mode in SizeChanged can fail when the search results popup is open.
        bool moveTools = (_headerLayout?.SearchBelowTitle ?? false) != layout.SearchBelowTitle;
        bool changeAppearance = _headerLayout?.UseAppearanceFlyout != layout.UseAppearanceFlyout;
        _headerLayout = layout;
        if (moveTools || changeAppearance)
        {
            RememberHeaderFocus(moveTools);
            Appearance.Flyout.Hide();
            if (changeAppearance)
            {
                InlineToolsHost.Visibility = layout.UseAppearanceFlyout ? Visibility.Collapsed : Visibility.Visible;
                Appearance.Visibility = layout.UseAppearanceFlyout ? Visibility.Visible : Visibility.Collapsed;
            }
            Search.MinWidth = layout.SearchBelowTitle ? 0 : 160;
            Search.MaxWidth = layout.SearchBelowTitle ? double.PositiveInfinity : 480;
        }

        PositionHeaderTools();
        if (_dragUpdateQueued) return;
        _dragUpdateQueued = Root.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            _dragUpdateQueued = false;
            if (_closed || !AppTitleBar.IsLoaded) return;
            PositionHeaderTools();
            AppTitleBar.RecomputeDragRegions();
            Title = _session.Get("Title");
            RestoreHeaderFocus();
        });
    }

    private void RememberHeaderFocus(bool moveTools)
    {
        if (moveTools && _searchInput is { FocusState: not FocusState.Unfocused } input)
        {
            _resumeSearch = (input.FocusState, input.Text, input.SelectionStart, input.SelectionLength,
                Search.IsSuggestionListOpen || _resumeSearch?.Open == true);
            Search.IsSuggestionListOpen = false;
        }
        if (Appearance.FocusState != FocusState.Unfocused || Appearance.Flyout.IsOpen ||
            Theme.FocusState != FocusState.Unfocused || Language.FocusState != FocusState.Unfocused ||
            FlyoutTheme.FocusState != FocusState.Unfocused || FlyoutLanguage.FocusState != FocusState.Unfocused ||
            AccentButtons.Children.OfType<Button>().Concat(FlyoutAccentButtons.Children.OfType<Button>())
                .Any(button => button.FocusState != FocusState.Unfocused))
            _resumeAppearance = true;
    }

    /// <summary>
    /// 标题、语言或系统按钮改变可用宽度时，重新对齐工具行。
    /// <para>Realign the toolbar when the title, language or caption buttons change the available space.</para>
    /// </summary>
    /// <param name="sender">标题栏内容区。 / Title bar content slot.</param>
    /// <param name="args">内容区尺寸变化。 / Change in slot size.</param>
    private void OnTitleSlotChanged(object sender, SizeChangedEventArgs args) => PositionHeaderTools();

    /// <summary>
    /// 按标题栏内容区的实测位置排列工具，不移除搜索框或重建控件。
    /// <para>Place the existing controls using the measured title slot without detaching the search box.</para>
    /// </summary>
    private void PositionHeaderTools()
    {
        if (!_headerReady || _closed || _headerLayout is not { } layout) return;
        // [AI-Note] 不猜测标题或系统按钮的宽度。首次布局前用独立行，避免工具栏覆盖窗口按钮。
        // [AI-Note] Reserve a separate row until the actual slot is known, so controls cannot cover caption buttons.
        double left = TitleToolsHost.IsLoaded ? TitleToolsHost.TransformToVisual(Root).TransformPoint(default).X : 0;
        var slot = layout.PlaceTools(Root.ActualWidth, left, TitleToolsHost.ActualWidth);
        Grid.SetRow(HeaderTools, slot.Row);
        HeaderTools.Margin = slot.Row == 1
            ? new Thickness(12, 4, 12, 8)
            : new Thickness(slot.Left, 0, slot.Right, 0);
    }

    private void RestoreHeaderFocus()
    {
        if (_resumeSearch is { } edit && Search.IsLoaded)
        {
            AttachSearchInput();
            if (_searchInput is not { } input) return;
            _resumeSearch = null;
            _resumeAppearance = false;
            // 不要用切换布局前的选区覆盖切换后新输入的内容。
            // Do not restore a selection over input entered after the layout changed.
            if (input.Text != edit.Query || !input.Focus(edit.Focus)) return;
            int start = Math.Min(edit.Start, input.Text.Length);
            input.Select(start, Math.Min(edit.Length, input.Text.Length - start));
            if (edit.Open && Search.ItemsSource is GalleryTile[] { Length: > 0 })
                Search.IsSuggestionListOpen = true;
        }
        else if (_resumeAppearance)
        {
            _resumeAppearance = false;
            Control target = Appearance.Visibility == Visibility.Visible ? Appearance : Theme;
            if (target.IsLoaded) target.Focus(FocusState.Programmatic);
        }
    }

    private void OnSearchLoaded(object sender, RoutedEventArgs args)
    {
        if (_closed) return;
        if (ReferenceEquals(sender, Root)) UpdateHeader();
        AttachSearchInput(); QueueSearchResults();
        if (!_dragUpdateQueued && _resumeSearch is not null) RestoreHeaderFocus();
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
        _searchUpdateQueued = Root.DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            try
            {
                if (_closed) return;
                AttachSearchInput();
                string query = _searchInput?.Text ?? Search.Text;
                if (Search.Text != query) Search.Text = query;
                ApplyNavigationSearch(query);
                // [AI-Note] 空文本恢复全部菜单，不将前十二项留在浮层中。
                // [AI-Note] Clearing the query restores the full menu and dismisses the suggestion popup.
                if (string.IsNullOrWhiteSpace(query))
                {
                    Search.IsSuggestionListOpen = false;
                    Search.ItemsSource = null;
                    return;
                }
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
    /// <summary>
    /// 读取用户操作的选择器，另一处由主题事件同步。
    /// <para>Apply the selection from the active control. The theme event updates its counterpart.</para>
    /// </summary>
    /// <param name="sender">触发选择的主题列表。 / Selector that received the input.</param>
    /// <param name="args">选择变更事件。 / Selection change.</param>
    private void OnTheme(object sender, SelectionChangedEventArgs args)
    {
        if (!_syncing && sender is ComboBox { SelectedIndex: >= 0 } selector)
            _themes.SetTheme((DfuiThemeMode)selector.SelectedIndex);
    }
    private void OnLanguage(object sender, RoutedEventArgs args) => _session.ToggleLanguage();
    private void OnClosed(object sender, WindowEventArgs args)
    {
        _closed = true;
        _resumeSearch = null;
        _resumeAppearance = false;
        _settings.Changed -= OnSettings; _themes.ThemeChanged -= OnThemeChanged; _themes.AccentColorChanged -= OnAccentChanged;
        _session.LanguageChanged -= OnLanguageChanged; _session.Navigation = null;
        AppTitleBar.Loaded -= OnTitleBarLoaded;
        _navigation.Navigated -= OnNavigated; _navigation.Dispose(); Closed -= OnClosed;
        Search.Loaded -= OnSearchLoaded; Search.Unloaded -= OnSearchUnloaded; OnSearchUnloaded(Search, new());
        Search.GotFocus -= OnSearchLoaded;
        Search.RemoveHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnSearchPointerPressed));
        Root.Loaded -= OnSearchLoaded;
    }
}
