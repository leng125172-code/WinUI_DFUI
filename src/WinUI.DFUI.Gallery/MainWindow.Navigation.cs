// ============================================================================
// 文件名称 / File Name   : MainWindow.Navigation.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2027-01-01 Codex 切换语言和宽度时保留菜单与选中项 / Keep menu and selection alive across language and width changes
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
    /// <summary>
    /// 当前窗口的导航项和资源键，随窗口释放。
    /// <para>Navigation items and resource keys owned by this window.</para>
    /// </summary>
    private readonly Dictionary<NavigationViewItem, string> _navigationLabels = [];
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

    /// <summary>
    /// 在窗口初始化时建立一次菜单，之后语言切换只替换文字。
    /// <para>Create the menu once during window initialization. Later language changes only relabel items.</para>
    /// </summary>
    private void InitializeNavigation()
    {
        var home = new NavigationViewItem { Tag = "home", Icon = new SymbolIcon(Symbol.Home) };
        _navigationLabels.Add(home, "Home");
        AutomationProperties.SetAutomationId(home, "GalleryNavHome");
        Navigation.MenuItems.Add(home);
        foreach (string category in GalleryCatalog.Categories)
        {
            var group = new NavigationViewItem { Tag = "category:" + category };
            _navigationLabels.Add(group, "Category_" + category);
            AutomationProperties.SetAutomationId(group, "GalleryNavCategory_" + category);
            foreach (var entry in GalleryCatalog.Entries.Where(e => e.Category == category))
            {
                var item = new NavigationViewItem { Tag = entry.Id };
                _navigationLabels.Add(item, entry.TitleKey);
                AutomationProperties.SetAutomationId(item, "GalleryNav_" + entry.Id);
                group.MenuItems.Add(item);
            }
            Navigation.MenuItems.Add(group);
        }
    }

    /// <summary>
    /// 保留选中项及展开状态，避免窄窗下重建当前不可见的菜单树。
    /// <para>Preserve selection and expansion instead of replacing the hidden menu tree on a narrow window.</para>
    /// </summary>
    private void LocalizeNavigation()
    {
        // [AI-Note] 搜索同时索引两种语言。切换显示语言无需重新筛选，更不能清除选中项的父节点。
        // [AI-Note] Both languages are already indexed. A label change needs no refilter or removal of the selected parent.
        foreach (var (item, key) in _navigationLabels)
            item.Content = _session.Get(key);
        NavigationNoResults.Text = _session.Get("SearchNoResults");
    }

    /// <summary>
    /// 查询变化后筛选导航项，清空查询时恢复用户先前展开的分组。
    /// <para>Filter on a changed query and restore earlier expansion when the user clears it.</para>
    /// </summary>
    /// <param name="query">搜索框当前文本。 / Current search text.</param>
    private void ApplyNavigationSearch(string query)
    {
        if (string.Equals(_navigationQuery, query, StringComparison.Ordinal)) return;
        bool filtering = !string.IsNullOrWhiteSpace(query);
        if (filtering && !_navigationFiltering) RememberExpandedCategories();
        bool restore = _navigationFiltering && !filtering;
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
        if (!ReferenceEquals(Navigation.SelectedItem, selected))
            Navigation.SelectedItem = selected;
    }
}
