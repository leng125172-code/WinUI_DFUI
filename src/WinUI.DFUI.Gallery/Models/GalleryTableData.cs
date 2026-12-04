namespace WinUI.DFUI.Gallery.Models;

public sealed partial class GalleryTableItem(string id, string area, double pressure, string status)
{
    public string Id { get; } = id;
    public string Area { get; } = area;
    public double Pressure { get; } = pressure;
    public string Status { get; } = status;
    public string PressureText => Pressure.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " MPa";
    public override string ToString() => Id;
}

internal static class GalleryTableData
{
    internal static IReadOnlyList<GalleryTableItem> Rows { get; } = Array.AsReadOnly<GalleryTableItem>(
    [
        new("LINE-A", "ASSEMBLY", 35, "READY"), new("LINE-B", "PACKAGING", 9, "WARNING"),
        new("LINE-C", "ASSEMBLY", 42, "READY"), new("LINE-D", "TEST", 12, "OFFLINE"),
        new("LINE-E", "PACKAGING", 75, "WARNING"), new("LINE-F", "TEST", 28, "READY"),
        new("LINE-G", "ASSEMBLY", 100, "READY"), new("LINE-H", "PACKAGING", 5, "OFFLINE")
    ]);
    internal static IReadOnlyList<GalleryTableItem> Query(string filter, string sortKey, bool descending, IEnumerable<GalleryTableItem>? source = null)
    {
        string text = filter.Trim();
        var matches = (source ?? Rows).Where(row => text.Length == 0 || string.Join(" ", row.Id, row.Area, row.Status)
            .Contains(text, StringComparison.OrdinalIgnoreCase));
        IOrderedEnumerable<GalleryTableItem> sorted = sortKey switch
        {
            "Pressure" => descending ? matches.OrderByDescending(row => row.Pressure) : matches.OrderBy(row => row.Pressure),
            "Area" => descending ? matches.OrderByDescending(row => row.Area, StringComparer.Ordinal) : matches.OrderBy(row => row.Area, StringComparer.Ordinal),
            "Status" => descending ? matches.OrderByDescending(row => row.Status, StringComparer.Ordinal) : matches.OrderBy(row => row.Status, StringComparer.Ordinal),
            _ => descending ? matches.OrderByDescending(row => row.Id, StringComparer.Ordinal) : matches.OrderBy(row => row.Id, StringComparer.Ordinal)
        };
        return Array.AsReadOnly(sorted.ThenBy(row => row.Id, StringComparer.Ordinal).ToArray());
    }
}
