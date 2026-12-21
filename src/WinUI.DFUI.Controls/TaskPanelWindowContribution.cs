// ============================================================================
// 文件名称 / File Name   : TaskPanelWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialTaskPanel.cs 拆分 / Extracted from IndustrialTaskPanel.cs
// 功能说明 / Description : 为 IndustrialTaskPanel 提供 Attach, Detach, DisposePanels 操作，调用范围由 TaskPanelWindowContribution 限定。
//                          Provides Attach, Detach, DisposePanels operations for IndustrialTaskPanel through TaskPanelWindowContribution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TaskPanel。
//                          Map view data and interaction results to TaskPanel.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Hosting;
using System.ComponentModel;

namespace WinUI.DFUI.Controls;

internal sealed class TaskPanelWindowContribution : IDfuiWindowContribution
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Attach(Window window, FrameworkElement root) { }
    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Detach(Window window, FrameworkElement root) => DisposePanels(root);
    private static void DisposePanels(DependencyObject element)
    {
        if (element is IndustrialTaskPanel panel) panel.Dispose();
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
            DisposePanels(VisualTreeHelper.GetChild(element, index));
    }
}
