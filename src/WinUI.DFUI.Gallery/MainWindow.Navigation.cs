// ============================================================================
// 文件名称 / File Name   : MainWindow.Navigation.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Gallery 中组织 MainWindow.Navigation 的窗口作用域与生命周期。
//                          Coordinates window scope and lifetime for MainWindow.Navigation in Gallery.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 MainWindow.Navigation。
//                          Map view data and interaction results to MainWindow.Navigation.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery;

/// <summary>
/// 在 Gallery 中组织 MainWindow.Navigation 的窗口作用域与生命周期。
/// <para>Coordinates window scope and lifetime for MainWindow.Navigation in Gallery.</para>
/// </summary>
public sealed partial class MainWindow
{
    private readonly HashSet<string> _expandedCategories = new(StringComparer.Ordinal);
    private string _navigationQuery = "";
    private bool _navigationFiltering;

    private void RememberExpandedCategories()
    {
        if (_navigationFiltering) return;
        _expandedCategories.Clear();
        foreach (var group in Navigation.MenuItems.OfType<NavigationViewItem>().Where(i => i.IsExpanded))
            if (group.Tag is string tag && tag.StartsWith("category:", StringComparison.Ordinal)) _expandedCategories.Add(tag);
    }

    private void RebuildNavigation()
    {
        RememberExpandedCategories();
        Navigation.MenuItems.Clear();
        var home = new NavigationViewItem { Content = _session.Get("Home"), Tag = "home", Icon = new SymbolIcon(Symbol.Home) };
        AutomationProperties.SetAutomationId(home, "GalleryNavHome"); Navigation.MenuItems.Add(home);
        foreach (string category in GalleryCatalog.Categories)
        {
            var group = new NavigationViewItem { Content = _session.Get("Category_" + category), Tag = "category:" + category };
            AutomationProperties.SetAutomationId(group, "GalleryNavCategory_" + category);
            foreach (var entry in GalleryCatalog.Entries.Where(e => e.Category == category))
            {
                var item = new NavigationViewItem { Content = _session.Get(entry.TitleKey), Tag = entry.Id };
                AutomationProperties.SetAutomationId(item, "GalleryNav_" + entry.Id); group.MenuItems.Add(item);
            }
            Navigation.MenuItems.Add(group);
        }
        NavigationNoResults.Text = _session.Get("SearchNoResults");
        ApplyNavigationSearch(_navigationQuery, restoreExpansion: true);
    }

    private void ApplyNavigationSearch(string query, bool restoreExpansion = false)
    {
        bool filtering = !string.IsNullOrWhiteSpace(query);
        if (filtering && !_navigationFiltering) RememberExpandedCategories();
        bool restore = restoreExpansion || (_navigationFiltering && !filtering);
        _navigationFiltering = filtering; _navigationQuery = query;
        var sections = GalleryNavigationFilter.Create(query, GallerySession.SearchText);
        var matches = sections.SelectMany(s => s.Entries).Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var group in Navigation.MenuItems.OfType<NavigationViewItem>().Where(i => i.Tag is string tag && tag.StartsWith("category:", StringComparison.Ordinal)))
        {
            bool visible = false;
            foreach (var item in group.MenuItems.OfType<NavigationViewItem>())
            {
                bool match = item.Tag is string id && matches.Contains(id);
                item.Visibility = match ? Visibility.Visible : Visibility.Collapsed; visible |= match;
            }
            group.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (filtering) group.IsExpanded = visible;
            else if (restore) group.IsExpanded = _expandedCategories.Contains((string)group.Tag);
        }
        NavigationNoResults.Visibility = filtering && sections.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        SyncNavigationSelection();
    }

    private void SyncNavigationSelection(bool reveal = false)
    {
        var context = _navigation.Current;
        string? tag = context?.Key switch
        {
            "home" => context.Parameter is string category ? "category:" + category : "home",
            "sample" => context.Parameter as string,
            "communication-simulation" => "communication",
            _ => null
        };
        NavigationViewItem? selected = null;
        foreach (var group in Navigation.MenuItems.OfType<NavigationViewItem>())
        {
            if (group.Tag as string == tag && group.Visibility == Visibility.Visible) selected = group;
            foreach (var item in group.MenuItems.OfType<NavigationViewItem>())
                if (item.Tag as string == tag && item.Visibility == Visibility.Visible && group.Visibility == Visibility.Visible)
                { selected = item; if (reveal && !_navigationFiltering) group.IsExpanded = true; }
        }
        Navigation.SelectedItem = selected;
    }
}
