// ============================================================================
// 文件名称 / File Name   : DfuiNotifications.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialNotificationCenter.cs 拆分 / Extracted from IndustrialNotificationCenter.cs
// 功能说明 / Description : 为 IndustrialNotificationCenter 提供 FindWindowContext 操作，调用范围由 DfuiNotifications 限定。
//                          Provides FindWindowContext operations for IndustrialNotificationCenter through DfuiNotifications.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 NotificationCenter。
//                          Map view data and interaction results to NotificationCenter.
// 关键约束 / Constraints : 区分入队、显示与用户处理三个阶段。
//                          Distinguish admission, display and operator action.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Localization;
using Windows.Foundation;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 NotificationCenter 中隔离 DfuiNotifications 的通知分发与显示。
/// <para>Finds the notification registration attached to a managed window's original root.</para>
/// </summary>
public static class DfuiNotifications
{
    internal static readonly DependencyProperty ContextProperty = DependencyProperty.RegisterAttached(
        "Context", typeof(object), typeof(DfuiNotifications), new PropertyMetadata(null));

    /// <summary>
    /// DfuiNotifications 处理 Find Window Context 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the DfuiNotifications path for find window context.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>可用时返回 IDfuiNotificationWindow，否则为空。 / A IDfuiNotificationWindow when available, otherwise null.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IDfuiNotificationWindow? FindWindowContext(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current.GetValue(ContextProperty) is IDfuiNotificationWindow context) return context;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}
