// ============================================================================
// 文件名称 / File Name   : IndustrialNavigationRail.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 NavigationRail 的页面导航与选中状态。
//                          Coordinates page navigation and selection for NavigationRail in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NavigationRail。
//                          Map view data and interaction results to NavigationRail.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 NavigationRail 的页面导航与选中状态。
/// <para>Coordinates page navigation and selection for NavigationRail in Controls.</para>
/// </summary>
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

    /// <summary>
    /// Brand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Brand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty BrandProperty = DependencyProperty.Register(
        nameof(Brand), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    /// <summary>
    /// Items 的元数据默认值为 <c>null</c>，有效值变化时调用 OnItemPresentationChanged。
    /// <para>Items defaults to <c>null</c> in metadata. Effective changes invoke OnItemPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    /// <summary>
    /// Footer 的元数据默认值为 <c>null</c>，有效值变化时调用 OnItemPresentationChanged。
    /// <para>Footer defaults to <c>null</c> in metadata. Effective changes invoke OnItemPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    /// <summary>
    /// ActionTile 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ActionTile uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ActionTileProperty = DependencyProperty.Register(
        nameof(ActionTile), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    /// <summary>
    /// MainContent 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>MainContent uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty MainContentProperty = DependencyProperty.Register(
        nameof(MainContent), typeof(UIElement), typeof(IndustrialNavigationRail), new PropertyMetadata(null));

    /// <summary>
    /// CompactWidth 的元数据默认值为 <c>66.0</c>，有效值变化时调用 OnRailLayoutChanged。
    /// <para>CompactWidth defaults to <c>66.0</c> in metadata. Effective changes invoke OnRailLayoutChanged.</para>
    /// </summary>
    public static readonly DependencyProperty CompactWidthProperty = DependencyProperty.Register(
        nameof(CompactWidth), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(66.0, OnRailLayoutChanged));

    /// <summary>
    /// ExpandedWidth 的元数据默认值为 <c>212.0</c>，有效值变化时调用 OnRailLayoutChanged。
    /// <para>ExpandedWidth defaults to <c>212.0</c> in metadata. Effective changes invoke OnRailLayoutChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ExpandedWidthProperty = DependencyProperty.Register(
        nameof(ExpandedWidth), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(212.0, OnRailLayoutChanged));

    /// <summary>
    /// PaneDividerTopInset 的元数据默认值为 <c>0.0</c>，有效值变化时调用 OnRailLayoutChanged。
    /// <para>PaneDividerTopInset defaults to <c>0.0</c> in metadata. Effective changes invoke OnRailLayoutChanged.</para>
    /// </summary>
    public static readonly DependencyProperty PaneDividerTopInsetProperty = DependencyProperty.Register(
        nameof(PaneDividerTopInset), typeof(double), typeof(IndustrialNavigationRail), new PropertyMetadata(0.0, OnRailLayoutChanged));

    /// <summary>
    /// IsExpanded 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsExpanded uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    /// <summary>
    /// IsPinned 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsPinned uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsPinnedProperty = DependencyProperty.Register(
        nameof(IsPinned), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    /// <summary>
    /// IsMinimal 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsMinimal uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsMinimalProperty = DependencyProperty.Register(
        nameof(IsMinimal), typeof(bool), typeof(IndustrialNavigationRail), new PropertyMetadata(false));

    /// <summary>
    /// 供 IndustrialNavigationRail 的绑定和样式定位 SelectedItemStatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialNavigationRail.SelectedItemStatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedItemStatusTextProperty = DependencyProperty.Register(
        nameof(SelectedItemStatusText), typeof(string), typeof(IndustrialNavigationRail), new PropertyMetadata(ControlsText.Get("RailSelection"), OnItemPresentationChanged));

    /// <summary>
    /// SelectedItem 的元数据默认值为 <c>null</c>，有效值变化时调用 OnItemPresentationChanged。
    /// <para>SelectedItem defaults to <c>null</c> in metadata. Effective changes invoke OnItemPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(
        nameof(SelectedItem), typeof(IndustrialNavigationRailItem), typeof(IndustrialNavigationRail), new PropertyMetadata(null, OnItemPresentationChanged));

    /// <summary>
    /// 建立 IndustrialNavigationRail 的初始状态，供页面导航与选中状态使用。
    /// <para>Prepares the initial IndustrialNavigationRail state for page navigation and selection.</para>
    /// </summary>
    public IndustrialNavigationRail()
    {
        DefaultStyleKey = typeof(IndustrialNavigationRail);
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
                SetExpanded(!IsMinimal && IsPinned);
            }
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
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
        if (_lightDismiss is { } dismiss)
            dismiss.Tapped += OnLightDismissTapped;

        SetExpanded(!IsMinimal && IsPinned);
    }

    private static void OnItemPresentationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialNavigationRail)sender).RefreshItems();

    private static void OnRailLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialNavigationRail)sender).ApplyLayout();

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 Brand，本地赋值时注意依赖属性优先级。
    /// <para>Controls brand on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? Brand
    {
        get => (UIElement?)GetValue(BrandProperty);
        set => SetValue(BrandProperty, value);
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 Items，本地赋值时注意依赖属性优先级。
    /// <para>Controls items on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? Items
    {
        get => (UIElement?)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 Footer，本地赋值时注意依赖属性优先级。
    /// <para>Controls footer on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? Footer
    {
        get => (UIElement?)GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 ActionTile，本地赋值时注意依赖属性优先级。
    /// <para>Controls action tile on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? ActionTile
    {
        get => (UIElement?)GetValue(ActionTileProperty);
        set => SetValue(ActionTileProperty, value);
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 MainContent，本地赋值时注意依赖属性优先级。
    /// <para>Controls main content on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public UIElement? MainContent
    {
        get => (UIElement?)GetValue(MainContentProperty);
        set => SetValue(MainContentProperty, value);
    }

    /// <summary>
    /// 供 IndustrialNavigationRail 处理页面导航与选中状态时使用的 MenuItems，按 ObservableCollection&lt;IndustrialNavigationRailItem&gt; 契约传递。
    /// <para>Carries menu items as ObservableCollection&lt;IndustrialNavigationRailItem&gt; for page navigation and selection in IndustrialNavigationRail.</para>
    /// </summary>
    public ObservableCollection<IndustrialNavigationRailItem> MenuItems { get; } = [];
    /// <summary>
    /// 供 IndustrialNavigationRail 处理页面导航与选中状态时使用的 FooterItems，按 ObservableCollection&lt;FrameworkElement&gt; 契约传递。
    /// <para>Carries footer items as ObservableCollection&lt;FrameworkElement&gt; for page navigation and selection in IndustrialNavigationRail.</para>
    /// </summary>
    public ObservableCollection<FrameworkElement> FooterItems { get; } = [];
    /// <summary>
    /// 当前选择可能随数据源刷新失效，执行操作前需重新核对。
    /// <para>Selection may become stale when the data source changes. Recheck before acting.</para>
    /// </summary>
    public IndustrialNavigationRailItem? SelectedItem
    {
        get => (IndustrialNavigationRailItem?)GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    /// <summary>
    /// 呈现 IndustrialNavigationRail 的 Selected Item Status Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialNavigationRail selected item status text.</para>
    /// </summary>
    public string SelectedItemStatusText
    {
        get => (string?)GetValue(SelectedItemStatusTextProperty) ?? "";
        set => SetValue(SelectedItemStatusTextProperty, value);
    }
    /// <summary>
    /// 在 IndustrialNavigationRail 的 Item Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialNavigationRail subscribers of Item Invoked. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<Button>? ItemInvoked;

    /// <summary>
    /// IndustrialNavigationRail 处理 Bind Navigation 时使用 ReferenceEquals，结果受本次调用上下文约束。
    /// <para>Uses ReferenceEquals in the IndustrialNavigationRail path for bind navigation.</para>
    /// </summary>
    /// <param name="navigation">传给 ObserveNavigation 的 IDfuiNavigationService? 输入。 / IDfuiNavigationService? input to ObserveNavigation.</param>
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

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 CompactWidth，本地赋值时注意依赖属性优先级。
    /// <para>Controls compact width on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public double CompactWidth
    {
        get => (double)GetValue(CompactWidthProperty);
        set => SetValue(CompactWidthProperty, NormalizeWidth(value, 66, 48));
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 ExpandedWidth，本地赋值时注意依赖属性优先级。
    /// <para>Controls expanded width on IndustrialNavigationRail. Local values take precedence over styles.</para>
    /// </summary>
    public double ExpandedWidth
    {
        get => (double)GetValue(ExpandedWidthProperty);
        set => SetValue(ExpandedWidthProperty, NormalizeWidth(value, 212, NormalizeWidth(CompactWidth, 66, 48)));
    }

    /// <summary>
    /// 由 IndustrialNavigationRail 的绑定或样式提供 PaneDividerTopInset，本地赋值时注意依赖属性优先级。
    /// <para>Leaves room above the pane divider for a title bar that overlays the rail.</para>
    /// </summary>
    public double PaneDividerTopInset
    {
        get => (double)GetValue(PaneDividerTopInsetProperty);
        set => SetValue(PaneDividerTopInsetProperty, Math.Max(0, double.IsFinite(value) ? value : 0));
    }

    /// <summary>
    /// 控制 Is Expanded 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is expanded behavior using the effective template value.</para>
    /// </summary>
    public bool IsExpanded => (bool)GetValue(IsExpandedProperty);
    /// <summary>
    /// 控制 Is Pinned 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is pinned behavior using the effective template value.</para>
    /// </summary>
    public bool IsPinned => (bool)GetValue(IsPinnedProperty);
    /// <summary>
    /// 控制 Is Minimal 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is minimal behavior using the effective template value.</para>
    /// </summary>
    public bool IsMinimal => (bool)GetValue(IsMinimalProperty);
    /// <summary>
    /// 在 IndustrialNavigationRail 的 Expansion Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialNavigationRail subscribers of Expansion Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<bool>? ExpansionChanged;
    /// <summary>
    /// 在 IndustrialNavigationRail 的 Pinned Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialNavigationRail subscribers of Pinned Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<bool>? PinnedChanged;

    /// <summary>
    /// IndustrialNavigationRail 处理 Toggle Pinned 时使用 SetPinned，结果受本次调用上下文约束。
    /// <para>Uses SetPinned in the IndustrialNavigationRail path for toggle pinned.</para>
    /// </summary>
    public void TogglePinned() => SetPinned(!IsPinned);

    /// <summary>
    /// IndustrialNavigationRail 处理 Set Minimal 时使用 SetValue，结果受本次调用上下文约束。
    /// <para>Hides the compact rail when the available width is too small for it.</para>
    /// </summary>
    /// <param name="minimal">传给 SetExpanded 的 bool 输入。 / bool input to SetExpanded.</param>
    public void SetMinimal(bool minimal)
    {
        if (IsMinimal == minimal)
            return;
        SetValue(IsMinimalProperty, minimal);
        SetExpanded(!minimal && IsPinned);
    }

    /// <summary>
    /// IndustrialNavigationRail 处理 Toggle Minimal Pane 时使用 SetExpanded，结果受本次调用上下文约束。
    /// <para>Opens or closes the overlaid pane in minimal mode.</para>
    /// </summary>
    public void ToggleMinimalPane()
    {
        if (IsMinimal)
            SetExpanded(!IsExpanded);
    }

    /// <summary>
    /// IndustrialNavigationRail 处理 Set Pinned 时使用 SetValue，结果受本次调用上下文约束。
    /// <para>Uses SetValue in the IndustrialNavigationRail path for set pinned.</para>
    /// </summary>
    /// <param name="pinned">传给 Invoke 的 bool 输入。 / bool input to Invoke.</param>
    public void SetPinned(bool pinned)
    {
        if (IsPinned == pinned)
            return;
        SetValue(IsPinnedProperty, pinned);
        SetExpanded(!IsMinimal && pinned);
        PinnedChanged?.Invoke(this, pinned);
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
