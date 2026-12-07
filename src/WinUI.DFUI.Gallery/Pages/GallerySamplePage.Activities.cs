using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls.Primitives;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery.Pages;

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
