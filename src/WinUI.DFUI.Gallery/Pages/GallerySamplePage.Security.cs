using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Pages;

public sealed partial class GallerySamplePage
{
    private string _accessRole = "Engineer", _accessMode = "Disable";
    private bool _accessPermission = true;
    private void LocalizeSecurityOptions()
    {
        AccessProperties.Visibility = _entry.Id == "access" ? Visibility.Visible : Visibility.Collapsed;
        AccessRequiredRole.Header = _session.Get("AccessRequiredRole"); AccessRequiredRole.Items.Clear();
        foreach (string role in GallerySecurityCode.Roles) AccessRequiredRole.Items.Add(new ComboBoxItem { Content = _session.Get("Role" + role), Tag = role });
        AccessRequiredRole.SelectedIndex = GallerySecurityCode.Roles.ToList().IndexOf(_accessRole);
        AccessMode.Header = _session.Get("AccessMode"); AccessMode.Items.Clear();
        foreach (string mode in GallerySecurityCode.Modes) AccessMode.Items.Add(new ComboBoxItem { Content = _session.Get("Access" + mode), Tag = mode });
        AccessMode.SelectedIndex = GallerySecurityCode.Modes.ToList().IndexOf(_accessMode);
        AccessPermission.Header = _session.Get("AccessPermission"); AccessPermission.IsOn = _accessPermission;
        AccessPermission.OnContent = _session.Get("ToggleOn"); AccessPermission.OffContent = _session.Get("ToggleOff");
    }
    private void CreateAccessPreview()
    {
        _xaml = GallerySecurityCode.AccessXaml(_session.Get("AccessAction"), _accessRole, _accessPermission, _accessMode, _state == "Disabled");
        _csharp = GallerySecurityCode.AccessCSharp(_xaml, _accessRole, _accessPermission, _accessMode);
        var root = (Grid)XamlReader.Load(GallerySecurityCode.AccessLoaderXaml(_xaml));
        var role = Enum.Parse<DfuiRole>(_accessRole);
        string? permission = _accessPermission ? "Parameters.Write" : null;
        var action = (Button)root.FindName("Protected");
        Access.SetRequiredRole(action, role); Access.SetRequiredPermission(action, permission);
        Access.SetUnauthorizedMode(action, Enum.Parse<DfuiUnauthorizedMode>(_accessMode));
        action.Click += (_, _) =>
        {
            if (!IsLoaded || !ReferenceEquals(PreviewHost.Content, root)) return;
            if (_services.GetRequiredService<IDfuiAuthorizationService>().IsAuthorized(role, permission))
                Outcome.Text = _session.Get("AccessGranted");
        };
        PreviewHost.Content = root;
    }
    private void OnAccessRole(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && AccessRequiredRole.SelectedItem is ComboBoxItem { Tag: string role }) { _accessRole = role; RefreshSecurityPreview(); } }
    private void OnAccessMode(object sender, SelectionChangedEventArgs args)
    { if (!_syncing && AccessMode.SelectedItem is ComboBoxItem { Tag: string mode }) { _accessMode = mode; RefreshSecurityPreview(); } }
    private void OnAccessPermission(object sender, RoutedEventArgs args)
    { if (!_syncing) { _accessPermission = AccessPermission.IsOn; RefreshSecurityPreview(); } }
    private void RefreshSecurityPreview() { Outcome.Text = ""; ShowPreview(); }
}
