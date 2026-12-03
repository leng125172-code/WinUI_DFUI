using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
namespace WinUI.DFUI.Controls;

/// <summary>Default row presenter. A containing table supplies columns unless explicitly assigned by the consumer.</summary>
public class IndustrialTableRow : Control
{
    public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(nameof(Item), typeof(object), typeof(IndustrialTableRow), new PropertyMetadata(null));
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(object), typeof(IndustrialTableRow), new PropertyMetadata(null, OnColumnsChanged));
    private Panel? _cells;
    private ObservableCollection<IndustrialTableColumn>? _listening;
    private BindingExpression? _automaticBinding;
    public IndustrialTableRow()
    {
        DefaultStyleKey = typeof(IndustrialTableRow);
        Loaded += (_, _) =>
        {
            if (ReadLocalValue(ColumnsProperty) == DependencyProperty.UnsetValue)
                for (DependencyObject? parent = VisualTreeHelper.GetParent(this); parent is not null; parent = VisualTreeHelper.GetParent(parent))
                    if (parent is IndustrialDataTable table) { SetBinding(ColumnsProperty, new Binding { Source = table, Path = new(nameof(IndustrialDataTable.Columns)) }); _automaticBinding = GetBindingExpression(ColumnsProperty); break; }
            Attach(); Rebuild();
        };
        Unloaded += (_, _) => { Detach(); if (_automaticBinding is not null && ReferenceEquals(GetBindingExpression(ColumnsProperty), _automaticBinding)) ClearValue(ColumnsProperty); _automaticBinding = null; };
    }
    public object? Item { get => GetValue(ItemProperty); set => SetValue(ItemProperty, value); }
    public ObservableCollection<IndustrialTableColumn>? Columns { get => (ObservableCollection<IndustrialTableColumn>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    private static void OnColumnsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) { var row = (IndustrialTableRow)owner; row.Attach(); row.Rebuild(); }
    private void Detach() { if (_listening is not null) _listening.CollectionChanged -= OnCollectionChanged; _listening = null; }
    private void Attach() { Detach(); if (IsLoaded && Columns is { } columns) { _listening = columns; columns.CollectionChanged += OnCollectionChanged; } }
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => Rebuild();
    protected override void OnApplyTemplate()
    {
        var old = _cells; base.OnApplyTemplate(); _cells = GetTemplateChild("PART_Cells") as Panel;
        if (old is not null && !ReferenceEquals(old, _cells)) ClearCells(old);
        Rebuild();
    }
    private static void ClearCells(Panel panel)
    {
        foreach (var cell in panel.Children.OfType<ContentPresenter>())
        { cell.ClearValue(ContentPresenter.ContentProperty); cell.ClearValue(ContentPresenter.ContentTemplateProperty); cell.ClearValue(ContentPresenter.BorderBrushProperty); cell.ClearValue(ContentPresenter.PaddingProperty); cell.ClearValue(WidthProperty); }
        panel.Children.Clear();
    }
    private void Rebuild()
    {
        if (_cells is null) return;
        ClearCells(_cells);
        foreach (var column in Columns ?? [])
        {
            var cell = new ContentPresenter { Tag = column.Key, Padding = new Thickness(12, 8, 12, 8), MinHeight = 43, BorderThickness = new Thickness(0, 0, 1, 0), VerticalContentAlignment = VerticalAlignment.Center };
            cell.SetBinding(ContentPresenter.BorderBrushProperty, new Binding { Source = this, Path = new(nameof(BorderBrush)) });
            cell.SetBinding(ContentPresenter.PaddingProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Width)), Converter = TableCellPaddingConverter.Instance });
            cell.SetBinding(WidthProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.Width)) });
            cell.SetBinding(ContentPresenter.ContentProperty, new Binding { Source = this, Path = new(nameof(Item)) });
            cell.SetBinding(ContentPresenter.ContentTemplateProperty, new Binding { Source = column, Path = new(nameof(IndustrialTableColumn.CellTemplate)) });
            _cells.Children.Add(cell);
        }
    }
}
