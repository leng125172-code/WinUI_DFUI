using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

[ContentProperty(Name = nameof(MainContent))]
[TemplatePart(Name = "PART_Pane", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_RailSpacerColumn", Type = typeof(ColumnDefinition))]
[TemplatePart(Name = "PART_OverlayShadow", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_RailDivider", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_LightDismiss", Type = typeof(FrameworkElement))]
[TemplatePart(Name = "PART_MenuList", Type = typeof(ItemsControl))]
[TemplatePart(Name = "PART_FooterChrome", Type = typeof(FrameworkElement))]
[TemplateVisualState(GroupName = "RailLayoutStates", Name = "Compact")]
[TemplateVisualState(GroupName = "RailLayoutStates", Name = "OverlayExpanded")]
[TemplateVisualState(GroupName = "RailLayoutStates", Name = "PinnedExpanded")]
[TemplateVisualState(GroupName = "RailLayoutStates", Name = "MinimalClosed")]
[TemplateVisualState(GroupName = "RailLayoutStates", Name = "MinimalOpen")]
[TemplateVisualState(GroupName = "RailChromeStates", Name = "CompactChrome")]
[TemplateVisualState(GroupName = "RailChromeStates", Name = "ExpandedChrome")]
public class IndustrialNavigationRail : Control
{
    private readonly DispatcherQueueTimer _hoverExit;
    private readonly HashSet<Button> _buttons = [];
    private IDfuiNavigationService? _navigation;
    private IDfuiNavigationService? _observedNavigation;
    private FrameworkElement? _pane;
    private ColumnDefinition? _railSpacer;
    private FrameworkElement? _overlayShadow;
    private FrameworkElement? _railDivider;
    private FrameworkElement? _lightDismiss;
    private ItemsControl? _menuList;
    private FrameworkElement? _footerChrome;
    private bool _pointerInside;

    public static readonly DependencyProperty BrandProperty = DependencyProperty.Register(
        nameof(Brand), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    public static readonly DependencyProperty ActionTileProperty = DependencyProperty.Register(
        nameof(ActionTile), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    public static readonly DependencyProperty MainContentProperty = DependencyProperty.Register(
        nameof(MainContent), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    public static readonly DependencyProperty CompactWidthProperty = DependencyProperty.Register(
        nameof(CompactWidth), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(66.0, OnRailLayoutChanged));

    public static readonly DependencyProperty ExpandedWidthProperty = DependencyProperty.Register(
        nameof(ExpandedWidth), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(212.0, OnRailLayoutChanged));

    public static readonly DependencyProperty PaneDividerTopInsetProperty = DependencyProperty.Register(
        nameof(PaneDividerTopInset), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(0.0, OnRailLayoutChanged));

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    public static readonly DependencyProperty IsPinnedProperty = DependencyProperty.Register(
        nameof(IsPinned), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    public static readonly DependencyProperty IsMinimalProperty = DependencyProperty.Register(
        nameof(IsMinimal), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    public static readonly DependencyProperty SelectedItemStatusTextProperty = DependencyProperty.Register(
        nameof(SelectedItemStatusText), typeof(string), typeof(IndustrialNavigationRail), new PropertyMetadata(ControlsText.Get("RailSelection"), OnItemPresentationChanged));

    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(IndustrialNavigationRailItem), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    public IndustrialNavigationRail()
    {
        DefaultStyleKey = typeof(IndustrialNavigationRail);
        _hoverExit = DispatcherQueue.CreateTimer();
        _hoverExit.Interval = TimeSpan.FromMilliseconds(150);
        _hoverExit.IsRepeating = false;
        _hoverExit.Tick += (_, _) =>
        {
            if (!IsPinned && !IsMinimal && !_pointerInside)
                SetExpanded(false);
        };
        MenuItems.CollectionChanged += (_, _) => OnItemsChanged();
        FooterItems.CollectionChanged += (_, _) => OnItemsChanged();
        Loaded += (_, _) =>
        {
            ObserveNavigation(_navigation);
            SyncSelection();
        };
        Unloaded += (_, _) =>
        {
            if (!IsLoaded)
            {
                ObserveNavigation(null);
                ResetHover();
            }
        };
    }

    protected override void OnApplyTemplate()
    {
        if (_pane is { } previous)
        {
            previous.RemoveHandler(PointerEnteredEvent, new PointerEventHandler(OnPaneEntered));
            previous.RemoveHandler(PointerMovedEvent, new PointerEventHandler(OnPaneEntered));
            previous.RemoveHandler(PointerExitedEvent, new PointerEventHandler(OnPaneExited));
        }
        if (_lightDismiss is { } previousDismiss)
            previousDismiss.Tapped -= OnLightDismissTapped;

        base.OnApplyTemplate();
        _pane = GetTemplateChild("PART_Pane") as FrameworkElement;
        _railSpacer = GetTemplateChild("PART_RailSpacerColumn") as ColumnDefinition;
        _overlayShadow = GetTemplateChild("PART_OverlayShadow") as FrameworkElement;
        _railDivider = GetTemplateChild("PART_RailDivider") as FrameworkElement;
        _lightDismiss = GetTemplateChild("PART_LightDismiss") as FrameworkElement;
        _menuList = GetTemplateChild("PART_MenuList") as ItemsControl;
        _footerChrome = GetTemplateChild("PART_FooterChrome") as FrameworkElement;
        if (_pane is { } pane)
        {
            pane.AddHandler(PointerEnteredEvent, new PointerEventHandler(OnPaneEntered), handledEventsToo: true);
            pane.AddHandler(PointerMovedEvent, new PointerEventHandler(OnPaneEntered), handledEventsToo: true);
            pane.AddHandler(PointerExitedEvent, new PointerEventHandler(OnPaneExited), handledEventsToo: true);
        }
        if (_lightDismiss is { } dismiss)
            dismiss.Tapped += OnLightDismissTapped;

        ResetHover();
    }

    private static void OnItemPresentationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialNavigationRail)sender).RefreshItems();

    private static void OnRailLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialNavigationRail)sender).ApplyLayout();

    public UIElement? Brand
    {
        get => (UIElement?)GetValue(BrandProperty);
        set => SetValue(BrandProperty, value);
    }

    public UIElement? Items
    {
        get => (UIElement?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public UIElement? Footer
    {
        get => (UIElement?)GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public UIElement? ActionTile
    {
        get => (UIElement?)GetValue(ActionTileProperty);
        set => SetValue(ActionTileProperty, value);
    }

    public UIElement? MainContent
    {
        get => (UIElement?)GetValue(MainContentProperty);
        set => SetValue(MainContentProperty, value);
    }

    public ObservableCollection<IndustrialNavigationRailItem> MenuItems { get; } = [];
    public ObservableCollection<FrameworkElement> FooterItems { get; } = [];
    public IndustrialNavigationRailItem? SelectedItem
    {
        get => (IndustrialNavigationRailItem?)GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public string SelectedItemStatusText
    {
        get => (string?)GetValue(SelectedItemStatusTextProperty) ?? "";
        set => SetValue(SelectedItemStatusTextProperty, value);
    }
    public event EventHandler<Button>? ItemInvoked;

    public void BindNavigation(IDfuiNavigationService? navigation)
    {
        if (ReferenceEquals(_navigation, navigation))
            return;
        _navigation = navigation;
        ObserveNavigation(IsLoaded ? navigation : null);
        SyncSelection();
    }

    private void ObserveNavigation(IDfuiNavigationService? navigation)
    {
        if (ReferenceEquals(_observedNavigation, navigation))
            return;
        if (_observedNavigation is { } previous)
            previous.Navigated -= OnNavigated;
        _observedNavigation = navigation;
        if (navigation is not null)
            navigation.Navigated += OnNavigated;
    }

    private void OnNavigated(object? sender, DfuiNavigationContext context) => SyncSelection();

    private void SyncSelection()
    {
        if (_navigation is { } navigation)
        {
            SelectedItem = navigation.Current is { } current
                ? MenuItems.FirstOrDefault(item => string.Equals(item.RouteKey, current.SelectionKey, StringComparison.OrdinalIgnoreCase))
                : null;
        }
        RefreshItems();
    }

    private void OnItemsChanged()
    {
        var current = MenuItems.Cast<Button>().Concat(FooterItems.OfType<Button>()).ToHashSet();
        foreach (var button in _buttons.Except(current))
            button.Click -= OnItemClicked;
        foreach (var button in current.Except(_buttons))
            button.Click += OnItemClicked;

        _buttons.Clear();
        _buttons.UnionWith(current);
        if (SelectedItem is { } selected && !MenuItems.Contains(selected))
            SelectedItem = null;
        SyncSelection();
    }

    private async void OnItemClicked(object sender, RoutedEventArgs args)
    {
        if (sender is not Button button)
            return;
        ItemInvoked?.Invoke(this, button);
        if (IsMinimal)
            SetExpanded(false);
        if (button is not IndustrialNavigationRailItem { RouteKey: { Length: > 0 } key } item)
            return;

        if (_navigation is { } navigation)
        {
            if (!string.Equals(navigation.Current?.Key, key, StringComparison.OrdinalIgnoreCase))
                await navigation.NavigateAsync(key, options: new(ResetHistory: true)).ConfigureAwait(true);
        }
        else if (MenuItems.Contains(item))
        {
            SelectedItem = item;
        }
    }

    private void RefreshItems()
    {
        if (_menuList is { } menu)
            menu.Visibility = Items is null && MenuItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_footerChrome is { } footer)
            footer.Visibility = Footer is null && FooterItems.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var item in MenuItems.Concat(FooterItems.OfType<IndustrialNavigationRailItem>()))
        {
            bool selected = ReferenceEquals(item, SelectedItem);
            item.Update(selected, IsExpanded);
            AutomationProperties.SetItemStatus(item, selected ? SelectedItemStatusText : "");
        }
    }

    public double CompactWidth
    {
        get => (double)GetValue(CompactWidthProperty);
        set => SetValue(CompactWidthProperty, NormalizeWidth(value, 66, 48));
    }

    public double ExpandedWidth
    {
        get => (double)GetValue(ExpandedWidthProperty);
        set => SetValue(ExpandedWidthProperty, NormalizeWidth(value, 212, NormalizeWidth(CompactWidth, 66, 48)));
    }

    /// <summary>Leaves room above the pane divider for a title bar that overlays the rail.</summary>
    public double PaneDividerTopInset
    {
        get => (double)GetValue(PaneDividerTopInsetProperty);
        set => SetValue(PaneDividerTopInsetProperty, Math.Max(0, double.IsFinite(value) ? value : 0));
    }

    public bool IsExpanded => (bool)GetValue(IsExpandedProperty);
    public bool IsPinned => (bool)GetValue(IsPinnedProperty);
    public bool IsMinimal => (bool)GetValue(IsMinimalProperty);
    public event EventHandler<bool>? ExpansionChanged;
    public event EventHandler<bool>? PinnedChanged;

    public void TogglePinned() => SetPinned(!IsPinned);

    /// <summary>Hides the compact rail when the available width is too small for it.</summary>
    public void SetMinimal(bool minimal)
    {
        if (IsMinimal == minimal)
            return;
        _pointerInside = false;
        _hoverExit.Stop();
        SetValue(IsMinimalProperty, minimal);
        SetExpanded(!minimal && IsPinned);
    }

    /// <summary>Opens or closes the overlaid pane in minimal mode.</summary>
    public void ToggleMinimalPane()
    {
        if (IsMinimal)
            SetExpanded(!IsExpanded);
    }

    public void SetPinned(bool pinned)
    {
        if (IsPinned == pinned)
            return;
        _hoverExit.Stop();
        SetValue(IsPinnedProperty, pinned);
        SetExpanded(!IsMinimal && (pinned || _pointerInside));
        PinnedChanged?.Invoke(this, pinned);
    }

    private void ResetHover()
    {
        _pointerInside = false;
        _hoverExit.Stop();
        SetExpanded(!IsMinimal && IsPinned);
    }

    private void OnPaneEntered(object sender, PointerRoutedEventArgs args)
    {
        if (IsMinimal || args.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
            return;
        _pointerInside = true;
        _hoverExit.Stop();
        if (!IsExpanded)
            SetExpanded(true);
    }

    private void OnPaneExited(object sender, PointerRoutedEventArgs args)
    {
        if (IsMinimal || sender is not FrameworkElement pane || args.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
            return;
        var pos = args.GetCurrentPoint(pane).Position;
        if (pos.X >= 0 && pos.X < pane.ActualWidth && pos.Y >= 0 && pos.Y < pane.ActualHeight)
            return;
        _pointerInside = false;
        if (!IsPinned)
            _hoverExit.Start();
    }

    private void OnLightDismissTapped(object sender, TappedRoutedEventArgs args)
    {
        if (IsMinimal)
            SetExpanded(false);
    }

    private void SetExpanded(bool expanded)
    {
        bool changed = IsExpanded != expanded;
        if (changed)
            SetValue(IsExpandedProperty, expanded);
        ApplyLayout();
        if (changed)
            ExpansionChanged?.Invoke(this, expanded);
    }

    private static double NormalizeWidth(double value, double fallback, double minimum) =>
        Math.Max(minimum, double.IsFinite(value) ? value : fallback);

    private void ApplyLayout()
    {
        double compact = NormalizeWidth(CompactWidth, 66, 48);
        double expanded = NormalizeWidth(ExpandedWidth, 212, compact);
        double paneWidth = IsMinimal ? IsExpanded ? expanded : 0 : IsExpanded ? expanded : compact;
        if (_railSpacer is { } spacer)
            spacer.Width = new GridLength(IsMinimal ? 0 : IsPinned ? expanded : compact);
        if (_pane is { } pane)
            pane.Width = paneWidth;
        if (_overlayShadow is { } shadow)
            shadow.Width = paneWidth + 10;
        if (_railDivider is { } divider)
            divider.Margin = new Thickness(0, Math.Max(0, double.IsFinite(PaneDividerTopInset) ? PaneDividerTopInset : 0), 0, 0);

        VisualStateManager.GoToState(this, IsMinimal ? IsExpanded ? "MinimalOpen" : "MinimalClosed" : IsPinned ? "PinnedExpanded" : IsExpanded ? "OverlayExpanded" : "Compact", false);
        VisualStateManager.GoToState(this, IsExpanded ? "ExpandedChrome" : "CompactChrome", false);
        RefreshItems();
    }
}
