// ============================================================================
// 文件名称 / File Name   : IndustrialFormField.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 FormField 的表单输入与校验。
//                          Coordinates form input and validation for FormField in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 FormField。
//                          Map view data and interaction results to FormField.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 FormField 的表单输入与校验。
/// <para>Presents an application-owned editor, label and validation error without replacing editor bindings.</para>
/// </summary>
public class IndustrialFormField : ContentControl
{
    /// <summary>
    /// 供 IndustrialFormField 的绑定和样式定位 Label 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialFormField.Label. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    /// <summary>
    /// 供 IndustrialFormField 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialFormField.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    /// <summary>
    /// 供 IndustrialFormField 的绑定和样式定位 Error 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialFormField.Error. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ErrorProperty = DependencyProperty.Register(nameof(Error), typeof(string), typeof(IndustrialFormField), new PropertyMetadata("", OnChanged));
    /// <summary>
    /// IsRequired 的元数据默认值为 <c>false</c>，有效值变化时调用 OnChanged。
    /// <para>IsRequired defaults to <c>false</c> in metadata. Effective changes invoke OnChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IsRequiredProperty = DependencyProperty.Register(nameof(IsRequired), typeof(bool), typeof(IndustrialFormField), new PropertyMetadata(false, OnChanged));
    /// <summary>
    /// 建立 IndustrialFormField 的初始状态，供表单输入与校验使用。
    /// <para>Prepares the initial IndustrialFormField state for form input and validation.</para>
    /// </summary>
    public IndustrialFormField() { DefaultStyleKey = typeof(IndustrialFormField); Loaded += (_, _) => Update(); }
    /// <summary>
    /// 呈现 IndustrialFormField 的 Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialFormField label.</para>
    /// </summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    /// <summary>
    /// 由 IndustrialFormField 的绑定或样式提供 Error，本地赋值时注意依赖属性优先级。
    /// <para>Controls error on IndustrialFormField. Local values take precedence over styles.</para>
    /// </summary>
    public string Error { get => (string)GetValue(ErrorProperty); set => SetValue(ErrorProperty, value); }
    /// <summary>
    /// 控制 Is Required 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is required behavior using the effective template value.</para>
    /// </summary>
    public bool IsRequired { get => (bool)GetValue(IsRequiredProperty); set => SetValue(IsRequiredProperty, value); }
    /// <summary>
    /// IndustrialFormField 处理 Focus Editor 时使用 GetTemplateChild，结果受本次调用上下文约束。
    /// <para>Focuses the first loaded, enabled tab-stop editor in Content. Returns false when none is available.</para>
    /// </summary>
    /// <returns>满足 FocusEditor 判定条件时为真。 / True when the focus editor condition holds.</returns>
    public bool FocusEditor()
    {
        if (!IsLoaded || !IsEnabled) return false;
        return GetTemplateChild("PART_Editor") is DependencyObject presenter ? Focus(presenter) : Content is DependencyObject content && Focus(content);
    }
    private static bool Focus(DependencyObject node)
    {
        if (node is UIElement { Visibility: Visibility.Collapsed }) return false;
        if (node is Control control)
        {
            if (!control.IsEnabled) return false;
            if (control.IsLoaded && control.IsTabStop && control.Focus(FocusState.Programmatic)) return true;
        }
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(node); index++)
            if (Focus(VisualTreeHelper.GetChild(node, index))) return true;
        return false;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); Update(); }
    private static void OnChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var field = (IndustrialFormField)owner; field.Update();
        if (FrameworkElementAutomationPeer.FromElement(field) is not { } peer) return;
        if (args.Property == LabelProperty && string.IsNullOrEmpty(AutomationProperties.GetName(field)))
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, args.OldValue, args.NewValue);
        if (field.IsLoaded && AutomationProperties.GetLiveSetting(field) != AutomationLiveSetting.Off)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
    private void Update() => VisualStateManager.GoToState(this, IsRequired ? "Required" : "Optional", false);
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new FieldPeer(this);
    private sealed class FieldPeer(IndustrialFormField owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialFormField);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.Label : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
        protected override string GetHelpTextCore() => string.IsNullOrEmpty(AutomationProperties.GetHelpText(owner)) ? string.Join(" ", new[] { owner.Description, owner.Error }.Where(text => !string.IsNullOrWhiteSpace(text))) : base.GetHelpTextCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => string.IsNullOrEmpty(AutomationProperties.GetItemStatus(owner)) ? !string.IsNullOrWhiteSpace(owner.Error) ? owner.Error : owner.IsRequired ? ControlsText.Get("FormRequired") : "" : base.GetItemStatusCore();
    }
}
