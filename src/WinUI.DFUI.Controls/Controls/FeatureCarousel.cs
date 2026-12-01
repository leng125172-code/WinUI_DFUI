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

public sealed record FeatureItem(string Id, string Title, string Metadata, string Summary,
    Uri? Image = null, string ImageCaption = "", string Symbol = "\uE7C3");

/// <summary>One reusable indicator in the carousel template.</summary>
public sealed class FeatureCarouselSegment : INotifyPropertyChanged
{
    private bool _isActive;
    public bool IsActive => _isActive;
    public double Width => IsActive ? 34 : 18;
    public event PropertyChangedEventHandler? PropertyChanged;

    internal void SetActive(bool active)
    {
        if (_isActive == active)
            return;
        _isActive = active;
        PropertyChanged?.Invoke(this, new(nameof(IsActive)));
        PropertyChanged?.Invoke(this, new(nameof(Width)));
    }
}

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

    public FeatureCarousel()
    {
        DefaultStyleKey = typeof(FeatureCarousel);
        AutomationProperties.SetName(this, ControlsText.Get("CarouselName"));
        Segments = new(_segments);
        Loaded += (_, _) => { ObserveItems(ItemsSource); ApplyItems(); };
        Unloaded += (_, _) => { if (!IsLoaded) ObserveItems(null); };
        SizeChanged += (_, _) => UpdateLayoutState();
    }

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable<FeatureItem>), typeof(FeatureCarousel),
        new PropertyMetadata(null, (sender, _) => ((FeatureCarousel)sender).OnSourceChanged()));

    public static readonly DependencyProperty ActiveItemProperty = DependencyProperty.Register(
        nameof(ActiveItem), typeof(FeatureItem), typeof(FeatureCarousel), new PropertyMetadata(null));

    public static readonly DependencyProperty RibbonLabelProperty = DependencyProperty.Register(
        nameof(RibbonLabel), typeof(string), typeof(FeatureCarousel), new PropertyMetadata(ControlsText.Get("CarouselRibbon")));

    public static readonly DependencyProperty DisplayTitleProperty = DependencyProperty.Register(
        nameof(DisplayTitle), typeof(string), typeof(FeatureCarousel), new PropertyMetadata(ControlsText.Get("CarouselEmpty")));

    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(
        nameof(PositionText), typeof(string), typeof(FeatureCarousel), new PropertyMetadata("0 / 0"));

    public static readonly DependencyProperty HasItemProperty = DependencyProperty.Register(
        nameof(HasItem), typeof(bool), typeof(FeatureCarousel), new PropertyMetadata(false));

    public static readonly DependencyProperty CanNavigateProperty = DependencyProperty.Register(
        nameof(CanNavigate), typeof(bool), typeof(FeatureCarousel), new PropertyMetadata(false));

    public IEnumerable<FeatureItem>? ItemsSource
    {
        get => (IEnumerable<FeatureItem>?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public FeatureItem? ActiveItem => (FeatureItem?)GetValue(ActiveItemProperty);
    public ReadOnlyObservableCollection<FeatureCarouselSegment> Segments { get; }
    public string DisplayTitle => (string)GetValue(DisplayTitleProperty);
    public string PositionText => (string)GetValue(PositionTextProperty);
    public bool HasItem => (bool)GetValue(HasItemProperty);
    public bool CanNavigate => (bool)GetValue(CanNavigateProperty);

    public string RibbonLabel
    {
        get => (string?)GetValue(RibbonLabelProperty) ?? "";
        set => SetValue(RibbonLabelProperty, value);
    }

    public event EventHandler<FeatureItem>? ItemInvoked;

    public void SetItems(IEnumerable<FeatureItem> items) => ItemsSource = items;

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
