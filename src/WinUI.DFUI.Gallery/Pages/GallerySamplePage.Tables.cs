using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GallerySamplePage
{
    private GalleryTableOptions _tableOptions = new();
    private GalleryTablePreview? _tablePreview;
    private bool _tableUpdating;
    private void LocalizeTableOptions()
    {
        TableProperties.Visibility = _entry.Id == "table" ? Visibility.Visible : Visibility.Collapsed;
        TableFilter.Header = _session.Get("TableFilter"); TableFilter.PlaceholderText = "LINE / ASSEMBLY / READY";
        TableFilter.Text = _tableOptions.Filter; TableSorting.Header = _session.Get("TableSorting"); TableSorting.IsOn = _tableOptions.CanSort;
        TableResizing.Header = _session.Get("TableResizing"); TableResizing.IsOn = _tableOptions.CanResize;
        TableSorting.OnContent = TableResizing.OnContent = _session.Get("ToggleOn");
        TableSorting.OffContent = TableResizing.OffContent = _session.Get("ToggleOff");
        TableWidthLabel.Text = _session.Get("TableWidth"); TableWidth.Value = _tableOptions.IdWidth;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(TableWidth, _session.Get("TableWidth"));
        TableHint.Text = _session.Get("TableHint"); UpdateTableCount();
    }
    private void CreateTablePreview()
    {
        _xaml = GalleryTableCode.Xaml(_tableOptions, _state, _session.Get);
        _tablePreview = new(_xaml, _tableOptions.Filter);
        _tablePreview.Changed += OnTableChanged;
        PreviewHost.Content = _tablePreview.View;
        _csharp = GalleryTableCode.CSharp(_xaml, _tableOptions.Filter); UpdateTableCount();
    }
    private void ReleaseTablePreview()
    {
        if (_tablePreview is null) return;
        _tablePreview.Changed -= OnTableChanged; _tablePreview.Dispose(); _tablePreview = null;
    }
    private void OnTableChanged(object? sender, EventArgs args)
    {
        if (!ReferenceEquals(sender, _tablePreview) || _tablePreview?.View.Columns is not { Count: 4 } columns) return;
        _tableOptions = new(_tablePreview.Filter, _tablePreview.View.SortKey, _tablePreview.View.IsSortDescending,
            columns.All(c => c.CanSort), columns.All(c => c.CanResize), columns[0].Width, columns[1].Width, columns[2].Width, columns[3].Width);
        _tableUpdating = true; TableWidth.Value = _tableOptions.IdWidth; _tableUpdating = false;
        _xaml = GalleryTableCode.Xaml(_tableOptions, _state, _session.Get);
        _csharp = GalleryTableCode.CSharp(_xaml, _tableOptions.Filter);
        Copied.Text = Outcome.Text = ""; UpdateTableCount(); ShowCode();
    }
    private void UpdateTableCount() => TableCount.Text = string.Format(CultureInfo.CurrentCulture, _session.Get("TableCount"),
        GalleryTableData.Query(_tableOptions.Filter, _tableOptions.SortKey, _tableOptions.Descending).Count, GalleryTableData.Rows.Count);
    private void OnTableFilter(object sender, TextChangedEventArgs args)
    { if (!_syncing && !_tableUpdating) _tablePreview?.SetFilter(TableFilter.Text); }
    private void OnTableSorting(object sender, RoutedEventArgs args)
    { if (!_syncing && !_tableUpdating) _tablePreview?.SetSorting(TableSorting.IsOn); }
    private void OnTableResizing(object sender, RoutedEventArgs args)
    { if (!_syncing && !_tableUpdating) _tablePreview?.SetResizing(TableResizing.IsOn); }
    private void OnTableWidth(object sender, RangeBaseValueChangedEventArgs args)
    {
        if (!_syncing && !_tableUpdating && _tablePreview?.View.Columns is { Count: > 0 } columns)
            columns[0].Width = args.NewValue;
    }
}
