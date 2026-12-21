// ============================================================================
// 文件名称 / File Name   : IndustrialValidationSummary.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ValidationSummary 的输入错误与校验提示。
//                          Coordinates validation feedback for ValidationSummary in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ValidationSummary。
//                          Map view data and interaction results to ValidationSummary.
// 关键约束 / Constraints : 错误项关联到对应字段，修正前不能将草稿视作有效输入。
//                          Associate errors with fields and keep invalid drafts uncommitted.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ValidationSummary 的输入错误与校验提示。
/// <para>Native invokable list of application-owned validation messages. The consumer resolves the affected editor.</para>
/// </summary>
public class IndustrialValidationSummary : Control
{
    /// <summary>
    /// 供 IndustrialValidationSummary 的绑定和样式定位 Title 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialValidationSummary.Title. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(IndustrialValidationSummary), new PropertyMetadata("", OnTitleChanged));
    /// <summary>
    /// 供 IndustrialValidationSummary 的绑定和样式定位 EffectiveTitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialValidationSummary.EffectiveTitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty EffectiveTitleProperty = DependencyProperty.Register(nameof(EffectiveTitle), typeof(string), typeof(IndustrialValidationSummary), new PropertyMetadata(""));
    /// <summary>
    /// ItemsSource 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemsSource uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialValidationSummary), new PropertyMetadata(null));
    /// <summary>
    /// ItemTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialValidationSummary), new PropertyMetadata(null));
    private ListView? _list;
    private bool _attached;
    /// <summary>
    /// 建立 IndustrialValidationSummary 的初始状态，供输入错误与校验提示使用。
    /// <para>Prepares the initial IndustrialValidationSummary state for validation feedback.</para>
    /// </summary>
    public IndustrialValidationSummary()
    {
        DefaultStyleKey = typeof(IndustrialValidationSummary); UpdateTitle();
        Loaded += (_, _) => { _attached = true; Attach(); UpdateTitle(); };
        Unloaded += (_, _) => { _attached = false; Detach(_list); };
    }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>
    /// 呈现 IndustrialValidationSummary 的 Effective Title，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialValidationSummary effective title.</para>
    /// </summary>
    public string EffectiveTitle => (string)GetValue(EffectiveTitleProperty);
    /// <summary>
    /// 允许页面通过 ItemsSource 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items source content for the control template.</para>
    /// </summary>
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    /// <summary>
    /// 决定集合中每一项的视觉结构，模板的数据上下文为当前项。
    /// <para>Defines each item's visual structure using that item as the data context.</para>
    /// </summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>
    /// 在 IndustrialValidationSummary 的 Error Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised on the UI thread while loaded/enabled; the original source item identifies the application field.</para>
    /// </summary>
    public event EventHandler<object>? ErrorInvoked;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var previous = _list; Detach(previous); base.OnApplyTemplate(); _list = GetTemplateChild("PART_Errors") as ListView;
        if (previous is not null && !ReferenceEquals(previous, _list))
        { previous.ClearValue(ListView.ItemsSourceProperty); previous.ClearValue(ListView.ItemTemplateProperty); previous.IsEnabled = false; }
        Attach(); UpdateTitle();
    }
    private void Attach() { Detach(_list); if (_attached && _list is not null) _list.ItemClick += OnClick; }
    private void Detach(ListView? list) { if (list is not null) list.ItemClick -= OnClick; }
    private void OnClick(object sender, ItemClickEventArgs args) { if (_attached && IsLoaded && IsEnabled && args.ClickedItem is { } item) ErrorInvoked?.Invoke(this, item); }
    private static void OnTitleChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialValidationSummary)owner).UpdateTitle();
    private void UpdateTitle()
    {
        string previous = EffectiveTitle; string next = string.IsNullOrWhiteSpace(Title) ? ControlsText.Get("ValidationSummaryTitle") : Title;
        SetValue(EffectiveTitleProperty, next);
        if (previous != next && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this))) peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, next);
            if (IsLoaded && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new SummaryPeer(this);
    private sealed class SummaryPeer(IndustrialValidationSummary owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialValidationSummary);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.EffectiveTitle : base.GetNameCore();
    }
}
