// ============================================================================
// 文件名称 / File Name   : GalleryTablePreview.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryTablePreview 的表格列与行数据。
//                          Coordinates table columns and rows for GalleryTablePreview in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryTablePreview。
//                          Map view data and interaction results to GalleryTablePreview.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.Gallery.Models;

internal sealed class GalleryTablePreview : IDisposable
{
    private bool _attached, _disposed;
    private readonly IndustrialViewState _requestedState;
    /// <summary>
    /// 供 GalleryTablePreview 处理表格列与行数据时使用的 View，按 IndustrialDataTable 契约传递。
    /// <para>Carries view as IndustrialDataTable for table columns and rows in GalleryTablePreview.</para>
    /// </summary>
    public IndustrialDataTable View { get; }
    /// <summary>
    /// 供 GalleryTablePreview 处理表格列与行数据时使用的 Filter，按 string 契约传递。
    /// <para>Carries filter as string for table columns and rows in GalleryTablePreview.</para>
    /// </summary>
    public string Filter { get; private set; }
    /// <summary>
    /// 在 GalleryTablePreview 的 Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies GalleryTablePreview subscribers of Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler? Changed;
    /// <summary>
    /// 为 GalleryTablePreview 绑定本次使用的依赖与初始条件（markup, filter）。
    /// <para>Initializes GalleryTablePreview with the supplied markup, filter context.</para>
    /// </summary>
    /// <param name="markup">传给 Load 的 string 输入。 / string input to Load.</param>
    /// <param name="filter">用于初始化 Filter 的 string 值。 / string value used to initialize Filter.</param>
    public GalleryTablePreview(string markup, string filter)
    {
        View = (IndustrialDataTable)XamlReader.Load(markup); Filter = filter; _requestedState = View.State;
        View.Loaded += OnLoaded; View.Unloaded += OnUnloaded; Refresh();
    }
    /// <summary>
    /// GalleryTablePreview 处理 Set Filter 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Uses ThrowIf in the GalleryTablePreview path for set filter.</para>
    /// </summary>
    /// <param name="filter">用于初始化 Filter 的 string 值。 / string value used to initialize Filter.</param>
    public void SetFilter(string filter) { ObjectDisposedException.ThrowIf(_disposed, this); Filter = filter; Refresh(); Changed?.Invoke(this, EventArgs.Empty); }
    /// <summary>
    /// GalleryTablePreview 处理 Set Sorting 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Uses ThrowIf in the GalleryTablePreview path for set sorting.</para>
    /// </summary>
    /// <param name="enabled">用于初始化 CanSort 的 bool 值。 / bool value used to initialize CanSort.</param>
    public void SetSorting(bool enabled)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var column in View.Columns ?? []) column.CanSort = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
    /// <summary>
    /// GalleryTablePreview 处理 Set Resizing 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Uses ThrowIf in the GalleryTablePreview path for set resizing.</para>
    /// </summary>
    /// <param name="enabled">用于初始化 CanResize 的 bool 值。 / bool value used to initialize CanResize.</param>
    public void SetResizing(bool enabled)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var column in View.Columns ?? []) column.CanResize = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_disposed || _attached) return;
        _attached = true; View.SortRequested += OnSort;
        foreach (var column in View.Columns ?? []) column.PropertyChanged += OnColumn;
    }
    private void OnUnloaded(object sender, RoutedEventArgs args) => Detach();
    private void Detach()
    {
        if (!_attached) return;
        _attached = false; View.SortRequested -= OnSort;
        foreach (var column in View.Columns ?? []) column.PropertyChanged -= OnColumn;
    }
    private void OnColumn(object? sender, PropertyChangedEventArgs args)
    { if (!_disposed && args.PropertyName == nameof(IndustrialTableColumn.Width)) Changed?.Invoke(this, EventArgs.Empty); }
    private void OnSort(object? sender, IndustrialTableSortRequest request)
    {
        if (_disposed || !_attached || !View.IsEnabled || View.State != IndustrialViewState.Content
            || View.Columns?.Count(c => c.Key == request.Key && c.CanSort) != 1) return;
        View.SortKey = request.Key; View.IsSortDescending = request.Descending; Refresh(); Changed?.Invoke(this, EventArgs.Empty);
    }
    private void Refresh()
    {
        var selected = View.SelectedItem as GalleryTableItem;
        var rows = GalleryTableData.Query(Filter, View.SortKey, View.IsSortDescending);
        View.ItemsSource = rows;
        View.SelectedItem = selected is null ? null : rows.FirstOrDefault(row => row.Id == selected.Id);
        View.State = _requestedState == IndustrialViewState.Content && rows.Count == 0 ? IndustrialViewState.Empty : _requestedState;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; Detach(); View.Loaded -= OnLoaded; View.Unloaded -= OnUnloaded;
        View.ItemsSource = null; View.SelectedItem = null; Changed = null;
    }
}
