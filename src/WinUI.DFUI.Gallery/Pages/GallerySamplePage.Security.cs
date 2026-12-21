// ============================================================================
// 文件名称 / File Name   : GallerySamplePage.Security.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 GallerySamplePage.Security 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySamplePage.Security in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySamplePage.Security。
//                          Map view data and interaction results to GallerySamplePage.Security.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Models;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery.Pages;

/// <summary>
/// 在 Pages 中组织 GallerySamplePage.Security 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for GallerySamplePage.Security in Pages.</para>
/// </summary>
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
