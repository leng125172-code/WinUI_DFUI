using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.Gallery.Models;

[Microsoft.UI.Xaml.Data.Bindable]
public sealed partial class GalleryTableItem { }

internal sealed class GalleryTablePreview : IDisposable
{
    private bool _attached, _disposed;
    private readonly IndustrialViewState _requestedState;
    public IndustrialDataTable View { get; }
    public string Filter { get; private set; }
    public event EventHandler? Changed;
    public GalleryTablePreview(string markup, string filter)
    {
        View = (IndustrialDataTable)XamlReader.Load(markup); Filter = filter; _requestedState = View.State;
        View.Loaded += OnLoaded; View.Unloaded += OnUnloaded; Refresh();
    }
    public void SetFilter(string filter) { ObjectDisposedException.ThrowIf(_disposed, this); Filter = filter; Refresh(); Changed?.Invoke(this, EventArgs.Empty); }
    public void SetSorting(bool enabled)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        foreach (var column in View.Columns ?? []) column.CanSort = enabled;
        Changed?.Invoke(this, EventArgs.Empty);
    }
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
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true; Detach(); View.Loaded -= OnLoaded; View.Unloaded -= OnUnloaded;
        View.ItemsSource = null; View.SelectedItem = null; Changed = null;
    }
}
