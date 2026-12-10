using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.Gallery;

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
