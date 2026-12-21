// ============================================================================
// 文件名称 / File Name   : IndustrialStateView.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 StateView 的界面状态和数据绑定。
//                          Coordinates view state and data binding for StateView in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 StateView。
//                          Map view data and interaction results to StateView.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 StateView 的界面状态和数据绑定。
/// <para>Displays a consumer-owned loading state without starting work or changing its state binding.</para>
/// </summary>
public class IndustrialStateView : ContentControl
{
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 FeedbackPadding 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.FeedbackPadding. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty FeedbackPaddingProperty = DependencyProperty.Register(nameof(FeedbackPadding), typeof(Thickness), typeof(IndustrialStateView), new PropertyMetadata(default(Thickness)));
    /// <summary>
    /// 由 IndustrialStateView 的绑定或样式提供 FeedbackPadding，本地赋值时注意依赖属性优先级。
    /// <para>Inset for loading, empty and error feedback only. Content keeps its own full viewport.</para>
    /// </summary>
    public Thickness FeedbackPadding { get => (Thickness)GetValue(FeedbackPaddingProperty); set => SetValue(FeedbackPaddingProperty, value); }
    /// <summary>
    /// State 的元数据默认值为 <c>IndustrialViewState.Empty</c>，有效值变化时调用 OnPresentationChanged。
    /// <para>State defaults to <c>IndustrialViewState.Empty</c> in metadata. Effective changes invoke OnPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialStateView), new PropertyMetadata(IndustrialViewState.Empty, OnPresentationChanged));
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 Title 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.Title. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 Description 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.Description. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 RetryLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.RetryLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty RetryLabelProperty = DependencyProperty.Register(nameof(RetryLabel), typeof(string), typeof(IndustrialStateView), new PropertyMetadata("", OnPresentationChanged));
    /// <summary>
    /// IsRetryEnabled 的元数据默认值为 <c>true</c>，有效值变化时调用 OnPresentationChanged。
    /// <para>IsRetryEnabled defaults to <c>true</c> in metadata. Effective changes invoke OnPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty IsRetryEnabledProperty = DependencyProperty.Register(nameof(IsRetryEnabled), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(true, OnPresentationChanged));
    /// <summary>
    /// RetryCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnPresentationChanged。
    /// <para>RetryCommand defaults to <c>null</c> in metadata. Effective changes invoke OnPresentationChanged.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialStateView), new PropertyMetadata(null, OnPresentationChanged));
    /// <summary>
    /// RetryCommandParameter 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>RetryCommandParameter uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty RetryCommandParameterProperty = DependencyProperty.Register(nameof(RetryCommandParameter), typeof(object), typeof(IndustrialStateView), new PropertyMetadata(null));
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 EffectiveTitle 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.EffectiveTitle. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty EffectiveTitleProperty = DependencyProperty.Register(nameof(EffectiveTitle), typeof(string), typeof(IndustrialStateView), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialStateView 的绑定和样式定位 EffectiveRetryLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialStateView.EffectiveRetryLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty EffectiveRetryLabelProperty = DependencyProperty.Register(nameof(EffectiveRetryLabel), typeof(string), typeof(IndustrialStateView), new PropertyMetadata(""));
    /// <summary>
    /// IsBusy 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsBusy uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsBusyProperty = DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(false));
    /// <summary>
    /// CanRetry 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>CanRetry uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CanRetryProperty = DependencyProperty.Register(nameof(CanRetry), typeof(bool), typeof(IndustrialStateView), new PropertyMetadata(false));
    private Button? _retry;
    private EventHandler? _retryRequested;
    private IndustrialViewState _announcedState = IndustrialViewState.Empty;
    private string _announcedDescription = "";

    /// <summary>
    /// 建立 IndustrialStateView 的初始状态，供组件调用与数据传递使用。
    /// <para>Prepares the initial IndustrialStateView state for component calls and data flow.</para>
    /// </summary>
    public IndustrialStateView()
    {
        DefaultStyleKey = typeof(IndustrialStateView);
        Loaded += (_, _) => UpdatePresentation();
        Unloaded += (_, _) => UpdatePresentation();
        UpdatePresentation();
    }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(value)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(value)</c>.</exception>
    public IndustrialViewState State
    {
        get => (IndustrialViewState)GetValue(StateProperty);
        set { if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(StateProperty, value); }
    }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>
    /// 补充当前项目的上下文，供界面展示。
    /// <para>Additional context for the displayed item.</para>
    /// </summary>
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    /// <summary>
    /// 呈现 IndustrialStateView 的 Retry Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStateView retry label.</para>
    /// </summary>
    public string RetryLabel { get => (string)GetValue(RetryLabelProperty); set => SetValue(RetryLabelProperty, value); }
    /// <summary>
    /// 控制 Is Retry Enabled 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is retry enabled behavior using the effective template value.</para>
    /// </summary>
    public bool IsRetryEnabled { get => (bool)GetValue(IsRetryEnabledProperty); set => SetValue(IsRetryEnabledProperty, value); }
    /// <summary>
    /// 将 Retry 交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates retry to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    /// <summary>
    /// 允许页面通过 RetryCommandParameter 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom retry command parameter content for the control template.</para>
    /// </summary>
    public object? RetryCommandParameter { get => GetValue(RetryCommandParameterProperty); set => SetValue(RetryCommandParameterProperty, value); }
    /// <summary>
    /// 呈现 IndustrialStateView 的 Effective Title，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStateView effective title.</para>
    /// </summary>
    public string EffectiveTitle => (string)GetValue(EffectiveTitleProperty);
    /// <summary>
    /// 呈现 IndustrialStateView 的 Effective Retry Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialStateView effective retry label.</para>
    /// </summary>
    public string EffectiveRetryLabel => (string)GetValue(EffectiveRetryLabelProperty);
    /// <summary>
    /// 控制 Is Busy 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is busy behavior using the effective template value.</para>
    /// </summary>
    public bool IsBusy => (bool)GetValue(IsBusyProperty);
    /// <summary>
    /// 是否允许在当前状态下再次尝试。
    /// <para>Whether another attempt is permitted in the current state.</para>
    /// </summary>
    public bool CanRetry => (bool)GetValue(CanRetryProperty);

    /// <summary>
    /// 在 IndustrialStateView 的 Retry Requested 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised on the UI thread for an enabled error-state retry when RetryCommand is null.</para>
    /// </summary>
    public event EventHandler? RetryRequested
    {
        add { _retryRequested += value; UpdatePresentation(); }
        remove { _retryRequested -= value; UpdatePresentation(); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        if (_retry is not null)
        {
            _retry.Click -= OnRetry;
            _retry.ClearValue(Button.CommandProperty);
            _retry.ClearValue(Button.CommandParameterProperty);
            _retry.IsEnabled = false;
        }
        base.OnApplyTemplate();
        _retry = GetTemplateChild("PART_Retry") as Button;
        if (_retry is not null)
        {
            _retry.SetBinding(Button.CommandProperty, new Binding { Source = this, Path = new PropertyPath(nameof(RetryCommand)) });
            _retry.SetBinding(Button.CommandParameterProperty, new Binding { Source = this, Path = new PropertyPath(nameof(RetryCommandParameter)) });
            _retry.SetBinding(IsEnabledProperty, new Binding { Source = this, Path = new PropertyPath(nameof(CanRetry)) });
            _retry.Click += OnRetry;
        }
        UpdatePresentation();
    }
    private void OnRetry(object sender, RoutedEventArgs args)
    {
        if (CanRetry && IsEnabled && RetryCommand is null)
            _retryRequested?.Invoke(this, EventArgs.Empty);
    }
    private static void OnPresentationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialStateView)sender).UpdatePresentation();
    private void UpdatePresentation()
    {
        string previous = EffectiveTitle;
        bool stateChanged = _announcedState != State;
        string previousDescription = _announcedDescription;
        _announcedState = State;
        _announcedDescription = Description;
        string title = !string.IsNullOrWhiteSpace(Title) ? Title : State switch
        {
            IndustrialViewState.Empty => ControlsText.Get("StateEmptyTitle"),
            IndustrialViewState.Busy => ControlsText.Get("StateBusyTitle"),
            IndustrialViewState.Error => ControlsText.Get("StateErrorTitle"),
            _ => ""
        };
        SetValue(EffectiveTitleProperty, title);
        SetValue(EffectiveRetryLabelProperty, string.IsNullOrWhiteSpace(RetryLabel) ? ControlsText.Get("StateRetry") : RetryLabel);
        SetValue(IsBusyProperty, IsLoaded && State == IndustrialViewState.Busy);
        SetValue(CanRetryProperty, IsLoaded && State == IndustrialViewState.Error && IsRetryEnabled
            && (RetryCommand is not null || _retryRequested is not null));
        VisualStateManager.GoToState(this, "State" + State, useTransitions: false);
        if (FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (previous != title && string.IsNullOrEmpty(AutomationProperties.GetName(this)))
                peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, title);
            if (previousDescription != Description && string.IsNullOrEmpty(AutomationProperties.GetHelpText(this)))
                peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, previousDescription, Description);
            if (IsLoaded && (previous != title || stateChanged || previousDescription != Description)
                && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off)
                peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new StateViewPeer(this);
    private sealed class StateViewPeer(IndustrialStateView owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialStateView);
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
        /// <inheritdoc />
        /// <remarks>
        /// 为辅助技术补充名称以外的操作提示。
        /// <para>Provides assistive instructions beyond the control name.</para>
        /// </remarks>
        protected override string GetHelpTextCore() => string.IsNullOrEmpty(AutomationProperties.GetHelpText(owner)) ? owner.Description : base.GetHelpTextCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => string.IsNullOrEmpty(AutomationProperties.GetItemStatus(owner)) ? owner.State switch
        {
            IndustrialViewState.Empty => ControlsText.Get("StateEmptyTitle"),
            IndustrialViewState.Busy => ControlsText.Get("StateBusyTitle"),
            IndustrialViewState.Error => ControlsText.Get("StateErrorTitle"),
            _ => ""
        } : base.GetItemStatusCore();
    }
}
