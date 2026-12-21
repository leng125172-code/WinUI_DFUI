// ============================================================================
// 文件名称 / File Name   : IWorkbenchPage.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchPages.cs 拆分 / Extracted from WorkbenchPages.cs
// 功能说明 / Description : 为 WorkbenchPages 提供 SetViewportWidth, PaddingFor 操作，调用范围由 IWorkbenchPage 限定。
//                          Provides SetViewportWidth, PaddingFor operations for WorkbenchPages through IWorkbenchPage.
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

internal interface IWorkbenchPage
{
    /// <summary>
    /// 按实际可用宽度重新计算布局，避免用屏幕分辨率代替窗口视口。
    /// <para>Recalculates layout from available width rather than screen resolution.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    void SetViewportWidth(double width);

    /// <summary>
    /// IWorkbenchPage 处理 Padding For 时使用 TryGetValue，结果受本次调用上下文约束。
    /// <para>Uses TryGetValue in the IWorkbenchPage path for padding for.</para>
    /// </summary>
    /// <param name="width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
    /// <returns>供调用方继续处理的 Thickness 结果。 / Thickness result for the caller of padding for.</returns>
    public static Thickness PaddingFor(double width)
    {
        var resources = Application.Current.Resources;
        double breakpoint = resources.TryGetValue("DfPageCompactBreakpoint", out var limit) && limit is double value ? value : 850;
        bool compact = width < breakpoint;
        return resources.TryGetValue(compact ? "DfPageCompactPadding" : "DfPagePadding", out var padding) && padding is Thickness inset
            ? inset : compact ? new Thickness(14, 18, 14, 18) : new Thickness(28, 22, 28, 26);
    }
}
