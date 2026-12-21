// ============================================================================
// 文件名称 / File Name   : IndustrialStepItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 StepItem 的工序步骤与进度。
//                          Coordinates process steps for StepItem in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StepItem。
//                          Map view data and interaction results to StepItem.
// 关键约束 / Constraints : 区分当前步骤和已完成步骤。
//                          Distinguish the current step from completed ones.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StepItem 的工序步骤与进度。
/// <para>A templated read-only step. Position is one-based; zero means no ordinal metadata.</para>
/// </summary>
public class IndustrialStepItem : Control
{
    /// <summary>
    /// Step 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Step uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(nameof(Step), typeof(IndustrialProcessStep), typeof(IndustrialStepItem), new PropertyMetadata(null, Changed));
    /// <summary>
    /// Position 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>Position uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(0, Changed));
    /// <summary>
    /// StepCount 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>StepCount uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StepCountProperty = DependencyProperty.Register(nameof(StepCount), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(0, Changed));
    /// <summary>
    /// Orientation 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Orientation.Horizontal</c>。
    /// <para>Orientation uses the metadata default <c>Orientation.Horizontal</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(IndustrialStepItem), new PropertyMetadata(Orientation.Horizontal, Changed));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 IdText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.IdText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty IdTextProperty = DependencyProperty.Register(nameof(IdText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 PositionText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.PositionText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(nameof(PositionText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 LabelText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.LabelText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelTextProperty = DependencyProperty.Register(nameof(LabelText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 DescriptionText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.DescriptionText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionTextProperty = DependencyProperty.Register(nameof(DescriptionText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 StateText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.StateText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 SymbolText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.SymbolText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SymbolTextProperty = DependencyProperty.Register(nameof(SymbolText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 AccessibleText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.AccessibleText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AccessibleTextProperty = DependencyProperty.Register(nameof(AccessibleText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// Status 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>IndustrialStatus.Neutral</c>。
    /// <para>Status uses the metadata default <c>IndustrialStatus.Neutral</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(nameof(Status), typeof(IndustrialStatus), typeof(IndustrialStepItem), new PropertyMetadata(IndustrialStatus.Neutral));
    /// <summary>
    /// 供 IndustrialStepItem 的绑定和样式定位 ConnectorText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStepItem.ConnectorText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty ConnectorTextProperty = DependencyProperty.Register(nameof(ConnectorText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    /// <summary>
    /// CardColumnSpan 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>2</c>。
    /// <para>CardColumnSpan uses the metadata default <c>2</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CardColumnSpanProperty = DependencyProperty.Register(nameof(CardColumnSpan), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(2));
    /// <summary>
    /// ConnectorVisibility 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>Visibility.Collapsed</c>。
    /// <para>ConnectorVisibility uses the metadata default <c>Visibility.Collapsed</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ConnectorVisibilityProperty = DependencyProperty.Register(nameof(ConnectorVisibility), typeof(Visibility), typeof(IndustrialStepItem), new PropertyMetadata(Visibility.Collapsed));
    private bool _refreshing, _again; private int _generation, _queued;
    /// <summary>
    /// 建立 IndustrialStepItem 的初始状态，供工序步骤与进度使用。
    /// <para>Prepares the initial IndustrialStepItem state for process steps.</para>
    /// </summary>
    public IndustrialStepItem()
    {
        DefaultStyleKey = typeof(IndustrialStepItem);
        Loaded += (_, _) => Refresh(); Unloaded += (_, _) => { _generation++; _queued = 0; };
        IsEnabledChanged += (_, _) => Refresh(); RegisterPropertyChangedCallback(FlowDirectionProperty, (_, _) => Refresh()); Refresh();
    }
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 Step，本地赋值时注意依赖属性优先级。
    /// <para>Controls step on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialProcessStep? Step { get => (IndustrialProcessStep?)GetValue(StepProperty); set => SetValue(StepProperty, value); }
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 Position，本地赋值时注意依赖属性优先级。
    /// <para>Controls position on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    public int Position { get => (int)GetValue(PositionProperty); set { ArgumentOutOfRangeException.ThrowIfNegative(value); SetValue(PositionProperty, value); } }
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 StepCount，本地赋值时注意依赖属性优先级。
    /// <para>Controls step count on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    public int StepCount { get => (int)GetValue(StepCountProperty); set { ArgumentOutOfRangeException.ThrowIfNegative(value); SetValue(StepCountProperty, value); } }
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 Orientation，本地赋值时注意依赖属性优先级。
    /// <para>Controls orientation on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value is not (Orientation.Horizontal or Orientation.Vertical)</c>。 / Rejected when a guard holds, including <c>value is not (Orientation.Horizontal or Orientation.Vertical)</c>.</exception>
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set { if (value is not (Orientation.Horizontal or Orientation.Vertical)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(OrientationProperty, value); } }
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Id Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem id text.</para>
    /// </summary>
    public string IdText => (string)GetValue(IdTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Position Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem position text.</para>
    /// </summary>
    public string PositionText => (string)GetValue(PositionTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Label Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem label text.</para>
    /// </summary>
    public string LabelText => (string)GetValue(LabelTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Description Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem description text.</para>
    /// </summary>
    public string DescriptionText => (string)GetValue(DescriptionTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 State Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem state text.</para>
    /// </summary>
    public string StateText => (string)GetValue(StateTextProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Symbol Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem symbol text.</para>
    /// </summary>
    public string SymbolText => (string)GetValue(SymbolTextProperty);
    /// <summary>
    /// 辅助技术读取的说明，避免只依赖视觉提示。
    /// <para>Description read by assistive technology without relying on visual cues.</para>
    /// </summary>
    public string AccessibleText => (string)GetValue(AccessibleTextProperty);
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public IndustrialStatus Status => (IndustrialStatus)GetValue(StatusProperty);
    /// <summary>
    /// 呈现 IndustrialStepItem 的 Connector Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStepItem connector text.</para>
    /// </summary>
    public string ConnectorText => (string)GetValue(ConnectorTextProperty);
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 CardColumnSpan，本地赋值时注意依赖属性优先级。
    /// <para>Controls card column span on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    public int CardColumnSpan => (int)GetValue(CardColumnSpanProperty);
    /// <summary>
    /// 由 IndustrialStepItem 的绑定或样式提供 ConnectorVisibility，本地赋值时注意依赖属性优先级。
    /// <para>Controls connector visibility on IndustrialStepItem. Local values take precedence over styles.</para>
    /// </summary>
    public Visibility ConnectorVisibility => (Visibility)GetValue(ConnectorVisibilityProperty);
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate() { base.OnApplyTemplate(); Refresh(); }
    private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialStepItem)owner).Refresh();
    private void Refresh()
    {
        if (_refreshing) { _again = true; return; }
        _refreshing = true;
        try
        {
            for (int pass = 0; pass < 2; pass++)
            {
                _again = false; var step = Step; int position = Position, count = StepCount; bool ordinal = step is not null && position > 0 && count >= position;
                string state = step is null ? ControlsText.Get("StepNoStep") : ControlsText.Get("StepState" + step.State);
                SetValue(IdTextProperty, step?.Id ?? ""); SetValue(PositionTextProperty, ordinal ? position.ToString("D2", CultureInfo.CurrentCulture) : ControlsText.Get("StepNoOrdinal"));
                SetValue(LabelTextProperty, step?.Label ?? ControlsText.Get("StepNoStep")); SetValue(DescriptionTextProperty, step?.Description ?? "");
                SetValue(StateTextProperty, state); SetValue(SymbolTextProperty, ControlsText.Get("StepSymbol" + (step?.State ?? IndustrialStepState.Waiting)));
                SetValue(StatusProperty, step?.State switch { IndustrialStepState.Running => IndustrialStatus.Attention, IndustrialStepState.Completed => IndustrialStatus.Ready, IndustrialStepState.Fault => IndustrialStatus.Fault, _ => IndustrialStatus.Neutral });
                string text = step is null ? state : string.Format(CultureInfo.CurrentCulture, ControlsText.Get(ordinal ? "StepAccessibleOrdinal" : "StepAccessible"), step.Id, step.Label, state, step.Description, position, count);
                SetValue(AccessibleTextProperty, text);
                SetValue(ConnectorTextProperty, ControlsText.Get(Orientation == Orientation.Vertical ? "StepNextVertical" : FlowDirection == FlowDirection.RightToLeft ? "StepNextBackward" : "StepNextHorizontal"));
                bool hasNext = step is not null && ordinal && position < count;
                SetValue(ConnectorVisibilityProperty, hasNext ? Visibility.Visible : Visibility.Collapsed);
                SetValue(CardColumnSpanProperty, Orientation == Orientation.Vertical || !hasNext ? 2 : 1);
                AutomationProperties.SetPositionInSet(this, ordinal ? position : -1); AutomationProperties.SetSizeOfSet(this, ordinal ? count : -1);
                VisualStateManager.GoToState(this, step is null ? "StateEmpty" : "State" + step.State, false);
                VisualStateManager.GoToState(this, Orientation == Orientation.Vertical ? "Vertical" : "Horizontal", false);
                VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
                if (!_again) break;
            }
        }
        finally { _refreshing = false; }
        if (_again && _queued == 0)
        {
            _queued = 1; int generation = _generation;
            if (!DispatcherQueue.TryEnqueue(() => { if (generation != _generation) return; _queued = 0; Refresh(); })) _queued = 0;
        }
        else if (FrameworkElementAutomationPeer.FromElement(this) is StepPeer peer) peer.Notify();
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new StepPeer(this);
    private sealed class StepPeer(IndustrialStepItem owner) : FrameworkElementAutomationPeer(owner)
    {
        private string _name = owner.AccessibleText, _status = owner.StateText;
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialStepItem);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.AccessibleText : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => owner.StateText;
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
        protected override string GetHelpTextCore() => owner.AccessibleText;
        /// <inheritdoc />
        /// <remarks>
        /// 为 StepPeer 约定 Get Children Core 的调用边界，依据工序步骤与进度的当前状态处理。
        /// <para>Defines the get children core operation for process steps within StepPeer.</para>
        /// </remarks>
        protected override IList<AutomationPeer> GetChildrenCore() => [];
        internal void Notify()
        {
            string name = owner.AccessibleText, status = owner.StateText;
            if (name != _name && string.IsNullOrEmpty(AutomationProperties.GetName(owner))) RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, _name, name);
            if (status != _status) RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, _status, status);
            _name = name; _status = status;
        }
    }
}
