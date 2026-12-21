// ============================================================================
// 文件名称 / File Name   : IndustrialAlarmBanner.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 AlarmBanner 的报警列表和确认状态。
//                          Coordinates alarm display and acknowledgement for AlarmBanner in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 AlarmBanner。
//                          Map view data and interaction results to AlarmBanner.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Alarms;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 AlarmBanner 的报警列表和确认状态。
/// <para>A window-local, live alarm strip. Acknowledgment and audible-output control belong to the application.</para>
/// </summary>
public class IndustrialAlarmBanner : Control
{
    /// <summary>
    /// AlarmService 的元数据默认值为 <c>null</c>，有效值变化时调用 OnServiceChanged。
    /// <para>AlarmService defaults to <c>null</c> in metadata. Effective changes invoke OnServiceChanged.</para>
    /// </summary>
    public static readonly DependencyProperty AlarmServiceProperty = DependencyProperty.Register(nameof(AlarmService), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnServiceChanged));
    /// <summary>
    /// AcknowledgeCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnCommandChanged。
    /// <para>AcknowledgeCommand defaults to <c>null</c> in metadata. Effective changes invoke OnCommandChanged.</para>
    /// </summary>
    public static readonly DependencyProperty AcknowledgeCommandProperty = DependencyProperty.Register(nameof(AcknowledgeCommand), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnCommandChanged));
    /// <summary>
    /// SilenceCommand 的元数据默认值为 <c>null</c>，有效值变化时调用 OnCommandChanged。
    /// <para>SilenceCommand defaults to <c>null</c> in metadata. Effective changes invoke OnCommandChanged.</para>
    /// </summary>
    public static readonly DependencyProperty SilenceCommandProperty = DependencyProperty.Register(nameof(SilenceCommand), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnCommandChanged));
    /// <summary>
    /// CurrentItem 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>CurrentItem uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty CurrentItemProperty = DependencyProperty.Register(nameof(CurrentItem), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null));
    /// <summary>
    /// UnacknowledgedCount 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>UnacknowledgedCount uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty UnacknowledgedCountProperty = DependencyProperty.Register(nameof(UnacknowledgedCount), typeof(int), typeof(IndustrialAlarmBanner), new PropertyMetadata(0));
    /// <summary>
    /// DisplayCount 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0</c>。
    /// <para>DisplayCount uses the metadata default <c>0</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty DisplayCountProperty = DependencyProperty.Register(nameof(DisplayCount), typeof(int), typeof(IndustrialAlarmBanner), new PropertyMetadata(0));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 MessageText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.MessageText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty MessageTextProperty = DependencyProperty.Register(nameof(MessageText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 PositionText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.PositionText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(nameof(PositionText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 SeverityText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.SeverityText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SeverityTextProperty = DependencyProperty.Register(nameof(SeverityText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 StateText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.StateText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 AcknowledgeLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.AcknowledgeLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty AcknowledgeLabelProperty = DependencyProperty.Register(nameof(AcknowledgeLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 SilenceLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.SilenceLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty SilenceLabelProperty = DependencyProperty.Register(nameof(SilenceLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 PreviousLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.PreviousLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty PreviousLabelProperty = DependencyProperty.Register(nameof(PreviousLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialAlarmBanner 的绑定和样式定位 NextLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialAlarmBanner.NextLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty NextLabelProperty = DependencyProperty.Register(nameof(NextLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    private readonly AlarmBannerSelection _selection = new();
    private readonly RelayCommand _previous, _next, _acknowledge, _silence;
    private readonly List<ICommand> _observed = [];
    private DispatcherQueueTimer? _timer;
    private Button? _previousButton, _nextButton, _acknowledgeButton, _silenceButton;
    private bool _attached;
    private int _lifetime;

    /// <summary>
    /// 建立 IndustrialAlarmBanner 的初始状态，供报警列表和确认状态使用。
    /// <para>Prepares the initial IndustrialAlarmBanner state for alarm display and acknowledgement.</para>
    /// </summary>
    public IndustrialAlarmBanner()
    {
        DefaultStyleKey = typeof(IndustrialAlarmBanner);
        _previous = new(() => Move(false), CanMove);
        _next = new(() => Move(true), CanMove);
        _acknowledge = new(() => Execute(false), () => CanExecute(false));
        _silence = new(() => Execute(true), () => CanExecute(true));
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += (_, _) => UpdatePresentation();
        SizeChanged += (_, _) => UpdateLayoutState();
        SetValue(AcknowledgeLabelProperty, ControlsText.Get("AlarmBannerAcknowledge"));
        SetValue(SilenceLabelProperty, ControlsText.Get("AlarmBannerSilence"));
        SetValue(PreviousLabelProperty, ControlsText.Get("AlarmBannerPrevious"));
        SetValue(NextLabelProperty, ControlsText.Get("AlarmBannerNext"));
        UpdatePresentation();
    }
    /// <summary>
    /// 提供当前报警集合及确认状态的服务。
    /// <para>Supplies alarms and their acknowledgement state.</para>
    /// </summary>
    public IDfuiAlarmService? AlarmService { get => (IDfuiAlarmService?)GetValue(AlarmServiceProperty); set => SetValue(AlarmServiceProperty, value); }
    /// <summary>
    /// 针对当前报警发起确认，不等同于清除故障。
    /// <para>Acknowledges the current alarm without clearing the underlying fault.</para>
    /// </summary>
    public ICommand? AcknowledgeCommand { get => (ICommand?)GetValue(AcknowledgeCommandProperty); set => SetValue(AcknowledgeCommandProperty, value); }
    /// <summary>
    /// 请求消音，保留未确认的报警记录。
    /// <para>Requests silence while retaining unacknowledged alarms.</para>
    /// </summary>
    public ICommand? SilenceCommand { get => (ICommand?)GetValue(SilenceCommandProperty); set => SetValue(SilenceCommandProperty, value); }
    /// <summary>
    /// 本次交互对应的数据项，刷新时重新核对。
    /// <para>Item targeted by the interaction. Recheck after refresh.</para>
    /// </summary>
    public DfuiAlarmOccurrence? CurrentItem => (DfuiAlarmOccurrence?)GetValue(CurrentItemProperty);
    /// <summary>
    /// 尚未确认的报警数量，与当前显示条数分开统计。
    /// <para>Counts pending acknowledgements independently of the visible subset.</para>
    /// </summary>
    public int UnacknowledgedCount => (int)GetValue(UnacknowledgedCountProperty);
    /// <summary>
    /// 由 IndustrialAlarmBanner 的绑定或样式提供 DisplayCount，本地赋值时注意依赖属性优先级。
    /// <para>Controls display count on IndustrialAlarmBanner. Local values take precedence over styles.</para>
    /// </summary>
    public int DisplayCount => (int)GetValue(DisplayCountProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Message Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner message text.</para>
    /// </summary>
    public string MessageText => (string)GetValue(MessageTextProperty);
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Position Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner position text.</para>
    /// </summary>
    public string PositionText => (string)GetValue(PositionTextProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Severity Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner severity text.</para>
    /// </summary>
    public string SeverityText => (string)GetValue(SeverityTextProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 State Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner state text.</para>
    /// </summary>
    public string StateText => (string)GetValue(StateTextProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Acknowledge Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner acknowledge label.</para>
    /// </summary>
    public string AcknowledgeLabel => (string)GetValue(AcknowledgeLabelProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Silence Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner silence label.</para>
    /// </summary>
    public string SilenceLabel => (string)GetValue(SilenceLabelProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Previous Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner previous label.</para>
    /// </summary>
    public string PreviousLabel => (string)GetValue(PreviousLabelProperty);
    /// <summary>
    /// 呈现 IndustrialAlarmBanner 的 Next Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialAlarmBanner next label.</para>
    /// </summary>
    public string NextLabel => (string)GetValue(NextLabelProperty);

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        var old = new[] { _previousButton, _nextButton, _acknowledgeButton, _silenceButton };
        base.OnApplyTemplate();
        _previousButton = GetTemplateChild("PART_Previous") as Button;
        _nextButton = GetTemplateChild("PART_Next") as Button;
        _acknowledgeButton = GetTemplateChild("PART_Acknowledge") as Button;
        _silenceButton = GetTemplateChild("PART_Silence") as Button;
        foreach (var button in old)
        {
            if (button is null || button == _previousButton || button == _nextButton || button == _acknowledgeButton || button == _silenceButton) continue;
            button.ClearValue(Button.CommandProperty); button.IsEnabled = false;
        }
        if (_previousButton is not null) _previousButton.Command = _previous;
        if (_nextButton is not null) _nextButton.Command = _next;
        if (_acknowledgeButton is not null) _acknowledgeButton.Command = _acknowledge;
        if (_silenceButton is not null) _silenceButton.Command = _silence;
        UpdatePresentation();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _attached = true; _lifetime++; ObserveCommands(); Refresh();
        _timer ??= DispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(250);
        _timer.Tick -= OnTick; _timer.Tick += OnTick; _timer.Start();
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _attached = false; _lifetime++;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= OnTick; }
        ObserveCommands(); _selection.Reset(); UpdatePresentation();
    }
    private void OnTick(DispatcherQueueTimer sender, object args) => Refresh();
    private void Refresh()
    {
        if (_attached && AlarmService is { } service)
        { if (_selection.Update(service.Read())) UpdatePresentation(); }
        else UpdatePresentation();
    }
    private static void OnServiceChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var banner = (IndustrialAlarmBanner)owner; banner._selection.Reset(); banner.Refresh();
    }
    private static void OnCommandChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var banner = (IndustrialAlarmBanner)owner; banner._lifetime++; banner.ObserveCommands(); banner.UpdatePresentation();
    }
    private void ObserveCommands()
    {
        foreach (var command in _observed) command.CanExecuteChanged -= OnCanExecuteChanged;
        _observed.Clear();
        if (!_attached) return;
        foreach (var command in new[] { AcknowledgeCommand, SilenceCommand })
            if (command is not null && !_observed.Any(observed => ReferenceEquals(observed, command))) { _observed.Add(command); command.CanExecuteChanged += OnCanExecuteChanged; }
    }
    private void OnCanExecuteChanged(object? sender, EventArgs args)
    {
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (DispatcherQueue.HasThreadAccess) { if (_attached) UpdatePresentation(); return; }
        int lifetime = Volatile.Read(ref _lifetime);
        DispatcherQueue.TryEnqueue(() => { if (_attached && lifetime == _lifetime) UpdatePresentation(); });
    }
    private bool CanMove() => _attached && IsLoaded && IsEnabled && _selection.Count > 1;
    private void Move(bool next) { if (!CanMove()) return; _selection.Move(next); UpdatePresentation(); }
    private bool CanExecute(bool silence) => _attached && IsLoaded && IsEnabled && _selection.Current is { } row
        && (silence || !row.IsAcknowledged) && (silence ? SilenceCommand : AcknowledgeCommand) is { } command && command.CanExecute(row);
    private void Execute(bool silence)
    {
        // Capture the displayed occurrence. A delayed request must never target a newly raised occurrence.
        var row = _selection.Current; var command = silence ? SilenceCommand : AcknowledgeCommand;
        int lifetime = _lifetime;
        if (!_attached || !IsLoaded || !IsEnabled || row is null || command is null || (!silence && row.IsAcknowledged)) return;
        if (!command.CanExecute(row)) return;
        // Application-owned availability can reenter XAML. Never invoke an unchecked replacement.
        if (!_attached || !IsLoaded || !IsEnabled || lifetime != _lifetime || !ReferenceEquals(row, _selection.Current)
            || !ReferenceEquals(command, silence ? SilenceCommand : AcknowledgeCommand)) return;
        command.Execute(row); Refresh(); UpdatePresentation();
    }
    private void UpdatePresentation()
    {
        var row = _selection.Current;
        string previous = StatusText;
        string message = row is null ? ControlsText.Get("AlarmBannerEmpty") : row.Definition.Title;
        string severity = row is null ? "" : ControlsText.Get("AlarmBanner" + row.Definition.Severity);
        string state = row is null ? "" : ControlsText.Get(row.IsActive ? "AlarmBannerActive" : "AlarmBannerRecovered")
            + " / " + ControlsText.Get(row.IsAcknowledged ? "AlarmBannerAcknowledged" : "AlarmBannerUnacknowledged");
        string priority = ControlsText.Get(_selection.HighestUnacknowledgedSeverity is { } highest ? "AlarmBanner" + highest : "AlarmBannerNone");
        string count = string.Format(CultureInfo.CurrentCulture, ControlsText.Get("AlarmBannerCount"), _selection.UnacknowledgedCount, priority);
        string status = row is null ? message : $"{count} · {severity} · {row.Definition.Source} / {row.Definition.Key} · {message} · {state}";
        SetValue(CurrentItemProperty, row); SetValue(UnacknowledgedCountProperty, _selection.UnacknowledgedCount); SetValue(DisplayCountProperty, _selection.Count);
        SetValue(MessageTextProperty, message); SetValue(StatusTextProperty, status); SetValue(SeverityTextProperty, severity); SetValue(StateTextProperty, state);
        SetValue(PositionTextProperty, string.Format(CultureInfo.CurrentCulture, ControlsText.Get("AlarmBannerPosition"), _selection.Count == 0 ? 0 : _selection.Index + 1, _selection.Count, _selection.UnacknowledgedCount, priority));
        VisualStateManager.GoToState(this, row is null ? "Empty" : row.Definition.Severity.ToString(), false);
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
        UpdateLayoutState();
        _previous?.NotifyCanExecuteChanged(); _next?.NotifyCanExecuteChanged(); _acknowledge?.NotifyCanExecuteChanged(); _silence?.NotifyCanExecuteChanged();
        if (previous != status && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this))) peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, status);
            if (_attached && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    private void UpdateLayoutState() => VisualStateManager.GoToState(this, ActualWidth < 660 ? "Narrow" : "Wide", false);
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new BannerPeer(this);
    private sealed class BannerPeer(IndustrialAlarmBanner owner) : FrameworkElementAutomationPeer(owner)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialAlarmBanner);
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
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.StatusText : base.GetNameCore();
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => owner.StatusText;
    }
}
