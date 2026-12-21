// ============================================================================
// 文件名称 / File Name   : IndustrialStatusBadge.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 StatusBadge 的状态指示。
//                          Coordinates status indication for StatusBadge in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StatusBadge。
//                          Map view data and interaction results to StatusBadge.
// 关键约束 / Constraints : 文本与颜色须对应同一业务状态。
//                          Keep labels and colors consistent with the same state.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StatusBadge 的状态指示。
/// <para>Coordinates status indication for StatusBadge in Controls.</para>
/// </summary>
public class IndustrialStatusBadge : Control
{
    /// <summary>
    /// 供 IndustrialStatusBadge 的绑定和样式定位 Label 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStatusBadge.Label. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(IndustrialStatusBadge), new PropertyMetadata("", OnLabelChanged));

    /// <summary>
    /// Status 的元数据默认值为 <c>IndustrialStatus.Neutral</c>，有效值变化时调用 OnStatusChanged。
    /// <para>Status defaults to <c>IndustrialStatus.Neutral</c> in metadata. Effective changes invoke OnStatusChanged.</para>
    /// </summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(IndustrialStatus), typeof(IndustrialStatusBadge),
        new PropertyMetadata(IndustrialStatus.Neutral, OnStatusChanged));

    /// <summary>
    /// 建立 IndustrialStatusBadge 的初始状态，供状态指示使用。
    /// <para>Prepares the initial IndustrialStatusBadge state for status indication.</para>
    /// </summary>
    public IndustrialStatusBadge() => DefaultStyleKey = typeof(IndustrialStatusBadge);

    /// <summary>
    /// 呈现 IndustrialStatusBadge 的 Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStatusBadge label.</para>
    /// </summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public IndustrialStatus Status
    {
        get => (IndustrialStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new StatusBadgePeer(this);

    private static void OnLabelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (FrameworkElementAutomationPeer.FromElement((IndustrialStatusBadge)sender) is { } peer
            && string.IsNullOrEmpty(AutomationProperties.GetName(sender)))
        {
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, args.OldValue, args.NewValue);
        }
    }

    private sealed class StatusBadgePeer(IndustrialStatusBadge badge) : FrameworkElementAutomationPeer(badge)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialStatusBadge);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(badge))
            ? badge.Label
            : base.GetNameCore();
    }

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStatusState();
    }

    private static void OnStatusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialStatusBadge)sender).UpdateStatusState();

    private void UpdateStatusState()
    {
        string state = Status switch
        {
            IndustrialStatus.Ready => "StatusReady",
            IndustrialStatus.Attention => "StatusAttention",
            IndustrialStatus.Fault => "StatusFault",
            _ => "StatusNeutral"
        };
        VisualStateManager.GoToState(this, state, useTransitions: false);
    }
}
