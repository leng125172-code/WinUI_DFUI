// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.Tables.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.Tables 的表格列与行数据。
//                          Coordinates table columns and rows for GallerySamplePage.Tables in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.Tables。
//                          Map view data and interaction results to GallerySamplePage.Tables.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.Tables 的表格列与行数据。
/// <para>Coordinates table columns and rows for GallerySamplePage.Tables in Pages.</para>
/// </summary>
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
