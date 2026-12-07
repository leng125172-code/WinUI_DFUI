using System.Collections.ObjectModel;

namespace WinUI.DFUI.Gallery.Samples.ControlLab;

/// <summary>Gallery-owned examples. Child template parts are documented with their owning control.</summary>
public sealed class ControlLabExample
{
    internal ControlLabExample(string id, string category, string titleKey, string route,
        string primaryType, string[] types, string[] states, string attributes = "")
    {
        Id = id; Category = category; TitleKey = titleKey; Route = route; PrimaryType = primaryType;
        ControlTypes = Array.AsReadOnly(types);
        States = Array.AsReadOnly(states);
        Xaml = $"<c:{primaryType} xmlns:c=\"using:WinUI.DFUI.Controls\" x:Name=\"Sample\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"{attributes} />";
        CSharp = $"// Register services before building the host.\nbuilder.Services.AddDfuiControls();\n\n// Place the control in a window managed by DfuiHostLifecycle.\nvar sample = new WinUI.DFUI.Controls.{primaryType}();";
    }
    public string Id { get; }
    public string Category { get; }
    public string TitleKey { get; }
    public string Route { get; }
    public string PrimaryType { get; }
    public ReadOnlyCollection<string> ControlTypes { get; }
    public ReadOnlyCollection<string> States { get; }
    public string Xaml { get; }
    public string CSharp { get; }
    public bool Supports(string state) => States.Contains(state, StringComparer.Ordinal);
}

/// <summary>Searchable coverage index; no page instances, service subscriptions or UI references are retained.</summary>
public static class ControlLabCatalog
{
    public static IReadOnlyList<ControlLabExample> Examples { get; } = Array.AsReadOnly<ControlLabExample>(
    [
        E("shell", "Workbench", "LabTopicShell", "Overview", "IndustrialPageLayout",
            ["IndustrialPageLayout", "IndustrialSectionHeader", "IndustrialMetricCard", "IndustrialStatusBadge"]),
        E("rail", "Workbench", "LabTopicRail", "Overview", "IndustrialNavigationRail",
            ["IndustrialNavigationRail", "IndustrialNavigationRailItem"]),
        E("carousel", "Workbench", "LabTopicCarousel", "Overview", "FeatureCarousel", ["FeatureCarousel"]),
        E("startup", "Workbench", "LabTopicStartup", "Overview", "StartupOverlay", ["StartupOverlay"]),
        E("login", "Workbench", "LabTopicLogin", "Settings", "IndustrialLoginView", ["IndustrialLoginView"]),
        E("workspace", "Workbench", "LabTopicWorkspace", "Workspace", "IndustrialWorkspaceTabs", ["IndustrialWorkspaceTabs"]),
        E("tasks", "Workbench", "LabTopicTasks", "Tasks", "IndustrialTaskPanel", ["IndustrialTaskPanel", "IndustrialTaskCard"]),
        E("notifications", "Workbench", "LabTopicNotifications", "Feedback", "IndustrialNotificationCenter", ["IndustrialNotificationCenter", "IndustrialNotificationCard"]),
        E("list", "Data", "LabTopicList", "DataList", "IndustrialDataList", ["IndustrialDataList"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("table", "Data", "LabTopicTable", "table-gallery", "IndustrialDataTable", ["IndustrialDataTable", "IndustrialTableRow", "IndustrialColumnResizeGrip"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("pagination", "Data", "LabTopicPagination", "Pagination", "IndustrialPagination", ["IndustrialPagination"], ["Default", "Disabled", "Busy"], " PageIndex=\"1\" PageCount=\"5\""),
        E("tree", "Data", "LabTopicTree", "Tree", "IndustrialTreeDetails", ["IndustrialTreeDetails"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("form", "Data", "LabTopicForm", "form-gallery", "IndustrialFormField", ["IndustrialFormField", "IndustrialValidationSummary"], ["Default", "Disabled", "Error"]),
        E("parameters", "Data", "LabTopicParameters", "parameters", "IndustrialParameterEditor", ["IndustrialParameterEditor"]),
        E("trend", "Data", "LabTopicTrend", "trends-gallery", "IndustrialTrendView", ["IndustrialTrendView"]),
        E("alarms", "Data", "LabTopicAlarms", "alarms-gallery", "IndustrialAlarmList", ["IndustrialAlarmList"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("alarm-banner", "Data", "LabTopicAlarmBanner", "alarms-gallery", "IndustrialAlarmBanner", ["IndustrialAlarmBanner"]),
        E("logs", "Data", "LabTopicLogs", "logs-gallery", "IndustrialLogView", ["IndustrialLogView"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("state", "Interaction", "LabTopicState", "Feedback", "IndustrialStateView", ["IndustrialStateView"], ["Default", "Disabled", "Empty", "Busy", "Error"]),
        E("confirm", "Interaction", "LabTopicConfirm", "Confirmation", "IndustrialConfirmAction", ["IndustrialConfirmAction"], ["Default", "Disabled", "Slide"]),
        E("numpad", "Interaction", "LabTopicNumPad", "NumPad", "IndustrialNumPad", ["IndustrialNumPad"], ["Default", "Disabled"], " Value=\"25\" Minimum=\"0\" Maximum=\"100\""),
        E("gauge", "Hmi", "LabTopicGauge", "Hmi", "IndustrialRadialGauge", ["IndustrialRadialGauge"], ["Default", "Disabled", "Warning", "Fault", "NoValue"], " Value=\"35\" Minimum=\"0\" Maximum=\"100\" WarningThreshold=\"60\" FaultThreshold=\"80\" Unit=\"MPa\""),
        E("leds", "Hmi", "LabTopicLeds", "LedMatrix", "IndustrialLedMatrix", ["IndustrialLedMatrix", "IndustrialLedCell"]),
        E("steps", "Hmi", "LabTopicSteps", "Steps", "IndustrialStepIndicator", ["IndustrialStepIndicator", "IndustrialStepItem"], ["Default", "Disabled", "Fault"])
    ]);

    public static IReadOnlyList<string> Categories { get; } = Array.AsReadOnly<string>(["Workbench", "Data", "Interaction", "Hmi"]);
    public static IReadOnlyList<string> Utilities { get; } = Array.AsReadOnly<string>(["Access", "DfuiDialogs", "DfuiNotifications", "DfuiNumPad", "DfuiShortcuts", "NativeFeedback", "NativeTabNavigation"]);

    private static ControlLabExample E(string id, string category, string titleKey, string route, string primary,
        string[] controls, string[]? states = null, string attributes = "") =>
        new(id, category, titleKey, route, primary, controls, states ?? ["Default", "Disabled"], attributes);

    public static ControlLabExample Find(string id) => Examples.FirstOrDefault(x => x.Id == id)
        ?? throw new KeyNotFoundException($"Unknown control lab example '{id}'.");

    public static IReadOnlyList<ControlLabExample> Search(string? text = null, string? category = null)
    {
        string query = text?.Trim() ?? "";
        return Array.AsReadOnly(Examples.Where(x => (string.IsNullOrEmpty(category) || x.Category == category)
            && (query.Length == 0 || x.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.ControlTypes.Any(type => type.Contains(query, StringComparison.OrdinalIgnoreCase)))).ToArray());
    }
}
