// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.Activities.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.Activities 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySamplePage.Activities in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.Activities。
//                          Map view data and interaction results to GallerySamplePage.Activities.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.Activities 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GallerySamplePage.Activities in Pages.</para>
/// </summary>
public sealed partial class GallerySamplePage
{
    private bool _notificationHistory = true;
    private int _taskMaximum = 3;
    private void LocalizeActivityOptions()
    {
        ActivityHint.Visibility = _entry.Id is "notifications" or "tasks" ? Visibility.Visible : Visibility.Collapsed;
        ActivityHint.Text = _session.Get("ActivityHint");
        NotificationHistory.Visibility = _entry.Id == "notifications" ? Visibility.Visible : Visibility.Collapsed;
        NotificationHistory.Header = _session.Get("NotificationHistory"); NotificationHistory.IsOn = _notificationHistory;
        NotificationHistory.OnContent = _session.Get("ToggleOn"); NotificationHistory.OffContent = _session.Get("ToggleOff");
        TaskMaximumProperties.Visibility = _entry.Id == "tasks" ? Visibility.Visible : Visibility.Collapsed;
        TaskMaximumLabel.Text = _session.Get("TaskMaximum"); TaskMaximum.Value = _taskMaximum;
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(TaskMaximum, _session.Get("TaskMaximum"));
    }
    private void ApplyActivityOptions()
    {
        if (_preview is null || _entry.Id is not ("notifications" or "tasks")) return;
        if (_preview.View is IndustrialNotificationCenter center) center.IncludeHistory = _notificationHistory;
        if (_preview.View is IndustrialTaskPanel panel) panel.MaximumItems = _taskMaximum;
        _xaml = GalleryActivityCode.Xaml(_preview.Xaml, _entry.Id, _notificationHistory, _taskMaximum);
        _csharp = GalleryActivityCode.CSharp(_xaml, _entry.Id, _session.Get(_entry.TitleKey), _session.Get(_entry.DescriptionKey));
    }
    private void OnNotificationHistory(object sender, RoutedEventArgs args)
    { if (!_syncing) { _notificationHistory = NotificationHistory.IsOn; ApplyActivityOptions(); Copied.Text = ""; ShowCode(); } }
    private void OnTaskMaximum(object sender, RangeBaseValueChangedEventArgs args)
    { if (!_syncing) { _taskMaximum = (int)args.NewValue; ApplyActivityOptions(); Copied.Text = ""; ShowCode(); } }
}
