// ============================================================================
// 文件名称 / File Name   : ControlLabCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.ControlLab
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 ControlLab 中组织 ControlLabCatalog 的日志记录与显示。
//                          Coordinates log capture and display for ControlLabCatalog in ControlLab.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ControlLabCatalog。
//                          Map view data and interaction results to ControlLabCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;

namespace WinUI.DFUI.Gallery.Samples.ControlLab;

/// <summary>
/// 在 ControlLab 中组织 ControlLabCatalog 的日志记录与显示。
/// <para>Searchable coverage index; no page instances, service subscriptions or UI references are retained.</para>
/// </summary>
public static class ControlLabCatalog
{
    /// <summary>
    /// 供 ControlLabCatalog 处理日志记录与显示时使用的 Examples，按 IReadOnlyList&lt;ControlLabExample&gt; 契约传递。
    /// <para>Carries examples as IReadOnlyList&lt;ControlLabExample&gt; for log capture and display in ControlLabCatalog.</para>
    /// </summary>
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

    /// <summary>
    /// 供 ControlLabCatalog 处理日志记录与显示时使用的 Categories，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries categories as IReadOnlyList&lt;string&gt; for log capture and display in ControlLabCatalog.</para>
    /// </summary>
    public static IReadOnlyList<string> Categories { get; } = Array.AsReadOnly<string>(["Workbench", "Data", "Interaction", "Hmi"]);
    /// <summary>
    /// 供 ControlLabCatalog 处理日志记录与显示时使用的 Utilities，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries utilities as IReadOnlyList&lt;string&gt; for log capture and display in ControlLabCatalog.</para>
    /// </summary>
    public static IReadOnlyList<string> Utilities { get; } = Array.AsReadOnly<string>(["Access", "DfuiDialogs", "DfuiNotifications", "DfuiNumPad", "DfuiShortcuts", "NativeFeedback", "NativeTabNavigation"]);

    private static ControlLabExample E(string id, string category, string titleKey, string route, string primary,
        string[] controls, string[]? states = null, string attributes = "") =>
        new(id, category, titleKey, route, primary, controls, states ?? ["Default", "Disabled"], attributes);

    /// <summary>
    /// ControlLabCatalog 处理 Find 时使用 FirstOrDefault，结果受本次调用上下文约束。
    /// <para>Uses FirstOrDefault in the ControlLabCatalog path for find.</para>
    /// </summary>
    /// <param name="id">传给 KeyNotFoundException 的 string 输入。 / string input to KeyNotFoundException.</param>
    /// <returns>供调用方继续处理的 ControlLabExample 结果。 / ControlLabExample result for the caller of find.</returns>
    /// <exception cref="System.Collections.Generic.KeyNotFoundException">当前状态无法完成 Find 所要求的操作。 / The current state prevents completion of find.</exception>
    public static ControlLabExample Find(string id) => Examples.FirstOrDefault(x => x.Id == id)
        ?? throw new KeyNotFoundException($"Unknown control lab example '{id}'.");

    /// <summary>
    /// ControlLabCatalog 处理 Search 时使用 Trim，结果受本次调用上下文约束。
    /// <para>Uses Trim in the ControlLabCatalog path for search.</para>
    /// </summary>
    /// <param name="text">传给 Search 的 string? 输入。省略时为 <c>null</c>。 / string? input to Search. Defaults to <c>null</c>.</param>
    /// <param name="category">传给 IsNullOrEmpty 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsNullOrEmpty. Defaults to <c>null</c>.</param>
    /// <returns>供调用方继续处理的 IReadOnlyList&lt;ControlLabExample&gt; 结果。 / IReadOnlyList&lt;ControlLabExample&gt; result for the caller of search.</returns>
    public static IReadOnlyList<ControlLabExample> Search(string? text = null, string? category = null)
    {
        string query = text?.Trim() ?? "";
        return Array.AsReadOnly(Examples.Where(x => (string.IsNullOrEmpty(category) || x.Category == category)
            && (query.Length == 0 || x.Id.Contains(query, StringComparison.OrdinalIgnoreCase)
                || x.ControlTypes.Any(type => type.Contains(query, StringComparison.OrdinalIgnoreCase)))).ToArray());
    }
}
