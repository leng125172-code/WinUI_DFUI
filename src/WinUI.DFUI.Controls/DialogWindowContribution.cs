// ============================================================================
// 文件名称 / File Name   : DialogWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiDialogs.cs 拆分 / Extracted from DfuiDialogs.cs
// 功能说明 / Description : 为 DfuiDialogs 提供 Attach, Detach 操作，调用范围由 DialogWindowContribution 限定。
//                          Provides Attach, Detach operations for DfuiDialogs through DialogWindowContribution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Dialogs。
//                          Map view data and interaction results to Dialogs.
// 关键约束 / Constraints : 同一窗口按顺序显示对话框，关闭后不再接受请求。
//                          Serialize dialogs per window and stop admitting requests after close.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Controls;

internal sealed class DialogWindowContribution(IDfuiDialogService dialogs, ILogger<DialogWindowContribution> logger) : IDfuiWindowContribution
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Attach(Window window, FrameworkElement root)
    {
        var dispatcher = new DfuiDispatcher();
        dispatcher.Attach(window.DispatcherQueue);
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var context = dialogs.AttachWindow(Guid.NewGuid().ToString("N"), dispatcher, new NativeDialogPresenter(root, dispatcher, logger, hwnd));
        root.SetValue(DfuiDialogs.ContextProperty, context);
    }

    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Detach(Window window, FrameworkElement root)
    {
        var context = root.GetValue(DfuiDialogs.ContextProperty) as IDfuiDialogWindow;
        root.ClearValue(DfuiDialogs.ContextProperty);
        context?.Dispose();
    }
}
