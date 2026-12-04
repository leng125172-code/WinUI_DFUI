namespace WinUI.DFUI.Gallery.Models;

internal sealed record GalleryNavigationSection(string Category, IReadOnlyList<GalleryEntry> Entries);

internal static class GalleryNavigationFilter
{
    // The sidebar shows every match; only the suggestion popup has a 12-item limit.
    internal static IReadOnlyList<GalleryNavigationSection> Create(string? query, Func<string, string> searchText)
    {
        var matches = GalleryCatalog.Search(query, null, searchText);
        return Array.AsReadOnly(GalleryCatalog.Categories.Select(category =>
            new GalleryNavigationSection(category, Array.AsReadOnly(matches.Where(e => e.Category == category).ToArray())))
            .Where(section => section.Entries.Count > 0).ToArray());
    }
}
