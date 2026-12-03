using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
namespace WinUI.DFUI.Controls;

/// <summary>Read-only table presentation over a native virtualizing list. Applications own queries, selection policy and column state.</summary>
public class IndustrialDataTable : Control
{
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null, OnColumnsChanged));
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialDataTable), new PropertyMetadata(IndustrialViewState.Empty));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialDataTable), new PropertyMetadata(""));
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    public static readonly DependencyProperty SortKeyProperty = DependencyProperty.Register(nameof(SortKey), typeof(string), typeof(IndustrialDataTable), new PropertyMetadata("", OnSortChanged));
    public static readonly DependencyProperty IsSortDescendingProperty = DependencyProperty.Register(nameof(IsSortDescending), typeof(bool), typeof(IndustrialDataTable), new PropertyMetadata(false, OnSortChanged));
    public static readonly DependencyProperty TotalColumnWidthProperty = DependencyProperty.Register(nameof(TotalColumnWidth), typeof(double), typeof(IndustrialDataTable), new PropertyMetadata(16d));
    private sealed record HeaderPart(IndustrialTableColumn Column, Grid Grid, Button Button, TextBlock Label, TextBlock Glyph, IndustrialColumnResizeGrip Grip, RoutedEventHandler Click);
    private readonly List<HeaderPart> _headers = [];
    private readonly List<IndustrialTableColumn> _columns = [];
    private ObservableCollection<IndustrialTableColumn>? _listening;
    private Panel? _headerPanel;
    private ListView? _list;
    private IndustrialStateView? _state;
    private ScrollBar? _verticalBar;
    private ScrollViewer? _verticalView;
    private long _scrollRangeCallback;
    private Grid? _surface;
    private ScrollViewer? _horizontal;
    private FrameworkElement? _headerSurface;
    private bool _syncingVertical;
    private bool _attached;
    public IndustrialDataTable()
    {
        DefaultStyleKey = typeof(IndustrialDataTable); Columns = [];
        Loaded += (_, _) => { _attached = true; AttachColumns(); AttachList(); AttachGeometry(); RebuildHeaders(); };
        Unloaded += (_, _) => { _attached = false; DetachColumns(); DetachVerticalScroll(); DetachGeometry(); if (_list is not null) { _list.ItemClick -= OnItemClick; _list.Loaded -= OnListLoaded; } foreach (var h in _headers) h.Button.Click -= h.Click; };
    }
    public ObservableCollection<IndustrialTableColumn>? Columns { get => (ObservableCollection<IndustrialTableColumn>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public IndustrialViewState State { get => (IndustrialViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    public string SortKey { get => (string)GetValue(SortKeyProperty); set => SetValue(SortKeyProperty, value); }
    public bool IsSortDescending { get => (bool)GetValue(IsSortDescendingProperty); set => SetValue(IsSortDescendingProperty, value); }
    public double TotalColumnWidth => (double)GetValue(TotalColumnWidthProperty);
    public event EventHandler<IndustrialTableSortRequest>? SortRequested;
    public event EventHandler<object>? ItemInvoked;
    protected override void OnApplyTemplate()
    {
        var previous = _list; var state = _state;
        if (previous is not null) { previous.ItemClick -= OnItemClick; previous.Loaded -= OnListLoaded; }
        DetachVerticalScroll();
        DetachGeometry();
        _surface?.ClearValue(MinWidthProperty);
        ClearHeaders(); base.OnApplyTemplate(); _list = GetTemplateChild("PART_List") as ListView; _state = GetTemplateChild("PART_State") as IndustrialStateView; _headerPanel = GetTemplateChild("PART_Headers") as Panel;
        _verticalBar = GetTemplateChild("PART_VerticalScroll") as ScrollBar;
        _surface = GetTemplateChild("PART_TableSurface") as Grid;
        _horizontal = GetTemplateChild("PART_HorizontalScroll") as ScrollViewer;
        _headerSurface = GetTemplateChild("PART_HeaderSurface") as FrameworkElement;
        AttachGeometry();
        if (previous is not null && !ReferenceEquals(previous, _list))
        { previous.ClearValue(ListView.SelectedItemProperty); previous.ClearValue(ListView.ItemsSourceProperty); previous.IsEnabled = false; }
        if (state is not null && !ReferenceEquals(state, _state)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        AttachList(); RebuildHeaders();
    }
    private void DetachGeometry()
    {
        if (_horizontal is not null) _horizontal.SizeChanged -= OnGeometryChanged;
        if (_list is not null) _list.SizeChanged -= OnGeometryChanged;
        if (_headerSurface is not null) _headerSurface.SizeChanged -= OnGeometryChanged;
    }
    private void AttachGeometry()
    {
        DetachGeometry();
        if (!_attached) return;
        if (_horizontal is not null) _horizontal.SizeChanged += OnGeometryChanged;
        if (_list is not null) _list.SizeChanged += OnGeometryChanged;
        if (_headerSurface is not null) _headerSurface.SizeChanged += OnGeometryChanged;
        UpdateGeometry();
    }
    private void OnGeometryChanged(object sender, SizeChangedEventArgs args) => UpdateGeometry();
    private void UpdateGeometry()
    {
        // ActualWidth/ActualHeight are layout outputs, not observable view-model properties.
        if (_surface is not null && _horizontal is not null) _surface.MinWidth = _horizontal.ActualWidth;
        if (_verticalBar is not null && _list is not null) _verticalBar.Height = _list.ActualHeight;
        if (_verticalBar?.RenderTransform is TranslateTransform offset && _headerSurface is not null) offset.Y = _headerSurface.ActualHeight;
        UpdateVerticalScroll();
    }
    private void AttachList()
    {
        if (_list is null) return;
        _list.ItemClick -= OnItemClick; _list.Loaded -= OnListLoaded;
        if (_attached) { _list.ItemClick += OnItemClick; _list.Loaded += OnListLoaded; if (_list.IsLoaded) AttachVerticalScroll(); }
    }
    private void OnListLoaded(object sender, RoutedEventArgs args) => AttachVerticalScroll();
    private void AttachVerticalScroll()
    {
        DetachVerticalScroll();
        if (!_attached || _verticalBar is null || _list is null) return;
        _verticalView = FindScrollViewer(_list);
        if (_verticalView is null) return;
        _verticalView.ViewChanged += OnVerticalViewChanged;
        _scrollRangeCallback = _verticalView.RegisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, (_, _) => UpdateVerticalScroll());
        _verticalBar.ValueChanged += OnVerticalValueChanged;
        UpdateVerticalScroll();
    }
    private void DetachVerticalScroll()
    {
        if (_verticalView is not null) { _verticalView.ViewChanged -= OnVerticalViewChanged; _verticalView.UnregisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, _scrollRangeCallback); }
        if (_verticalBar is not null) { _verticalBar.ValueChanged -= OnVerticalValueChanged; _verticalBar.ClearValue(RangeBase.MaximumProperty); _verticalBar.ClearValue(ScrollBar.ViewportSizeProperty); _verticalBar.IsEnabled = false; }
        _verticalView = null;
    }
    private static ScrollViewer? FindScrollViewer(DependencyObject root)
    {
        if (root is ScrollViewer view) return view;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (FindScrollViewer(VisualTreeHelper.GetChild(root, i)) is { } child) return child;
        return null;
    }
    private void OnVerticalViewChanged(object? sender, ScrollViewerViewChangedEventArgs args) => UpdateVerticalScroll();
    private void UpdateVerticalScroll()
    {
        if (_verticalView is null || _verticalBar is null) return;
        _syncingVertical = true;
        try
        {
            _verticalBar.Maximum = _verticalView.ScrollableHeight;
            _verticalBar.ViewportSize = _verticalView.ViewportHeight;
            _verticalBar.SmallChange = 44;
            _verticalBar.LargeChange = Math.Max(44, _verticalView.ViewportHeight);
            _verticalBar.IsEnabled = _verticalView.ScrollableHeight > 0;
            _verticalBar.Visibility = _verticalView.ScrollableHeight > 0 ? Visibility.Visible : Visibility.Collapsed;
            _verticalBar.Value = _verticalView.VerticalOffset;
        }
        finally { _syncingVertical = false; }
    }
    private void OnVerticalValueChanged(object sender, RangeBaseValueChangedEventArgs args)
    {
        if (!_syncingVertical && _attached && IsEnabled && State == IndustrialViewState.Content && _verticalView is not null && Math.Abs(_verticalView.VerticalOffset - args.NewValue) > 0.01)
            if (!_verticalView.ChangeView(null, args.NewValue, null, true)) UpdateVerticalScroll();
    }
    private void OnItemClick(object sender, ItemClickEventArgs args) { if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) ItemInvoked?.Invoke(this, args.ClickedItem); }
    private static void OnColumnsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) { var table = (IndustrialDataTable)owner; table.AttachColumns(); table.RebuildHeaders(); }
    private void DetachColumns()
    {
        if (_listening is not null) _listening.CollectionChanged -= OnCollectionChanged; _listening = null;
        foreach (var column in _columns) column.PropertyChanged -= OnColumnChanged; _columns.Clear();
    }
    private void AttachColumns()
    {
        DetachColumns();
        if (_attached && Columns is { } columns)
        { _listening = columns; columns.CollectionChanged += OnCollectionChanged; foreach (var c in columns) { _columns.Add(c); c.PropertyChanged += OnColumnChanged; } }
        UpdateWidth();
    }
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) { AttachColumns(); RebuildHeaders(); }
    private void OnColumnChanged(object? sender, PropertyChangedEventArgs args)
    { if (args.PropertyName == nameof(IndustrialTableColumn.Width)) UpdateWidth(); else if (args.PropertyName is nameof(IndustrialTableColumn.Header) or nameof(IndustrialTableColumn.Key) or nameof(IndustrialTableColumn.CanSort)) RefreshSort(); }
    private void UpdateWidth() => SetValue(TotalColumnWidthProperty, (Columns?.Sum(column => column.Width) ?? 0) + 16);
    private static void OnSortChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialDataTable)owner).RefreshSort();
    private void ClearHeaders()
    {
        foreach (var h in _headers)
        {
            h.Button.Click -= h.Click; h.Button.ClearValue(IsEnabledProperty); h.Button.ClearValue(PaddingProperty); h.Button.IsEnabled = false; h.Grid.ClearValue(WidthProperty); h.Label.ClearValue(TextBlock.TextProperty); h.Grip.ClearValue(IndustrialColumnResizeGrip.ColumnProperty); h.Grip.ClearValue(IsEnabledProperty);
        }
        _headers.Clear(); _headerPanel?.Children.Clear();
    }
    private void RebuildHeaders()
    {
        ClearHeaders(); UpdateWidth(); if (_headerPanel is null) return;
        foreach (var column in Columns ?? [])
        {
            var grid = new Grid();
            grid.SetBinding(WidthProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Width)) });
            var label = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
            label.SetBinding(TextBlock.TextProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Header)) });
            var glyph = new TextBlock { FontSize = 10, VerticalAlignment = VerticalAlignment.Center }; var content = new Grid { ColumnSpacing = 6 }; content.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); content.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            content.Children.Add(label); Grid.SetColumn(glyph, 1); content.Children.Add(glyph);
            var button = new Button { Content = content, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(12, 8, 12, 8), MinWidth = 0, MinHeight = 44 };
            if (Application.Current.Resources.TryGetValue("DfTableHeaderButton", out var style) && style is Style headerStyle) button.Style = headerStyle;
            button.SetBinding(PaddingProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Width)), Converter = TableCellPaddingConverter.Instance });
            RoutedEventHandler click = (_, _) => { if (_attached && IsLoaded && IsEnabled && column.CanSort && !string.IsNullOrWhiteSpace(column.Key) && Columns?.Count(c => c.Key == column.Key) == 1) SortRequested?.Invoke(this, new(column.Key, SortKey == column.Key && !IsSortDescending)); };
            if (_attached) button.Click += click;
            // The grip overlays the column's right edge; it does not steal label width.
            var grip = new IndustrialColumnResizeGrip { Column = column, Width = 12, HorizontalAlignment = HorizontalAlignment.Right };
            grip.SetBinding(IsEnabledProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.CanResize)) });
            grid.Children.Add(button); grid.Children.Add(grip); _headerPanel.Children.Add(grid); _headers.Add(new(column, grid, button, label, glyph, grip, click));
        }
        RefreshSort();
    }
    private void RefreshSort()
    {
        foreach (var h in _headers)
        {
            bool unique = !string.IsNullOrWhiteSpace(h.Column.Key) && Columns?.Count(c => c.Key == h.Column.Key) == 1;
            h.Button.IsEnabled = h.Column.CanSort && unique;
            string identity = unique ? h.Column.Key : "invalid:" + _headers.IndexOf(h);
            bool sorted = unique && h.Column.CanSort && SortKey == h.Column.Key;
            h.Glyph.Text = sorted ? IsSortDescending ? "▼" : "▲" : "";
            h.Glyph.Visibility = sorted ? Visibility.Visible : Visibility.Collapsed;
            string status = sorted ? ControlsText.Get(IsSortDescending ? "TableDescending" : "TableAscending") : "";
            AutomationProperties.SetName(h.Button, h.Column.Header + " " + status); AutomationProperties.SetAutomationId(h.Button, "TableSort." + identity);
            AutomationProperties.SetAutomationId(h.Grip, "TableResize." + identity);
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new TablePeer(this);
    private sealed class TablePeer(IndustrialDataTable owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialDataTable);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("DataTableName") : base.GetNameCore();
    }
}
