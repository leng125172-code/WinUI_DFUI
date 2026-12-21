// ============================================================================
// 文件名称 / File Name   : StationsPage.xaml.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 StationsPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for StationsPage in Pages.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 StationsPage。
//                          Map view data and interaction results to StationsPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Demo.Localization;

namespace WinUI.DFUI.Demo.Pages;

/// <summary>
/// 在 Pages 中组织 StationsPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for StationsPage in Pages.</para>
/// </summary>
public sealed partial class StationsPage : Page, IWorkbenchPage
{
    /// <summary>
    /// 载入 StationsPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for StationsPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    /// <param name="messages">用于初始化 MessageBus 的 IDfuiMessageBus 值。 / IDfuiMessageBus value used to initialize MessageBus.</param>
    public StationsPage(IDfuiTaskService tasks, IDfuiMessageBus messages)
    {
        InitializeComponent();
        StationsHeader.Title = DemoText.Get("StationsTitle");
        StationsHeader.Subtitle = DemoText.Get("StationsSubtitle");
        RuntimeTasks.TaskService = tasks;
        RuntimeTasks.MessageBus = messages;
    }

    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    public void SetViewportWidth(double width) => StationWrap.Padding = IWorkbenchPage.PaddingFor(width);
}
