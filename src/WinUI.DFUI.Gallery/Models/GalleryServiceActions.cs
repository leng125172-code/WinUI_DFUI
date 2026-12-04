namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryServiceActions
{
    private static readonly IReadOnlyList<string> Empty = Array.Empty<string>();
    internal static IReadOnlyList<string> For(string entry) => entry switch
    {
        "dialogs" => Array.AsReadOnly<string>(["Confirm", "Text", "Number", "Open", "SavePath", "Folder", "Busy"]),
        "configuration" => Array.AsReadOnly<string>(["ReadConfig", "ReadOptions", "WriteOptions"]),
        "sqlite" => Array.AsReadOnly<string>(["SqliteCache", "SqliteStats", "SqliteAudit", "SqliteBenchmark"]),
        _ => Empty
    };
}
