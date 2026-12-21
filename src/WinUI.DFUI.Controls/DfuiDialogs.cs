// ============================================================================
// 文件名称 / File Name   : DfuiDialogs.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 Dialogs 的窗口对话框队列。
//                          Coordinates window dialog queues for Dialogs in Controls.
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

/// <summary>
/// 在 Controls 中组织 Dialogs 的窗口对话框队列。
/// <para>Resolves the dialog queue attached to a managed window's original root.</para>
/// </summary>
public static class DfuiDialogs
{
    internal static readonly DependencyProperty ContextProperty = DependencyProperty.RegisterAttached(
        "Context", typeof(object), typeof(DfuiDialogs), new PropertyMetadata(null));

    /// <summary>
    /// DfuiDialogs 处理 Find Window Context 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the DfuiDialogs path for find window context.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>可用时返回 IDfuiDialogWindow，否则为空。 / A IDfuiDialogWindow when available, otherwise null.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IDfuiDialogWindow? FindWindowContext(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current.GetValue(ContextProperty) is IDfuiDialogWindow context) return context;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
