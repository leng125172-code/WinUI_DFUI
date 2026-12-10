namespace WinUI.DFUI.Gallery.Models;

internal sealed record GalleryEntry(string Id, string Category, string TypeName, string Package, string Keywords, string Route = "sample")
{
    public string TitleKey => "Sample_" + Id;
    public string DescriptionKey => "Description_" + Id;
    public string Glyph => Category switch
    {
        "Input" => "\uE70F", "Navigation" => "\uE8A5", "Data" => "\uE8F1", "Hmi" => "\uE9D9",
        "Feedback" => "\uE7F4", "Security" => "\uE72E", "Storage" => "\uE713", "Start" => "\uE8A7",
        _ => throw new InvalidOperationException("Unknown Gallery category.")
    };
}

/// <summary>Metadata only: never retains a page, preview, DI scope or event subscription.</summary>
internal static class GalleryCatalog
{
    internal static IReadOnlyList<string> Categories { get; } = Array.AsReadOnly<string>(
        ["Input", "Navigation", "Data", "Hmi", "Feedback", "Security", "Storage", "Start"]);
    internal static IReadOnlyList<GalleryEntry> Entries { get; } = Array.AsReadOnly<GalleryEntry>(
    [
        new("inputs", "Input", "NativeInput", "Controls", "TextBox ComboBox ToggleSwitch Slider"),
        new("form", "Input", "IndustrialFormField", "Controls", "IndustrialValidationSummary"),
        new("parameters", "Input", "IndustrialParameterEditor", "Controls", ""),
        new("numpad", "Input", "IndustrialNumPad", "Controls", ""),
        new("rail", "Navigation", "IndustrialNavigationRail", "Controls", "IndustrialNavigationRailItem"),
        new("tabs", "Navigation", "NativeTabNavigation", "Controls", "TabView"),
        new("workspace", "Navigation", "IndustrialWorkspaceTabs", "Controls", ""),
        new("layout", "Navigation", "IndustrialPageLayout", "Controls", ""),
        new("heading", "Navigation", "IndustrialSectionHeader", "Controls", ""),
        new("navigation", "Navigation", "IDfuiNavigationService", "Core", ""),
        new("table", "Data", "IndustrialDataTable", "Controls", "IndustrialTableRow IndustrialColumnResizeGrip DataGrid 表格"),
        new("pagination", "Data", "IndustrialPagination", "Controls", ""),
        new("list", "Data", "IndustrialDataList", "Controls", ""),
        new("tree", "Data", "IndustrialTreeDetails", "Controls", ""),
        new("carousel", "Data", "FeatureCarousel", "Controls", ""),
        new("metric", "Hmi", "IndustrialMetricCard", "Controls", "HMI"),
        new("status", "Hmi", "IndustrialStatusBadge", "Controls", "HMI"),
        new("trend", "Hmi", "IndustrialTrendView", "Controls", "HMI"),
        new("communication", "Hmi", "Communication simulator + observability bridge", "Communication.DfuiBridge", "simulation telemetry alarm trend no device no writes", "communication-simulation"),
        new("gauge", "Hmi", "IndustrialRadialGauge", "Controls", "HMI"),
        new("leds", "Hmi", "IndustrialLedMatrix", "Controls", "IndustrialLedCell HMI"),
        new("steps", "Hmi", "IndustrialStepIndicator", "Controls", "IndustrialStepItem HMI"),
        new("notifications", "Feedback", "IndustrialNotificationCenter", "Controls", "IndustrialNotificationCard"),
        new("tasks", "Feedback", "IndustrialTaskPanel", "Controls", "IndustrialTaskCard"),
        new("banner", "Feedback", "IndustrialAlarmBanner", "Controls", ""),
        new("alarms", "Feedback", "IndustrialAlarmList", "Controls", ""),
        new("state", "Feedback", "IndustrialStateView", "Controls", ""),
        new("feedback", "Feedback", "NativeFeedback", "Controls", "InfoBar ProgressRing"),
        new("dialogs", "Feedback", "IDfuiDialogService", "Core", "FileOpenPicker FolderPicker"),
        new("startup", "Feedback", "StartupOverlay", "Controls", ""),
        new("login", "Security", "IndustrialLoginView", "Controls", ""),
        new("confirm", "Security", "IndustrialConfirmAction", "Controls", ""),
        new("access", "Security", "Access", "Controls", ""),
        new("reauth", "Security", "IDfuiReAuthService", "Core", "二次复核"),
        new("logs", "Storage", "IndustrialLogView", "Controls", ""),
        new("diagnostics", "Storage", "IDfuiDiagnosticsBundleService", "Diagnostics", "ZIP"),
        new("configuration", "Storage", "IDfuiConfigStore", "Core", "WritableOptions"),
        new("sqlite", "Storage", "DfuiSqlite", "Storage.Sqlite", "SQL WAL 审计"),
        new("getting-started", "Start", "dfui-app · dfui-workbench", "Templates", "dotnet new")
    ]);

    internal static GalleryEntry Find(string id) => Entries.FirstOrDefault(x => x.Id == id)
        ?? throw new KeyNotFoundException($"Unknown Gallery entry '{id}'.");

    internal static IReadOnlyList<GalleryEntry> Search(string? query, string? category, Func<string, string> localizedSearchText)
    {
        string text = query?.Trim() ?? "";
        return Array.AsReadOnly(Entries.Where(e => (string.IsNullOrEmpty(category) || e.Category == category) &&
            (text.Length == 0 || string.Join(" ", e.Id, e.TypeName, e.Keywords,
                localizedSearchText(e.TitleKey), localizedSearchText(e.DescriptionKey))
                .Contains(text, StringComparison.OrdinalIgnoreCase))).ToArray());
    }
}
