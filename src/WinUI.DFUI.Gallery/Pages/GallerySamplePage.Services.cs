// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.Services.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.Services 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySamplePage.Services in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.Services。
//                          Map view data and interaction results to GallerySamplePage.Services.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.Services 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GallerySamplePage.Services in Pages.</para>
/// </summary>
public sealed partial class GallerySamplePage
{
    private string _action = "";
    private double _serviceValue = double.NaN;
    private bool _serviceValueInitialized;
    private TextBox? _serviceInput;
    private void AttachServiceInput()
    {
        ServiceValue.ApplyTemplate();
        var input = FindInput(ServiceValue);
        if (ReferenceEquals(input, _serviceInput)) return;
        DetachServiceInput(); _serviceInput = input;
        if (_serviceInput is not null) _serviceInput.TextChanged += OnServiceText;
    }
    private void DetachServiceInput()
    {
        if (_serviceInput is not null) _serviceInput.TextChanged -= OnServiceText;
        _serviceInput = null;
    }
    private static TextBox? FindInput(DependencyObject root)
    {
        if (root is TextBox input) return input;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            if (FindInput(VisualTreeHelper.GetChild(root, i)) is { } child) return child;
        return null;
    }
    private void OnServiceText(object sender, TextChangedEventArgs args) => RefreshServiceInput();
    private void LocalizeServiceOptions()
    {
        var actions = GalleryServiceActions.For(_entry.Id);
        ServiceAction.Header = _session.Get("ServiceAction"); ServiceAction.Items.Clear();
        foreach (string action in actions) ServiceAction.Items.Add(new ComboBoxItem { Content = _session.Get("Action" + action), Tag = action });
        int index = actions.ToList().IndexOf(_action);
        ServiceAction.SelectedIndex = index >= 0 ? index : actions.Count > 0 ? 0 : -1;
        _action = (ServiceAction.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
        ServiceAction.Visibility = actions.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (!_serviceValueInitialized)
        {
            _serviceValue = _entry.Id == "sqlite" ? 5000 : 30;
            ServiceValue.Minimum = _entry.Id == "sqlite" ? 100 : 1; ServiceValue.Maximum = _entry.Id == "sqlite" ? 200000 : 3600;
            ServiceValue.Value = _serviceValue;
            _serviceValueInitialized = true;
        }
        ServiceValue.Header = _session.Get(_entry.Id == "sqlite" ? "RowCount" : "Interval");
        UpdateServiceValueVisibility();
    }
    private void OnServiceAction(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || ServiceAction.SelectedItem is not ComboBoxItem { Tag: string action }) return;
        _action = action; Copied.Text = Outcome.Text = "";
        UpdateServiceValueVisibility(); ReadServiceValue(); UpdateServiceCode(); ShowCode();
    }
    private void UpdateServiceValueVisibility()
    {
        ServiceValue.Visibility = GalleryServiceNumber.IsRequired(_action) ? Visibility.Visible : Visibility.Collapsed;
        if (ServiceValue.Visibility == Visibility.Visible) AttachServiceInput();
    }
    private void OnServiceValue(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_syncing) return;
        RefreshServiceInput();
    }
    private void ReadServiceValue() => _serviceValue = GalleryServiceNumber.TryRead(_action, _serviceInput?.Text ?? ServiceValue.Text,
        CultureInfo.CurrentCulture, out int count) ? count : double.NaN;
    private void RefreshServiceInput()
    {
        if (_syncing) return;
        ReadServiceValue(); Copied.Text = Outcome.Text = ""; UpdateServiceCode(); ShowCode();
    }
    private bool ServiceInputValid => !GalleryServiceNumber.IsRequired(_action) || GalleryServiceNumber.TryGetCount(_action, _serviceValue, out _);
    private void UpdateServiceAvailability()
    {
        bool service = GalleryServiceActions.For(_entry.Id).Count > 0;
        bool valid = !service || ServiceInputValid;
        ServiceAction.IsEnabled = ServiceValue.IsEnabled = !_busy;
        Role.IsEnabled = AccessRequiredRole.IsEnabled = AccessPermission.IsEnabled = AccessMode.IsEnabled = !_busy;
        Run.IsEnabled = !_busy && _state != "Disabled" && valid;
        CancelRun.Visibility = _busy ? Visibility.Visible : Visibility.Collapsed;
        CancelRun.IsEnabled = _busy;
        ServiceValidation.Visibility = service && !valid ? Visibility.Visible : Visibility.Collapsed;
        if (service)
        {
            Copy.IsEnabled = valid;
            if (!valid)
            {
                var bounds = GalleryServiceNumber.Bounds(_action);
                ServiceValidation.Text = string.Format(CultureInfo.CurrentCulture, _session.Get("ServiceIntegerRequired"), bounds.Minimum, bounds.Maximum);
            }
        }
    }
    private int SampleCount()
    {
        if (!GalleryServiceNumber.TryGetCount(_action, _serviceValue, out int count))
            throw new ArgumentOutOfRangeException(nameof(_serviceValue));
        return count;
    }
    private void UpdateServiceCode()
    {
        UpdateServiceAvailability();
        if (GalleryServiceActions.For(_entry.Id).Count == 0) return;
        if (!ServiceInputValid) { _csharp = "// " + ServiceValidation.Text; return; }
        string number = GalleryServiceNumber.IsRequired(_action) ? SampleCount().ToString(CultureInfo.InvariantCulture) : "";
        _csharp = _action switch
        {
            "Confirm" or "Text" or "Number" => GalleryWindowCode.Context + "var result = await window.ShowAsync(new() { Kind = DfuiDialogKind." + (_action == "Text" ? "TextInput" : _action == "Number" ? "NumberInput" : "Confirmation") + ", Title = \"DFUI\", Minimum = 0, Maximum = 100 });",
            "Open" or "SavePath" or "Folder" => GalleryWindowCode.Context + "var result = await window.PickAsync(new() { Kind = DfuiFilePickerKind." + (_action == "Open" ? "OpenFile" : _action == "Folder" ? "Folder" : "SaveFilePath") + ", Extensions = [\".txt\"], SuggestedFileName = \"gallery-sample.txt\" });\n// SaveFilePath selects a path; it does not create or overwrite a file.",
            "Busy" => GalleryWindowCode.Context + "await window.RunBusyAsync(new() { Title = \"DFUI\" },\n    token => System.Threading.Tasks.Task.Delay(System.TimeSpan.FromSeconds(5), token));",
            "ReadConfig" => "var snapshot = services.GetRequiredService<IDfuiConfigStore>().Snapshot;\n// Framework fields are immutable; do not display account data in a public preview.",
            "ReadOptions" => "var options = services.GetRequiredService<IDfuiWritableOptions<GallerySampleOptions>>();\nvar snapshot = options.Value;\n// Value is an independent snapshot; writing it directly does not persist changes.",
            "WriteOptions" => "// builder.AddDfuiWritableOptions<GallerySampleOptions>(\"GallerySample\");\nvar options = services.GetRequiredService<IDfuiWritableOptions<GallerySampleOptions>>();\nawait options.UpdateAsync(value => value.Interval = " + number + ", cancellationToken);\nvar persisted = options.Value.Interval;",
            "SqliteCache" => "var store = services.GetRequiredService<IDfuiSqliteStore>();\nawait store.SetCacheAsync(\"gallery.sample\", \"{\\\"value\\\":35}\", TimeSpan.FromMinutes(5), cancellationToken);\nvar committed = await store.GetCacheAsync(\"gallery.sample\", cancellationToken);",
            "SqliteStats" => "var stats = await services.GetRequiredService<IDfuiSqliteStore>().GetStatsAsync(cancellationToken);",
            "SqliteAudit" => "var audit = services.GetRequiredService<IDfuiAuditStore>();\nif (!audit.EnqueueAudit(\"gallery-sample\", \"Sample\", \"Gallery.Audit\", \"Gallery\"))\n    throw new InvalidOperationException(\"Audit admission failed\");\nawait services.GetRequiredService<IDfuiSqliteStore>().FlushAsync(cancellationToken);\nvar integrity = await audit.VerifyIntegrityAsync(cancellationToken);\n// Show Enabled / IsValid honestly; disabled integrity is not a successful check.",
            "SqliteBenchmark" => "// Private temporary WAL database, automatically cleaned up.\n// Initialization, inserts and cleanup all run off the UI thread.\nvar result = await DfuiSqliteBenchmark.RunAsync(" + number + ", cancellationToken);",
            _ => _csharp
        };
    }
    private async Task<string> RunServiceActionAsync(IDfuiDialogWindow? window, string entryId, string action, int count, CancellationToken token)
    {
        var entry = GalleryCatalog.Find(entryId);
        if (entryId == "configuration")
        {
            if (action == "ReadConfig")
            {
                var snapshot = _services.GetRequiredService<IDfuiConfigStore>().Snapshot;
                return string.Format(CultureInfo.CurrentCulture, _session.Get("ConfigResult"), snapshot.SchemaVersion, snapshot.ThemeMode, snapshot.AccentColorHex);
            }
            var options = _services.GetRequiredService<IDfuiWritableOptions<GallerySampleOptions>>();
            if (action == "WriteOptions") await options.UpdateAsync(o => o.Interval = count, token);
            return string.Format(CultureInfo.CurrentCulture, _session.Get("OptionsResult"), options.Value.Interval);
        }
        if (entryId == "sqlite")
        {
            var store = _services.GetRequiredService<IDfuiSqliteStore>();
            if (action == "SqliteCache")
            {
                await store.SetCacheAsync("gallery.sample", "{\"value\":35}", TimeSpan.FromMinutes(5), token);
                return await store.GetCacheAsync("gallery.sample", token) ?? _session.Get("Failed");
            }
            if (action == "SqliteBenchmark")
            {
                var result = await DfuiSqliteBenchmark.RunAsync(count, token);
                return string.Format(CultureInfo.CurrentCulture, _session.Get("BenchmarkResult"), result.RowCount, result.JournalMode, result.TotalElapsedMilliseconds);
            }
            if (action == "SqliteAudit")
            {
                var audit = _services.GetRequiredService<IDfuiAuditStore>();
                if (!audit.EnqueueAudit("gallery-sample", "Sample", "Gallery.Audit", "Gallery")) throw new InvalidOperationException("Audit admission failed.");
                await store.FlushAsync(token);
                var result = await audit.VerifyIntegrityAsync(token);
                string state = !result.Enabled ? "IntegrityDisabled" : result.IsValid == true ? "IntegrityValid" : result.IsValid == false ? "IntegrityInvalid" : "IntegrityUnknown";
                return string.Format(CultureInfo.CurrentCulture, _session.Get("AuditResult"), _session.Get(state), result.VerifiedRows);
            }
            var stats = await store.GetStatsAsync(token);
            return string.Format(CultureInfo.CurrentCulture, _session.Get("StatsResult"), stats.JournalMode, stats.AuditRowCount, stats.TelemetryRowCount);
        }
        if (window is null) throw new InvalidOperationException("No dialog window is attached.");
        if (action is "Open" or "SavePath" or "Folder")
        {
            var result = await window.PickAsync(new() { Kind = action == "Open" ? DfuiFilePickerKind.OpenFile : action == "Folder" ? DfuiFilePickerKind.Folder : DfuiFilePickerKind.SaveFilePath,
                Extensions = [".txt"], SuggestedFileName = "gallery-sample.txt", FileTypeDescription = _session.Get("ExampleFile") }, token);
            return _session.Get("Dialog" + result.Status) + (result.Paths.Count > 0 ? " / " + string.Join(", ", result.Paths.Select(Path.GetFileName)) : "");
        }
        if (action == "Busy")
        {
            var result = await window.RunBusyAsync(new() { Title = _session.Get(entry.TitleKey), Message = _session.Get("Working") }, delay => Task.Delay(TimeSpan.FromSeconds(5), delay), token);
            return _session.Get("Dialog" + result);
        }
        var response = await window.ShowAsync(new() { Kind = action == "Text" ? DfuiDialogKind.TextInput : action == "Number" ? DfuiDialogKind.NumberInput : DfuiDialogKind.Confirmation,
            Title = _session.Get(entry.TitleKey), Message = _session.Get(entry.DescriptionKey), InitialText = "LINE-A", InitialNumber = 35, Minimum = 0, Maximum = 100 }, token);
        return _session.Get("Dialog" + response.Status) + (response.Text is not null ? " / " + response.Text : response.Number is { } number ? " / " + number.ToString(CultureInfo.CurrentCulture) : "");
    }
}
