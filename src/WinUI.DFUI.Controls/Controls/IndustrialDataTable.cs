using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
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
    private bool _attached;
    public IndustrialDataTable()
    {
        DefaultStyleKey = typeof(IndustrialDataTable); Columns = [];
        Loaded += (_, _) => { _attached = true; AttachColumns(); AttachList(); RebuildHeaders(); };
        Unloaded += (_, _) => { _attached = false; DetachColumns(); if (_list is not null) _list.ItemClick -= OnItemClick; foreach (var h in _headers) h.Button.Click -= h.Click; };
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
        if (previous is not null) previous.ItemClick -= OnItemClick;
        ClearHeaders(); base.OnApplyTemplate(); _list = GetTemplateChild("PART_List") as ListView; _state = GetTemplateChild("PART_State") as IndustrialStateView; _headerPanel = GetTemplateChild("PART_Headers") as Panel;
        if (previous is not null && !ReferenceEquals(previous, _list))
        { previous.ClearValue(ListView.SelectedItemProperty); previous.ClearValue(ListView.ItemsSourceProperty); previous.IsEnabled = false; }
        if (state is not null && !ReferenceEquals(state, _state)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        AttachList(); RebuildHeaders();
    }
    private void AttachList() { if (_list is not null) { _list.ItemClick -= OnItemClick; if (_attached) _list.ItemClick += OnItemClick; } }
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
            h.Button.Click -= h.Click; h.Button.ClearValue(IsEnabledProperty); h.Button.IsEnabled = false; h.Grid.ClearValue(WidthProperty); h.Label.ClearValue(TextBlock.TextProperty); h.Grip.ClearValue(IndustrialColumnResizeGrip.ColumnProperty); h.Grip.ClearValue(IsEnabledProperty);
        }
        _headers.Clear(); _headerPanel?.Children.Clear();
    }
    private void RebuildHeaders()
    {
        ClearHeaders(); UpdateWidth(); if (_headerPanel is null) return;
        foreach (var column in Columns ?? [])
        {
            var grid = new Grid(); grid.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); grid.ColumnDefinitions.Add(new() { Width = new(12) });
            grid.SetBinding(WidthProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Width)) });
            var label = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
            label.SetBinding(TextBlock.TextProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Header)) });
            var glyph = new TextBlock(); var content = new Grid { ColumnSpacing = 6 }; content.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); content.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            content.Children.Add(label); Grid.SetColumn(glyph, 1); content.Children.Add(glyph);
            var button = new Button { Content = content, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8), MinWidth = 0, MinHeight = 38 };
            if (Application.Current.Resources.TryGetValue("DfPlainButton", out var style) && style is Style headerStyle) button.Style = headerStyle;
            RoutedEventHandler click = (_, _) => { if (_attached && IsLoaded && IsEnabled && column.CanSort && !string.IsNullOrWhiteSpace(column.Key) && Columns?.Count(c => c.Key == column.Key) == 1) SortRequested?.Invoke(this, new(column.Key, SortKey == column.Key && !IsSortDescending)); };
            if (_attached) button.Click += click;
            var grip = new IndustrialColumnResizeGrip { Column = column, Width = 12, HorizontalAlignment = HorizontalAlignment.Stretch };
            grip.SetBinding(IsEnabledProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.CanResize)) });
            grid.Children.Add(button); Grid.SetColumn(grip, 1); grid.Children.Add(grip); _headerPanel.Children.Add(grid); _headers.Add(new(column, grid, button, label, glyph, grip, click));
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
            h.Glyph.Text = SortKey == h.Column.Key ? IsSortDescending ? "▼" : "▲" : "";
            string status = SortKey == h.Column.Key ? ControlsText.Get(IsSortDescending ? "TableDescending" : "TableAscending") : "";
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
