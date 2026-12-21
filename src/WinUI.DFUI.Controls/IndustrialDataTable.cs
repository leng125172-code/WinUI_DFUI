// ============================================================================
// 文件名称 / File Name   : IndustrialDataTable.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 DataTable 的表格列与行数据。
//                          Coordinates table columns and rows for DataTable in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 DataTable。
//                          Map view data and interaction results to DataTable.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Controls 中组织 DataTable 的表格列与行数据。
/// <para>Read-only table presentation over a native virtualizing list. Applications own queries, selection policy and column state.</para>
/// </summary>
public class IndustrialDataTable : Control
{
    /// <summary>
    /// Columns 的元数据默认值为 <c>null</c>，有效值变化时调用 OnColumnsChanged。
    /// <para>Columns defaults to <c>null</c> in metadata. Effective changes invoke OnColumnsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null, OnColumnsChanged));
    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    /// <summary>
    /// SelectedItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>SelectedItem uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    /// <summary>
    /// State 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialViewState.Empty</c>。
    /// <para>State uses the metadata default <c>IndustrialViewState.Empty</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialDataTable), new PropertyMetadata(IndustrialViewState.Empty));
    /// <summary>
    /// 供 IndustrialDataTable 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialDataTable.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialDataTable), new PropertyMetadata(""));
    /// <summary>
    /// RetryCommand 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RetryCommand uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    /// <summary>
    /// Header 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Header uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    /// <summary>
    /// Footer 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Footer uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialDataTable), new PropertyMetadata(null));
    /// <summary>
    /// 供 IndustrialDataTable 的绑定和样式定位 SortKey 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialDataTable.SortKey. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SortKeyProperty = DependencyProperty.Register(nameof(SortKey), typeof(string), typeof(IndustrialDataTable), new PropertyMetadata("", OnSortChanged));
    /// <summary>
    /// IsSortDescending 的元数据默认值为 <c>false</c>，有效值变化时调用 OnSortChanged。
    /// <para>IsSortDescending defaults to <c>false</c> in metadata. Effective changes invoke OnSortChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IsSortDescendingProperty = DependencyProperty.Register(nameof(IsSortDescending), typeof(bool), typeof(IndustrialDataTable), new PropertyMetadata(false, OnSortChanged));
    /// <summary>
    /// TotalColumnWidth 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>16d</c>。
    /// <para>TotalColumnWidth uses the metadata default <c>16d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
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
    /// <summary>
    /// 建立 IndustrialDataTable 的初始状态，供表格列与行数据使用。
    /// <para>Prepares the initial IndustrialDataTable state for table columns and rows.</para>
    /// </summary>
    public IndustrialDataTable()
    {
        DefaultStyleKey = typeof(IndustrialDataTable); Columns = [];
        Loaded += (_, _) => { _attached = true; AttachColumns(); AttachList(); AttachGeometry(); RebuildHeaders(); };
        Unloaded += (_, _) => { _attached = false; DetachColumns(); DetachVerticalScroll(); DetachGeometry(); if (_list is not null) { _list.ItemClick -= OnItemClick; _list.Loaded -= OnListLoaded; } foreach (var h in _headers) h.Button.Click -= h.Click; };
    }
    /// <summary>
    /// 由 IndustrialDataTable 的绑定或样式提供 Columns，本地赋值时注意依赖属性优先级。
    /// <para>Controls columns on IndustrialDataTable. Local values take precedence over styles.</para>
    /// </summary>
    public ObservableCollection<IndustrialTableColumn>? Columns { get => (ObservableCollection<IndustrialTableColumn>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    /// <summary>
    /// 允许页面通过 ItemsSource 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items source content for the control template.</para>
    /// </summary>
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>
    /// 允许页面通过 SelectedItem 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom selected item content for the control template.</para>
    /// </summary>
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public IndustrialViewState State { get => (IndustrialViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    /// <summary>
    /// 将 Retry 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates retry to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    /// <summary>
    /// 允许页面通过 Header 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom header content for the control template.</para>
    /// </summary>
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    /// <summary>
    /// 允许页面通过 Footer 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom footer content for the control template.</para>
    /// </summary>
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    /// <summary>
    /// 由 IndustrialDataTable 的绑定或样式提供 SortKey，本地赋值时注意依赖属性优先级。
    /// <para>Controls sort key on IndustrialDataTable. Local values take precedence over styles.</para>
    /// </summary>
    public string SortKey { get => (string)GetValue(SortKeyProperty); set => SetValue(SortKeyProperty, value); }
    /// <summary>
    /// 控制 Is Sort Descending 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is sort descending behavior using the effective template value.</para>
    /// </summary>
    public bool IsSortDescending { get => (bool)GetValue(IsSortDescendingProperty); set => SetValue(IsSortDescendingProperty, value); }
    /// <summary>
    /// 由 IndustrialDataTable 的绑定或样式提供 TotalColumnWidth，本地赋值时注意依赖属性优先级。
    /// <para>Controls total column width on IndustrialDataTable. Local values take precedence over styles.</para>
    /// </summary>
    public double TotalColumnWidth => (double)GetValue(TotalColumnWidthProperty);
    /// <summary>
    /// 在 IndustrialDataTable 的 Sort Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialDataTable subscribers of Sort Requested. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<IndustrialTableSortRequest>? SortRequested;
    /// <summary>
    /// 在 IndustrialDataTable 的 Item Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IndustrialDataTable subscribers of Item Invoked. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<object>? ItemInvoked;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new TablePeer(this);
    private sealed class TablePeer(IndustrialDataTable owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialDataTable);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("DataTableName") : base.GetNameCore();
    }
}
