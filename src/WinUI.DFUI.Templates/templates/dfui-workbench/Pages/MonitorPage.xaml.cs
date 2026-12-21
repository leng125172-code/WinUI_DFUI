// ============================================================================
// 文件名称 / File Name   : MonitorPage.xaml.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Pages 中组织 MonitorPage 的界面状态和数据绑定。
//                          Coordinates view state and data binding for MonitorPage in Pages.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 MonitorPage。
//                          Map view data and interaction results to MonitorPage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Logging;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE.Pages;

/// <summary>
/// 在 Pages 中组织 MonitorPage 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for MonitorPage in Pages.</para>
/// </summary>
public sealed partial class MonitorPage : Page
{
    private readonly IDfuiLogBuffer _logs;
    /// <summary>
    /// 载入 MonitorPage 的 XAML 组件，命名控件须在初始化后访问。
    /// <para>Loads the XAML tree for MonitorPage. Access named elements only after initialization.</para>
    /// </summary>
    /// <param name="tasks">用于初始化 TaskService 的 IDfuiTaskService 值。 / IDfuiTaskService value used to initialize TaskService.</param>
    /// <param name="messages">用于初始化 MessageBus 的 IDfuiMessageBus 值。 / IDfuiMessageBus value used to initialize MessageBus.</param>
    /// <param name="logs">传给 MonitorPage 的 IDfuiLogBuffer 输入。 / IDfuiLogBuffer input to MonitorPage.</param>
    public MonitorPage(IDfuiTaskService tasks, IDfuiMessageBus messages, IDfuiLogBuffer logs)
    {
        _logs = logs;
        InitializeComponent();
        Localize();
        Tasks.TaskService = tasks; Tasks.MessageBus = messages;
        Loaded += (_, _) => { WorkbenchText.Changed += Localize; Localize(); Refresh(); };
        Unloaded += (_, _) => WorkbenchText.Changed -= Localize;
    }
    private void Localize()
    {
        Heading.Text = WorkbenchText.Get("Monitor");
        RefreshButton.Content = WorkbenchText.Get("RefreshLogs");
        // #if (with-hmi)
        Gauge.Label = WorkbenchText.Get("Pressure");
        // #endif
    }
    private void OnRefresh(object sender, RoutedEventArgs args) => Refresh();
    private void Refresh()
    {
        var entries = _logs.Read().Entries;
        Logs.ItemsSource = entries;
        Logs.State = entries.Count == 0 ? IndustrialViewState.Empty : IndustrialViewState.Content;
    }
}
