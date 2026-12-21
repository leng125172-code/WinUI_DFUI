// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.LiveProperties.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.LiveProperties 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySamplePage.LiveProperties in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.LiveProperties。
//                          Map view data and interaction results to GallerySamplePage.LiveProperties.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.LiveProperties 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GallerySamplePage.LiveProperties in Pages.</para>
/// </summary>
public sealed partial class GallerySamplePage
{
    private GalleryLivePreviewOptions _liveOptions = new();

    private void LocalizeLiveOptions()
    {
        string id = _entry.Id;
        LiveProperties.Visibility = GalleryLivePreviewCode.Supports(id) ? Visibility.Visible : Visibility.Collapsed;
        LiveLabel.Header = _session.Get("LiveLabel"); LiveLabel.Text = _liveOptions.Label;
        LiveTextValue.Header = _session.Get("LiveValue"); LiveTextValue.Text = _liveOptions.TextValue;
        LiveUnit.Header = _session.Get("LiveUnit"); LiveUnit.Text = _liveOptions.Unit;
        LiveTextValue.Visibility = id == "metric" ? Visibility.Visible : Visibility.Collapsed;
        LiveUnit.Visibility = id is "metric" or "gauge" ? Visibility.Visible : Visibility.Collapsed;
        Choice(LiveStatus, "LiveStatus", GalleryLivePreviewCode.Statuses, _liveOptions.Status, id is "metric" or "status");
        Choice(LiveGaugeMode, "LiveGaugeMode", GalleryLivePreviewCode.GaugeModes, _liveOptions.GaugeMode, id == "gauge");
        Choice(LiveSeverity, "LiveSeverity", GalleryLivePreviewCode.Severities, _liveOptions.Severity, id == "feedback");
        Toggle(LiveAccent, "LiveAccent", _liveOptions.ShowAccent, id == "metric");
        Toggle(LiveIndeterminate, "LiveIndeterminate", _liveOptions.IsIndeterminate, id == "feedback");
        Toggle(LiveOpen, "LiveOpen", _liveOptions.IsOpen, id == "feedback");
        ValueLabel.Text = _session.Get("LiveValue"); AutomationProperties.SetName(Value, ValueLabel.Text);
        ValueLabel.Visibility = Value.Visibility = id is "gauge" or "feedback" ? Visibility.Visible : Visibility.Collapsed;
        Value.Value = id == "feedback" ? _liveOptions.Progress : double.IsFinite(_liveOptions.GaugeValue) ? _liveOptions.GaugeValue : 0;

        void Choice(ComboBox box, string key, IReadOnlyList<string> items, string selected, bool visible)
        {
            box.Header = _session.Get(key); box.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            box.Items.Clear();
            foreach (string item in items) box.Items.Add(new ComboBoxItem { Content = _session.Get("Live" + item), Tag = item });
            box.SelectedIndex = items.ToList().IndexOf(selected);
        }
        void Toggle(ToggleSwitch toggle, string key, bool value, bool visible)
        {
            toggle.Header = _session.Get(key); toggle.IsOn = value;
            toggle.OnContent = _session.Get("ToggleOn"); toggle.OffContent = _session.Get("ToggleOff");
            toggle.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void ApplyLiveState()
    {
        if (_entry.Id != "gauge") return;
        _liveOptions = _liveOptions with { GaugeValue = _state switch
        { "Warning" => 65, "Fault" => 90, "NoValue" => double.NaN, "Default" => 35, _ => _liveOptions.GaugeValue } };
        _syncing = true; Value.Value = double.IsFinite(_liveOptions.GaugeValue) ? _liveOptions.GaugeValue : 0; _syncing = false;
    }

    private void CreateLivePreview()
    {
        SetLiveCode(); PreviewHost.Content = (Grid)XamlReader.Load(_xaml);
    }

    private void SetLiveCode()
    {
        _xaml = GalleryLivePreviewCode.Xaml(_entry.Id, _liveOptions, _state == "Disabled");
        _csharp = GalleryLivePreviewCode.CSharp(_xaml);
    }

    private void UpdateLivePreview()
    {
        if (!GalleryLivePreviewCode.Supports(_entry.Id) || PreviewHost.Content is not Grid root) return;
        bool enabled = _state != "Disabled";
        switch (root.FindName("LiveSample"))
        {
            case IndustrialMetricCard metric:
                metric.Title = _liveOptions.Label; metric.Value = _liveOptions.TextValue; metric.Unit = _liveOptions.Unit;
                metric.Status = Enum.Parse<IndustrialStatus>(_liveOptions.Status); metric.ShowAccent = _liveOptions.ShowAccent; metric.IsEnabled = enabled;
                break;
            case IndustrialStatusBadge badge:
                badge.Label = _liveOptions.Label; badge.Status = Enum.Parse<IndustrialStatus>(_liveOptions.Status); badge.IsEnabled = enabled;
                break;
            case IndustrialRadialGauge gauge:
                gauge.Label = _liveOptions.Label; gauge.Unit = _liveOptions.Unit; gauge.Value = _liveOptions.GaugeValue;
                gauge.Mode = Enum.Parse<IndustrialGaugeMode>(_liveOptions.GaugeMode); gauge.IsEnabled = enabled;
                break;
        }
        if (root.FindName("LiveProgress") is ProgressBar progress)
        {
            progress.Value = _liveOptions.Progress; progress.IsIndeterminate = _liveOptions.IsIndeterminate; progress.IsEnabled = enabled;
        }
        if (root.FindName("LiveInfo") is InfoBar info)
        {
            info.Title = _liveOptions.Label; info.Severity = Enum.Parse<InfoBarSeverity>(_liveOptions.Severity);
            info.IsOpen = _liveOptions.IsOpen; info.IsEnabled = enabled;
        }
        PreviewHost.IsEnabled = enabled;
        SetLiveCode(); Copied.Text = Outcome.Text = ""; ShowCode();
    }

    private void OnLiveText(object sender, TextChangedEventArgs args)
    {
        if (_syncing) return;
        _liveOptions = _liveOptions with { Label = LiveLabel.Text, TextValue = LiveTextValue.Text, Unit = LiveUnit.Text };
        UpdateLivePreview();
    }
    private void OnLiveChoice(object sender, SelectionChangedEventArgs args)
    {
        if (_syncing || sender is not ComboBox { SelectedItem: ComboBoxItem { Tag: string value } } box) return;
        if (ReferenceEquals(box, LiveStatus)) _liveOptions = _liveOptions with { Status = value };
        else if (ReferenceEquals(box, LiveGaugeMode)) _liveOptions = _liveOptions with { GaugeMode = value };
        else if (ReferenceEquals(box, LiveSeverity)) _liveOptions = _liveOptions with { Severity = value };
        UpdateLivePreview();
    }
    private void OnLiveToggle(object sender, RoutedEventArgs args)
    {
        if (_syncing) return;
        _liveOptions = _liveOptions with { ShowAccent = LiveAccent.IsOn, IsIndeterminate = LiveIndeterminate.IsOn, IsOpen = LiveOpen.IsOn };
        UpdateLivePreview();
    }
}
