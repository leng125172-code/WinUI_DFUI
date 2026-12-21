// ============================================================================
// 文件名称 / File Name   : WorkbenchFocus.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Pages
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkbenchPages.cs 拆分 / Extracted from WorkbenchPages.cs
// 功能说明 / Description : 为 WorkbenchPages 提供 Restore 操作，调用范围由 WorkbenchFocus 限定。
//                          Provides Restore operations for WorkbenchPages through WorkbenchFocus.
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

internal static class WorkbenchFocus
{
    /// <summary>
    /// WorkbenchFocus 处理 Restore 时使用 TryEnqueue，结果受本次调用上下文约束。
    /// <para>Uses TryEnqueue in the WorkbenchFocus path for restore.</para>
    /// </summary>
    /// <param name="page">传给 Restore 的 FrameworkElement 输入。 / FrameworkElement input to Restore.</param>
    /// <param name="target">传给 Restore 的 Control? 输入。 / Control? input to Restore.</param>
    public static void Restore(FrameworkElement page, Control? target)
    {
        if (target is null)
            return;
        page.DispatcherQueue.TryEnqueue(() =>
        {
            if (page.IsLoaded)
                target.Focus(FocusState.Programmatic);
        });
    }
}
