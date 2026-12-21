// ============================================================================
// 文件名称 / File Name   : WorkbenchRoutes.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchPages.cs 拆分 / Extracted from WorkbenchPages.cs
// 功能说明 / Description : 将演示数据及交互结果映射到 WorkbenchPages。
//                          Map view data and interaction results to WorkbenchPages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkbenchPages。
//                          Map view data and interaction results to WorkbenchPages.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

internal static class WorkbenchRoutes
{
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 ControlLab，按 string 契约传递。
    /// <para>Carries control lab as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string ControlLab = nameof(ControlLab);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Overview，按 string 契约传递。
    /// <para>Carries overview as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Overview = nameof(Overview);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Stations，按 string 契约传递。
    /// <para>Carries stations as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Stations = nameof(Stations);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Notices，按 string 契约传递。
    /// <para>Carries notices as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Notices = nameof(Notices);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Detail，按 string 契约传递。
    /// <para>Carries detail as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Detail = nameof(Detail);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Settings，按 string 契约传递。
    /// <para>Carries settings as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Settings = nameof(Settings);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Tasks，按 string 契约传递。
    /// <para>Carries tasks as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Tasks = nameof(Tasks);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 TaskDetail，按 string 契约传递。
    /// <para>Carries task detail as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string TaskDetail = nameof(TaskDetail);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Inputs，按 string 契约传递。
    /// <para>Carries inputs as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Inputs = nameof(Inputs);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Feedback，按 string 契约传递。
    /// <para>Carries feedback as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Feedback = nameof(Feedback);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Popups，按 string 契约传递。
    /// <para>Carries popups as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Popups = nameof(Popups);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Interactions，按 string 契约传递。
    /// <para>Carries interactions as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Interactions = nameof(Interactions);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Navigation，按 string 契约传递。
    /// <para>Carries navigation as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Navigation = nameof(Navigation);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Pagination，按 string 契约传递。
    /// <para>Carries pagination as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Pagination = nameof(Pagination);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 DataList，按 string 契约传递。
    /// <para>Carries data list as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string DataList = nameof(DataList);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Parameters，按 string 契约传递。
    /// <para>Carries parameters as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Parameters = "parameters";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Trends，按 string 契约传递。
    /// <para>Carries trends as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Trends = "trends-gallery";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Alarms，按 string 契约传递。
    /// <para>Carries alarms as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Alarms = "alarms-gallery";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Logs，按 string 契约传递。
    /// <para>Carries logs as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Logs = "logs-gallery";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Table，按 string 契约传递。
    /// <para>Carries table as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Table = "table-gallery";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Form，按 string 契约传递。
    /// <para>Carries form as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Form = "form-gallery";
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Confirmation，按 string 契约传递。
    /// <para>Carries confirmation as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Confirmation = nameof(Confirmation);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 NumPad，按 string 契约传递。
    /// <para>Carries num pad as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string NumPad = nameof(NumPad);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Hmi，按 string 契约传递。
    /// <para>Carries hmi as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Hmi = nameof(Hmi);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 LedMatrix，按 string 契约传递。
    /// <para>Carries led matrix as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string LedMatrix = nameof(LedMatrix);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Steps，按 string 契约传递。
    /// <para>Carries steps as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Steps = nameof(Steps);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Workspace，按 string 契约传递。
    /// <para>Carries workspace as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Workspace = nameof(Workspace);
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Tree，按 string 契约传递。
    /// <para>Carries tree as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Tree = nameof(Tree);

    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 TopLevel，按 DfuiNavigationOptions 契约传递。
    /// <para>Carries top level as DfuiNavigationOptions for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public static readonly DfuiNavigationOptions TopLevel = new(ResetHistory: true);
}
