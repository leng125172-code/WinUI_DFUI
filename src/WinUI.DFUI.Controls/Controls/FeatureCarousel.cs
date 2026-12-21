// ============================================================================
// 文件名称 / File Name   : FeatureCarousel.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 FeatureCarousel 的轮播项和选中索引。
//                          Coordinates carousel selection for FeatureCarousel in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 FeatureCarousel。
//                          Map view data and interaction results to FeatureCarousel.
// 关键约束 / Constraints : 集合变化后校验当前位置，卸载时停止自动切换。
//                          Recheck selection after collection changes and stop rotation on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Automation;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 FeatureCarousel 的轮播项和选中索引。
/// <para>Coordinates carousel selection for FeatureCarousel in Controls.</para>
/// </summary>
[TemplatePart(Name = "PART_PreviousButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_NextButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_DetailsButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_Cover", Type = typeof(Image))]
[TemplatePart(Name = "PART_MediaStage", Type = typeof(FrameworkElement))]
[TemplateVisualState(GroupName = "FeatureLayoutStates", Name = "Wide")]
[TemplateVisualState(GroupName = "FeatureLayoutStates", Name = "Narrow")]
[TemplateVisualState(GroupName = "FeatureMediaStates", Name = "MediaCover")]
[TemplateVisualState(GroupName = "FeatureMediaStates", Name = "MediaFallback")]
public class FeatureCarousel : Control
{
    private readonly ObservableCollection<FeatureCarouselSegment> _segments = [];
    private FeatureItem[] _items = [];
    private INotifyCollectionChanged? _observedItems;
    private int _index = -1;
    private Button? _previous, _next, _details;
    private Image? _cover;
    private FrameworkElement? _mediaStage;
    private Uri? _coverUri;
    private BitmapImage? _image;
    private bool _imageFailed;

    /// <summary>
    /// 建立 FeatureCarousel 的初始状态，供轮播项和选中索引使用。
    /// <para>Prepares the initial FeatureCarousel state for carousel selection.</para>
    /// </summary>
    public FeatureCarousel()
    {
        DefaultStyleKey = typeof(FeatureCarousel);
        AutomationProperties.SetName(this, ControlsText.Get("CarouselName"));
        Segments = new(_segments);
        Loaded += (_, _) => { ObserveItems(ItemsSource); ApplyItems(); };
        Unloaded += (_, _) => { if (!IsLoaded) ObserveItems(null); };
        SizeChanged += (_, _) => UpdateLayoutState();
    }

    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<FeatureItem>), typeof(FeatureCarousel),
        new PropertyMetadata(null, (sender, _) => ((FeatureCarousel)sender).OnSourceChanged()));

    /// <summary>
    /// ActiveItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ActiveItem uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ActiveItemProperty = DependencyProperty.Register(
        nameof(ActiveItem), typeof(FeatureItem), typeof(FeatureCarousel), new PropertyMetadata(null));

    /// <summary>
    /// 供 FeatureCarousel 的绑定和样式定位 RibbonLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for FeatureCarousel.RibbonLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty RibbonLabelProperty = DependencyProperty.Register(
        nameof(RibbonLabel), typeof(string), typeof(FeatureCarousel), new PropertyMetadata(ControlsText.Get("CarouselRibbon")));

    /// <summary>
    /// 供 FeatureCarousel 的绑定和样式定位 DisplayTitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for FeatureCarousel.DisplayTitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DisplayTitleProperty = DependencyProperty.Register(
        nameof(DisplayTitle), typeof(string), typeof(FeatureCarousel), new PropertyMetadata(ControlsText.Get("CarouselEmpty")));

    /// <summary>
    /// 供 FeatureCarousel 的绑定和样式定位 PositionText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for FeatureCarousel.PositionText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(
        nameof(PositionText), typeof(string), typeof(FeatureCarousel), new PropertyMetadata("0 / 0"));

    /// <summary>
    /// HasItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>HasItem uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HasItemProperty = DependencyProperty.Register(
        nameof(HasItem), typeof(bool), typeof(FeatureCarousel), new PropertyMetadata(false));

    /// <summary>
    /// CanNavigate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanNavigate uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanNavigateProperty = DependencyProperty.Register(
        nameof(CanNavigate), typeof(bool), typeof(FeatureCarousel), new PropertyMetadata(false));

    /// <summary>
    /// 视图使用的项目序列，刷新后应按标识恢复选择。
    /// <para>Supplies items to the view. Restore selection by identity after refresh.</para>
    /// </summary>
    public IEnumerable<FeatureItem>? ItemsSource
    {
        get => (IEnumerable<FeatureItem>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// 由 FeatureCarousel 的绑定或样式提供 ActiveItem，本地赋值时注意依赖属性优先级。
    /// <para>Controls active item on FeatureCarousel. Local values take precedence over styles.</para>
    /// </summary>
    public FeatureItem? ActiveItem => (FeatureItem?)GetValue(ActiveItemProperty);
    /// <summary>
    /// 供 FeatureCarousel 处理轮播项和选中索引时使用的 Segments，按 ReadOnlyObservableCollection&lt;FeatureCarouselSegment&gt; 契约传递。
    /// <para>Carries segments as ReadOnlyObservableCollection&lt;FeatureCarouselSegment&gt; for carousel selection in FeatureCarousel.</para>
    /// </summary>
    public ReadOnlyObservableCollection<FeatureCarouselSegment> Segments { get; }
    /// <summary>
    /// 呈现 FeatureCarousel 的 Display Title，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for FeatureCarousel display title.</para>
    /// </summary>
    public string DisplayTitle => (string)GetValue(DisplayTitleProperty);
    /// <summary>
    /// 呈现 FeatureCarousel 的 Position Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for FeatureCarousel position text.</para>
    /// </summary>
    public string PositionText => (string)GetValue(PositionTextProperty);
    /// <summary>
    /// 控制 Has Item 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the has item behavior using the effective template value.</para>
    /// </summary>
    public bool HasItem => (bool)GetValue(HasItemProperty);
    /// <summary>
    /// 控制 Can Navigate 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the can navigate behavior using the effective template value.</para>
    /// </summary>
    public bool CanNavigate => (bool)GetValue(CanNavigateProperty);

    /// <summary>
    /// 呈现 FeatureCarousel 的 Ribbon Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for FeatureCarousel ribbon label.</para>
    /// </summary>
    public string RibbonLabel
    {
        get => (string?)GetValue(RibbonLabelProperty) ?? "";
        set => SetValue(RibbonLabelProperty, value);
    }

    /// <summary>
    /// 在 FeatureCarousel 的 Item Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies FeatureCarousel subscribers of Item Invoked. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<FeatureItem>? ItemInvoked;

    /// <summary>
    /// 为 FeatureCarousel 约定 Set Items 的调用边界，依据轮播项和选中索引的当前状态处理。
    /// <para>Defines the set items operation for carousel selection within FeatureCarousel.</para>
    /// </summary>
    /// <param name="items">本次处理使用的 items 集合，调用期间保持内容稳定。 / Input sequence for items. Keep it stable during the call.</param>
    public void SetItems(IEnumerable<FeatureItem> items) => ItemsSource = items;

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        if (_previous is not null) _previous.Click -= OnPrevious;
        if (_next is not null) _next.Click -= OnNext;
        if (_details is not null) _details.Click -= OnDetails;
        if (_cover is not null) _cover.ImageFailed -= OnImageFailed;

        base.OnApplyTemplate();
        _previous = GetTemplateChild("PART_PreviousButton") as Button;
        _next = GetTemplateChild("PART_NextButton") as Button;
        _details = GetTemplateChild("PART_DetailsButton") as Button;
        _cover = GetTemplateChild("PART_Cover") as Image;
        _mediaStage = GetTemplateChild("PART_MediaStage") as FrameworkElement;

        if (_previous is not null) _previous.Click += OnPrevious;
        if (_next is not null) _next.Click += OnNext;
        if (_details is not null) _details.Click += OnDetails;
        if (_cover is not null)
        {
            _cover.ImageFailed += OnImageFailed;
            _cover.Source = _image;
        }
        UpdateMediaState();
        UpdateLayoutState();
    }

    private void OnSourceChanged()
    {
        ObserveItems(IsLoaded ? ItemsSource : null);
        ApplyItems();
    }

    private void ObserveItems(IEnumerable<FeatureItem>? source)
    {
        var observed = source as INotifyCollectionChanged;
        if (ReferenceEquals(observed, _observedItems))
            return;
        if (_observedItems is not null)
            _observedItems.CollectionChanged -= OnCollectionChanged;
        _observedItems = observed;
        if (observed is not null)
            observed.CollectionChanged += OnCollectionChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => ApplyItems();

    private void ApplyItems()
    {
        var selectedId = ActiveItem?.Id;
        _items = ItemsSource?.ToArray() ?? [];
        while (_segments.Count > _items.Length)
            _segments.RemoveAt(_segments.Count - 1);
        while (_segments.Count < _items.Length)
            _segments.Add(new());
        SetValue(CanNavigateProperty, _items.Length > 1);
        SetSelection(_items.Length == 0 ? -1 : Math.Max(0, Array.FindIndex(_items, item => item.Id == selectedId)));
    }

    private void SetSelection(int index)
    {
        if (_index >= 0 && _index < _segments.Count && _index != index)
            _segments[_index].SetActive(false);
        _index = index;
        var item = index < 0 ? null : _items[index];
        if (index >= 0)
            _segments[index].SetActive(true);
        SetValue(ActiveItemProperty, item);
        SetValue(DisplayTitleProperty, item?.Title ?? ControlsText.Get("CarouselEmpty"));
        SetValue(PositionTextProperty, item is null ? "0 / 0" : $"{index + 1} / {_items.Length}");
        SetValue(HasItemProperty, item is not null);

        if (_coverUri != item?.Image)
        {
            _coverUri = item?.Image;
            _imageFailed = false;
            _image = _coverUri is { } uri ? new BitmapImage(uri) : null;
            if (_cover is not null)
                _cover.Source = _image;
            UpdateMediaState();
        }
    }

    private void Step(int delta)
    {
        if (CanNavigate)
            SetSelection((_index + delta + _items.Length) % _items.Length);
    }

    private void OnPrevious(object sender, RoutedEventArgs args) => Step(-1);
    private void OnNext(object sender, RoutedEventArgs args) => Step(1);
    private void OnDetails(object sender, RoutedEventArgs args)
    {
        if (ActiveItem is { } item)
            ItemInvoked?.Invoke(this, item);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 响应 Key Down 回调，在 FeatureCarousel 当前生命周期内处理状态变化。
    /// <para>Handles Key Down for the current FeatureCarousel lifetime.</para>
    /// </remarks>
    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        base.OnKeyDown(args);
        if (!args.Handled && args.Key is VirtualKey.Left or VirtualKey.Right)
        {
            Step(args.Key == VirtualKey.Left ? -1 : 1);
            args.Handled = true;
        }
    }

    private void OnImageFailed(object sender, ExceptionRoutedEventArgs args)
    {
        _imageFailed = true;
        UpdateMediaState();
    }

    private void UpdateMediaState() =>
        VisualStateManager.GoToState(this, _image is not null && !_imageFailed ? "MediaCover" : "MediaFallback", false);

    private void UpdateLayoutState()
    {
        double width = Math.Max(0, ActualWidth - BorderThickness.Left - BorderThickness.Right);
        VisualStateManager.GoToState(this, width < 620 ? "Narrow" : "Wide", false);
        if (_mediaStage is not null)
            _mediaStage.Height = Math.Clamp(width * 0.52, 220, 520);
    }
}
