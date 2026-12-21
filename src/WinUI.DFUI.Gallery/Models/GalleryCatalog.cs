// ============================================================================
// 文件名称 / File Name   : GalleryCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GalleryCatalog 的日志记录与显示。
//                          Coordinates log capture and display for GalleryCatalog in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryCatalog。
//                          Map view data and interaction results to GalleryCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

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
        new("communication", "Hmi", "Communication simulation", "Communication.DfuiBridge", "simulation telemetry alarm trend no device no writes", "communication-simulation"),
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
