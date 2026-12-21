// ============================================================================
// 文件名称 / File Name   : IndustrialTableRow.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 TableRow 的表格列与行数据。
//                          Coordinates table columns and rows for TableRow in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TableRow。
//                          Map view data and interaction results to TableRow.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 TableRow 的表格列与行数据。
/// <para>Default row presenter. A containing table supplies columns unless explicitly assigned by the consumer.</para>
/// </summary>
public class IndustrialTableRow : Control
{
    /// <summary>
    /// Item 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Item uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemProperty = DependencyProperty.Register(nameof(Item), typeof(object), typeof(IndustrialTableRow), new PropertyMetadata(null));
    /// <summary>
    /// Columns 的元数据默认值为 <c>null</c>，有效值变化时调用 OnColumnsChanged。
    /// <para>Columns defaults to <c>null</c> in metadata. Effective changes invoke OnColumnsChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ColumnsProperty = DependencyProperty.Register(nameof(Columns), typeof(object), typeof(IndustrialTableRow), new PropertyMetadata(null, OnColumnsChanged));
    private Panel? _cells;
    private ObservableCollection<IndustrialTableColumn>? _listening;
    private BindingExpression? _automaticBinding;
    /// <summary>
    /// 建立 IndustrialTableRow 的初始状态，供表格列与行数据使用。
    /// <para>Prepares the initial IndustrialTableRow state for table columns and rows.</para>
    /// </summary>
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
    /// <summary>
    /// 允许页面通过 Item 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom item content for the control template.</para>
    /// </summary>
    public object? Item { get => GetValue(ItemProperty); set => SetValue(ItemProperty, value); }
    /// <summary>
    /// 由 IndustrialTableRow 的绑定或样式提供 Columns，本地赋值时注意依赖属性优先级。
    /// <para>Controls columns on IndustrialTableRow. Local values take precedence over styles.</para>
    /// </summary>
    public ObservableCollection<IndustrialTableColumn>? Columns { get => (ObservableCollection<IndustrialTableColumn>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    private static void OnColumnsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) { var row = (IndustrialTableRow)owner; row.Attach(); row.Rebuild(); }
    private void Detach() { if (_listening is not null) _listening.CollectionChanged -= OnCollectionChanged; _listening = null; }
    private void Attach() { Detach(); if (IsLoaded && Columns is { } columns) { _listening = columns; columns.CollectionChanged += OnCollectionChanged; } }
    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args) => Rebuild();
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
