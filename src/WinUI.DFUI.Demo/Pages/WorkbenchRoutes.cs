// ============================================================================
// 文件名称 / File Name   : WorkbenchRoutes.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchPages.cs 拆分 / Extracted from WorkbenchPages.cs
// 功能说明 / Description : 将演示数据及交互结果映射到 WorkbenchPages。
//                          Map view data and interaction results to WorkbenchPages.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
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

namespace WinUI.DFUI.Demo.Pages;

internal static class WorkbenchRoutes
{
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
#if DFUI_DEMO_COMMUNICATION
    /// <summary>
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 Communication，按 string 契约传递。
    /// <para>Carries communication as string for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public const string Communication = nameof(Communication);
#endif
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
    /// 供 WorkbenchRoutes 处理组件调用与数据传递时使用的 TopLevel，按 DfuiNavigationOptions 契约传递。
    /// <para>Carries top level as DfuiNavigationOptions for component calls and data flow in WorkbenchRoutes.</para>
    /// </summary>
    public static readonly DfuiNavigationOptions TopLevel = new(ResetHistory: true);
}
