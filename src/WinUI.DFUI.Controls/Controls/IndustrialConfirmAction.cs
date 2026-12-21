// ============================================================================
// 文件名称 / File Name   : IndustrialConfirmAction.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ConfirmAction 的操作确认。
//                          Coordinates operator confirmation for ConfirmAction in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ConfirmAction。
//                          Map view data and interaction results to ConfirmAction.
// 关键约束 / Constraints : 取消或中断不得视作确认成功。
//                          Cancellation or interruption cannot count as confirmation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

using VirtualKey = Windows.System.VirtualKey;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 ConfirmAction 的操作确认。
/// <para>Deliberate hold/slide confirmation. The application owns authorization and the consequential command.</para>
/// </summary>
public class IndustrialConfirmAction : Control
{
    /// <summary>
    /// Mode 的元数据默认值为 <c>IndustrialConfirmationMode.Hold</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>Mode defaults to <c>IndustrialConfirmationMode.Hold</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(IndustrialConfirmationMode), typeof(IndustrialConfirmAction), new PropertyMetadata(IndustrialConfirmationMode.Hold, OnPolicyChanged));
    /// <summary>
    /// 供 IndustrialConfirmAction 的绑定和样式定位 HoldDuration 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialConfirmAction.HoldDuration. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty HoldDurationProperty = DependencyProperty.Register(nameof(HoldDuration), typeof(TimeSpan), typeof(IndustrialConfirmAction), new PropertyMetadata(TimeSpan.FromSeconds(1.5), OnPolicyChanged));
    /// <summary>
    /// Command 的元数据默认值为 <c>null</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>Command defaults to <c>null</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(object), typeof(IndustrialConfirmAction), new PropertyMetadata(null, OnPolicyChanged));
    /// <summary>
    /// CommandParameter 的元数据默认值为 <c>null</c>，有效值变化时调用 OnPolicyChanged。
    /// <para>CommandParameter defaults to <c>null</c> in metadata. Effective changes invoke OnPolicyChanged.</para>
    /// </summary>
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(IndustrialConfirmAction), new PropertyMetadata(null, OnPolicyChanged));
    /// <summary>
    /// 供 IndustrialConfirmAction 的绑定和样式定位 Label 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialConfirmAction.Label. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata("", OnPolicyChanged));
    /// <summary>
    /// Progress 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0d</c>。
    /// <para>Progress uses the metadata default <c>0d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double), typeof(IndustrialConfirmAction), new PropertyMetadata(0d));
    /// <summary>
    /// SlideOffset 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>0d</c>。
    /// <para>SlideOffset uses the metadata default <c>0d</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty SlideOffsetProperty = DependencyProperty.Register(nameof(SlideOffset), typeof(double), typeof(IndustrialConfirmAction), new PropertyMetadata(0d));
    /// <summary>
    /// IsConfirming 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsConfirming uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsConfirmingProperty = DependencyProperty.Register(nameof(IsConfirming), typeof(bool), typeof(IndustrialConfirmAction), new PropertyMetadata(false));
    /// <summary>
    /// IsAvailable 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>false</c>。
    /// <para>IsAvailable uses the metadata default <c>false</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty IsAvailableProperty = DependencyProperty.Register(nameof(IsAvailable), typeof(bool), typeof(IndustrialConfirmAction), new PropertyMetadata(false));
    /// <summary>
    /// 供 IndustrialConfirmAction 的绑定和样式定位 StatusText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialConfirmAction.StatusText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialConfirmAction 的绑定和样式定位 HintText 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialConfirmAction.HintText. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty HintTextProperty = DependencyProperty.Register(nameof(HintText), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata(""));
    /// <summary>
    /// 供 IndustrialConfirmAction 的绑定和样式定位 CancelLabel 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialConfirmAction.CancelLabel. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty CancelLabelProperty = DependencyProperty.Register(nameof(CancelLabel), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata(""));
    private readonly ConfirmationGesture _gesture = new();
    private readonly RelayCommand _cancel;
    private ICommand? _observed, _gestureCommand;
    private object? _gestureParameter;
    private DispatcherQueueTimer? _timer;
    private InputActivationListener? _activation;
    private Pointer? _pointer;
    private FrameworkElement? _track, _handle;
    private TranslateTransform? _translation;
    private Button? _cancelButton;
    private long _serial, _started;
    private int _generation;
    private double _startX, _travel;
    private bool _attached, _completed, _cancelled;
    private bool _updating, _presentationDirty;

    /// <summary>
    /// 建立 IndustrialConfirmAction 的初始状态，供操作确认使用。
    /// <para>Prepares the initial IndustrialConfirmAction state for operator confirmation.</para>
    /// </summary>
    public IndustrialConfirmAction()
    {
        DefaultStyleKey = typeof(IndustrialConfirmAction);
        _cancel = new(Cancel, () => _gesture.Input != ConfirmationInput.None);
        Loaded += OnLoaded; Unloaded += OnUnloaded;
        IsEnabledChanged += (_, _) => { if (!IsEnabled) Cancel(); UpdatePresentation(); };
        SizeChanged += (_, args) => { if (args.PreviousSize.Width != args.NewSize.Width && _gesture.Input != ConfirmationInput.None) Cancel(); UpdatePresentation(); };
        SetValue(LabelProperty, ControlsText.Get("ConfirmActionLabel"));
        SetValue(CancelLabelProperty, ControlsText.Get("ConfirmActionCancel"));
        UpdatePresentation();
    }
    /// <summary>
    /// 由 IndustrialConfirmAction 的绑定或样式提供 Mode，本地赋值时注意依赖属性优先级。
    /// <para>Controls mode on IndustrialConfirmAction. Local values take precedence over styles.</para>
    /// </summary>
    public IndustrialConfirmationMode Mode { get => (IndustrialConfirmationMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    /// <summary>
    /// 由 IndustrialConfirmAction 的绑定或样式提供 HoldDuration，本地赋值时注意依赖属性优先级。
    /// <para>Controls hold duration on IndustrialConfirmAction. Local values take precedence over styles.</para>
    /// </summary>
    public TimeSpan HoldDuration { get => (TimeSpan)GetValue(HoldDurationProperty); set => SetValue(HoldDurationProperty, value); }
    /// <summary>
    /// 将  交给绑定命令，触发前应检查能否执行。
    /// <para>Delegates  to a bound command subject to execution availability.</para>
    /// </summary>
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    /// <summary>
    /// 允许页面通过 CommandParameter 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom command parameter content for the control template.</para>
    /// </summary>
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    /// <summary>
    /// 呈现 IndustrialConfirmAction 的 Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialConfirmAction label.</para>
    /// </summary>
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    /// <summary>
    /// 当前执行进度，完成状态以最终结果为准。
    /// <para>Execution progress independent of the final outcome.</para>
    /// </summary>
    public double Progress => (double)GetValue(ProgressProperty);
    /// <summary>
    /// 由 IndustrialConfirmAction 的绑定或样式提供 SlideOffset，本地赋值时注意依赖属性优先级。
    /// <para>Controls slide offset on IndustrialConfirmAction. Local values take precedence over styles.</para>
    /// </summary>
    public double SlideOffset => (double)GetValue(SlideOffsetProperty);
    /// <summary>
    /// 控制 Is Confirming 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is confirming behavior using the effective template value.</para>
    /// </summary>
    public bool IsConfirming => (bool)GetValue(IsConfirmingProperty);
    /// <summary>
    /// 控制 Is Available 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is available behavior using the effective template value.</para>
    /// </summary>
    public bool IsAvailable => (bool)GetValue(IsAvailableProperty);
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText => (string)GetValue(StatusTextProperty);
    /// <summary>
    /// 呈现 IndustrialConfirmAction 的 Hint Text，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialConfirmAction hint text.</para>
    /// </summary>
    public string HintText => (string)GetValue(HintTextProperty);
    /// <summary>
    /// 呈现 IndustrialConfirmAction 的 Cancel Label，允许页面绑定本地化文本。
    /// <para>Accepts localized display text for IndustrialConfirmAction cancel label.</para>
    /// </summary>
    public string CancelLabel => (string)GetValue(CancelLabelProperty);

    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
    protected override void OnApplyTemplate()
    {
        Cancel(); var old = _cancelButton;
        base.OnApplyTemplate();
        _track = GetTemplateChild("PART_SlideTrack") as FrameworkElement;
        if (_translation is not null) _translation.X = 0;
        _handle = GetTemplateChild("PART_SlideHandle") as FrameworkElement;
        _translation = _handle?.RenderTransform as TranslateTransform;
        _cancelButton = GetTemplateChild("PART_Cancel") as Button;
        if (old is not null && !ReferenceEquals(old, _cancelButton)) { old.ClearValue(Button.CommandProperty); old.IsEnabled = false; }
        if (_cancelButton is not null) _cancelButton.Command = _cancel;
        UpdatePresentation();
    }
    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _attached = true; _generation++; ObserveCommand();
        if (XamlRoot?.ContentIslandEnvironment is { } environment && environment.AppWindowId.Value != 0)
        {
            // The listener is shared by the native window. Unsubscribe, never dispose it.
            _activation = InputActivationListener.GetForWindowId(environment.AppWindowId);
            _activation.InputActivationChanged += OnActivationChanged;
        }
        UpdatePresentation();
    }
    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _attached = false; _generation++; Cancel(); ObserveCommand();
        if (_activation is not null) _activation.InputActivationChanged -= OnActivationChanged;
        _activation = null;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= OnTick; _timer = null; }
        UpdatePresentation();
    }
    private void OnActivationChanged(InputActivationListener sender, InputActivationListenerActivationChangedEventArgs args)
    {
        if (sender.State != InputActivationState.Activated) Cancel();
        UpdatePresentation();
    }
    private static void OnPolicyChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var control = (IndustrialConfirmAction)owner; control._generation++; control.Cancel();
        control._completed = false; control._cancelled = false; control.ObserveCommand(); control.UpdatePresentation();
    }
    private void ObserveCommand()
    {
        var command = _attached ? Command : null;
        if (ReferenceEquals(command, _observed)) return;
        if (_observed is not null) _observed.CanExecuteChanged -= OnCanExecuteChanged;
        _observed = command;
        if (_observed is not null) _observed.CanExecuteChanged += OnCanExecuteChanged;
    }
    private void OnCanExecuteChanged(object? sender, EventArgs args)
    {
        // Availability notifications invalidate the captured intent even if a worker restores
        // availability before this dispatcher gets to observe the intermediate state.
        void Apply() { if (!_attached) return; if (_gesture.Input != ConfirmationInput.None) Cancel(); UpdatePresentation(); }
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (DispatcherQueue.HasThreadAccess) Apply();
        else { int generation = Volatile.Read(ref _generation); DispatcherQueue.TryEnqueue(() => { if (generation == _generation) Apply(); }); }
    }
    private bool BaseAvailable() => _attached && IsLoaded && IsEnabled && Mode is IndustrialConfirmationMode.Hold or IndustrialConfirmationMode.Slide
        && ConfirmationGesture.ValidDuration(HoldDuration) && _activation?.State == InputActivationState.Activated;
    private bool RequestAvailable(ICommand? command, object? parameter, int version)
    {
        if (command is null || version != _generation || !BaseAvailable() || !ReferenceEquals(command, Command) || !ReferenceEquals(parameter, CommandParameter)) return false;
        if (!command.CanExecute(parameter)) return false;
        return version == _generation && BaseAvailable() && ReferenceEquals(command, Command) && ReferenceEquals(parameter, CommandParameter);
    }
    private bool Available() => RequestAvailable(Command, CommandParameter, _generation);
    private bool Start(ConfirmationInput input, Pointer? pointer = null)
    {
        if (_gesture.Input != ConfirmationInput.None) return false;
        int generation = _generation; var command = Command; var parameter = CommandParameter;
        if (!RequestAvailable(command, parameter, generation) || _gesture.Input != ConfirmationInput.None) return false;
        long token = ++_serial;
        if (!_gesture.Begin(input, token, HoldDuration)) return false;
        _gestureCommand = command; _gestureParameter = parameter; _started = Stopwatch.GetTimestamp(); _completed = _cancelled = false;
        _pointer = pointer;
        if (pointer is not null && !CapturePointer(pointer)) { Cancel(); return false; }
        if (generation != _generation || token != _gesture.Token) return false;
        _timer ??= DispatcherQueue.CreateTimer(); _timer.Interval = TimeSpan.FromMilliseconds(40);
        _timer.Tick -= OnTick; _timer.Tick += OnTick; _timer.Start(); UpdatePresentation();
        return generation == _generation && token == _gesture.Token;
    }
    private bool SameRequest() => ReferenceEquals(_gestureCommand, Command) && ReferenceEquals(_gestureParameter, CommandParameter);
    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        if (_gesture.Input == ConfirmationInput.None) { sender.Stop(); return; }
        int generation = _generation; long token = _gesture.Token;
        if (!SameRequest() || !RequestAvailable(_gestureCommand, _gestureParameter, generation) || token != _gesture.Token) { Cancel(); return; }
        var elapsed = Stopwatch.GetElapsedTime(_started);
        if (elapsed > HoldDuration + TimeSpan.FromSeconds(10)) { Cancel(); return; }
        _gesture.AdvanceHold(_gesture.Token, elapsed);
        if (_gesture.IsReady && _gesture.Input is ConfirmationInput.PointerHold or ConfirmationInput.KeyboardHold) Complete();
        else UpdatePresentation();
    }
    private void Complete()
    {
        var input = _gesture.Input; long token = _gesture.Token; var command = _gestureCommand; var parameter = _gestureParameter; int generation = _generation;
        if (Stopwatch.GetElapsedTime(_started) > HoldDuration + TimeSpan.FromSeconds(10) || !_gesture.IsReady
            || !RequestAvailable(command, parameter, generation) || token != _gesture.Token) { Cancel(); return; }
        if (!_gesture.Complete(input, token)) return;
        // Clear the attempt before callbacks; capture release and application availability can reenter.
        StopInput();
        if (!RequestAvailable(command, parameter, generation)) { Cancel(); return; }
        _completed = true; _cancelled = false;
        try { command!.Execute(parameter); }
        finally { UpdatePresentation(); }
    }
    /// <summary>
    /// IndustrialConfirmAction 处理 Cancel 时使用 StopInput，结果受本次调用上下文约束。
    /// <para>Cancels the current gesture without requesting the application command.</para>
    /// </summary>
    public void Cancel()
    {
        _generation++;
        if (_gesture.Input != ConfirmationInput.None) { _cancelled = true; _completed = false; }
        _gesture.Cancel(); StopInput(); UpdatePresentation();
    }
    private void StopInput()
    {
        _timer?.Stop(); _gestureCommand = null; _gestureParameter = null;
        var pointer = _pointer; _pointer = null; if (pointer is not null) ReleasePointerCapture(pointer);
    }
    /// <inheritdoc />
    /// <remarks>
    /// 在焦点移出时处理尚未结束的交互，防止旧输入状态影响下次操作。
    /// <para>Handles outstanding interaction on focus loss so stale input cannot affect the next operation.</para>
    /// </remarks>
    protected override void OnLostFocus(RoutedEventArgs args) { base.OnLostFocus(args); Cancel(); }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Pointer Pressed 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Pointer Pressed for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnPointerPressed(PointerRoutedEventArgs args)
    {
        base.OnPointerPressed(args);
        if (args.Handled || IsCancelSource(args.OriginalSource) || _gesture.Input != ConfirmationInput.None) return;
        var point = args.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed && args.Pointer.PointerDeviceType != Microsoft.UI.Input.PointerDeviceType.Touch) return;
        if (!Focus(FocusState.Pointer)) return;
        if (Mode == IndustrialConfirmationMode.Slide)
        {
            if (_track is null || _handle is null) return;
            var local = args.GetCurrentPoint(_track).Position; _travel = _track.ActualWidth - _handle.ActualWidth;
            if (_travel <= 1 || local.X < 0 || local.X > _handle.ActualWidth || local.Y < 0 || local.Y > _track.ActualHeight) return;
            _startX = local.X;
        }
        if (!Start(Mode == IndustrialConfirmationMode.Hold ? ConfirmationInput.PointerHold : ConfirmationInput.PointerSlide, args.Pointer)) return;
        args.Handled = true;
    }
    private bool IsCancelSource(object source)
    {
        for (var element = source as DependencyObject; element is not null && !ReferenceEquals(element, this); element = VisualTreeHelper.GetParent(element))
            if (ReferenceEquals(element, _cancelButton)) return true;
        return false;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Pointer Moved 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Pointer Moved for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnPointerMoved(PointerRoutedEventArgs args)
    {
        base.OnPointerMoved(args); if (_pointer?.PointerId != args.Pointer.PointerId) return;
        if (_gesture.Input == ConfirmationInput.PointerSlide && _track is not null)
        {
            var point = args.GetCurrentPoint(_track).Position;
            if (point.Y < 0 || point.Y > _track.ActualHeight) Cancel();
            else { _gesture.MoveSlide(_gesture.Token, (point.X - _startX) / _travel); UpdatePresentation(); }
        }
        else if (_gesture.Input == ConfirmationInput.PointerHold)
        { var p = args.GetCurrentPoint(this).Position; if (p.X < 0 || p.X > ActualWidth || p.Y < 0 || p.Y > ActualHeight) Cancel(); }
        args.Handled = true;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Pointer Released 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Pointer Released for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnPointerReleased(PointerRoutedEventArgs args)
    {
        base.OnPointerReleased(args); if (_pointer?.PointerId != args.Pointer.PointerId) return;
        if (_gesture.Input == ConfirmationInput.PointerHold)
        {
            var position = args.GetCurrentPoint(this).Position;
            if (position.X < 0 || position.X > ActualWidth || position.Y < 0 || position.Y > ActualHeight) { Cancel(); args.Handled = true; return; }
            _gesture.AdvanceHold(_gesture.Token, Stopwatch.GetElapsedTime(_started));
        }
        else if (_gesture.Input == ConfirmationInput.PointerSlide && _track is not null)
        {
            var position = args.GetCurrentPoint(_track).Position;
            if (position.Y < 0 || position.Y > _track.ActualHeight) { Cancel(); args.Handled = true; return; }
            _gesture.MoveSlide(_gesture.Token, (position.X - _startX) / _travel);
        }
        if (_gesture.IsReady) Complete(); else Cancel();
        args.Handled = true;
    }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Pointer Canceled 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Pointer Canceled for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnPointerCanceled(PointerRoutedEventArgs args) { base.OnPointerCanceled(args); if (_pointer?.PointerId == args.Pointer.PointerId) Cancel(); }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Pointer Capture Lost 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Pointer Capture Lost for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnPointerCaptureLost(PointerRoutedEventArgs args) { base.OnPointerCaptureLost(args); if (_pointer?.PointerId == args.Pointer.PointerId) Cancel(); }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Key Down 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Key Down for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnKeyDown(KeyRoutedEventArgs args)
    {
        base.OnKeyDown(args);
        if (args.Key == VirtualKey.Escape)
        { if (_gesture.Input != ConfirmationInput.None) { Cancel(); args.Handled = true; } return; }
        bool holdKey = args.Key == VirtualKey.Space && Mode == IndustrialConfirmationMode.Hold;
        bool slideKey = args.Key is VirtualKey.Left or VirtualKey.Right && Mode == IndustrialConfirmationMode.Slide;
        bool confirmKey = args.Key == VirtualKey.Enter && _gesture.Input is ConfirmationInput.KeyboardSlide or ConfirmationInput.Assisted;
        if (!holdKey && !slideKey && !confirmKey) return;
        args.Handled = true;
        if (args.KeyStatus.WasKeyDown) return;
        if (args.Key == VirtualKey.Space && Mode == IndustrialConfirmationMode.Hold) { Start(ConfirmationInput.KeyboardHold); return; }
        if (args.Key is VirtualKey.Left or VirtualKey.Right && Mode == IndustrialConfirmationMode.Slide)
        {
            if (_gesture.Input == ConfirmationInput.None && args.Key == VirtualKey.Right) Start(ConfirmationInput.KeyboardSlide);
            if (_gesture.Input == ConfirmationInput.KeyboardSlide)
            { _gesture.MoveSlide(_gesture.Token, Math.Round(_gesture.Progress + (args.Key == VirtualKey.Right ? .1 : -.1), 6)); UpdatePresentation(); }
        }
        if (confirmKey)
        {
            if (_gesture.Input == ConfirmationInput.Assisted) _gesture.AdvanceHold(_gesture.Token, Stopwatch.GetElapsedTime(_started));
            if (_gesture.IsReady) Complete();
        }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 响应 Key Up 回调，在 IndustrialConfirmAction 当前生命周期内处理状态变化。
    /// <para>Handles Key Up for the current IndustrialConfirmAction lifetime.</para>
    /// </remarks>
    protected override void OnKeyUp(KeyRoutedEventArgs args)
    {
        base.OnKeyUp(args);
        if (args.Key == VirtualKey.Space && _gesture.Input == ConfirmationInput.KeyboardHold)
        { _gesture.AdvanceHold(_gesture.Token, Stopwatch.GetElapsedTime(_started)); if (_gesture.IsReady) Complete(); else Cancel(); args.Handled = true; }
    }
    private void AssistiveInvoke()
    {
        if (_gesture.Input == ConfirmationInput.Assisted)
        { _gesture.AdvanceHold(_gesture.Token, Stopwatch.GetElapsedTime(_started)); if (_gesture.IsReady) Complete(); return; }
        if (_gesture.Input == ConfirmationInput.None && Focus(FocusState.Programmatic)) Start(ConfirmationInput.Assisted);
    }
    private void UpdatePresentation()
    {
        if (_updating) { _presentationDirty = true; return; }
        _updating = true;
        try
        {
            // A binding callback may cancel while presentation DPs are being published.
            // Reconcile once more without recursively calling application CanExecute forever.
            for (int pass = 0; pass < 2; pass++)
            {
            _presentationDirty = false;
            bool available = Available(); string old = StatusText;
            string state = !available ? "Unavailable" : _completed ? "Completed" : _gesture.IsReady ? "Ready" : _gesture.Input != ConfirmationInput.None ? "Confirming" : _cancelled ? "Cancelled" : "Idle";
            SetValue(ProgressProperty, _gesture.Progress); SetValue(IsConfirmingProperty, _gesture.Input != ConfirmationInput.None); SetValue(IsAvailableProperty, available);
            double offset = _gesture.Progress * Math.Max(0, (_track?.ActualWidth ?? 0) - (_handle?.ActualWidth ?? 0));
            SetValue(SlideOffsetProperty, offset);
            if (_translation is not null) _translation.X = offset;
            SetValue(StatusTextProperty, ControlsText.Get("ConfirmAction" + state));
            SetValue(HintTextProperty, string.Format(CultureInfo.CurrentCulture, ControlsText.Get(Mode == IndustrialConfirmationMode.Slide ? "ConfirmActionSlideHint" : "ConfirmActionHoldHint"), HoldDuration.TotalSeconds));
            VisualStateManager.GoToState(this, state, false); VisualStateManager.GoToState(this, Mode == IndustrialConfirmationMode.Slide ? "Slide" : "Hold", false);
            _cancel?.NotifyCanExecuteChanged();
            if (old != StatusText && _attached && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
            { peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, old, StatusText); if (AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged); }
            if (!_presentationDirty) break;
            }
        }
        finally { _updating = false; }
    }
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new ConfirmPeer(this);
    private sealed class ConfirmPeer(IndustrialConfirmAction owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider, IRangeValueProvider
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialConfirmAction);
        /// <inheritdoc />
        /// <remarks>
        /// 为 ConfirmPeer 约定 Is Enabled Core 的调用边界，依据操作确认的当前状态处理。
        /// <para>Defines the is enabled core operation for operator confirmation within ConfirmPeer.</para>
        /// </remarks>
        protected override bool IsEnabledCore() => owner.IsAvailable;
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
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
        protected override string GetHelpTextCore() => owner.HintText;
        /// <inheritdoc />
        /// <remarks>
        /// 将当前状态提供给辅助技术，避免只能通过颜色识别。
        /// <para>Exposes status through automation independently of visual color cues.</para>
        /// </remarks>
        protected override string GetItemStatusCore() => owner.StatusText;
        /// <inheritdoc />
        /// <remarks>
        /// 为 ConfirmPeer 约定 Get Pattern Core 的调用边界，依据操作确认的当前状态处理。
        /// <para>Defines the get pattern core operation for operator confirmation within ConfirmPeer.</para>
        /// </remarks>
        protected override object GetPatternCore(PatternInterface pattern) => pattern is PatternInterface.Invoke or PatternInterface.RangeValue ? this : base.GetPatternCore(pattern);
        /// <summary>
        /// ConfirmPeer 处理 Invoke 时使用 Available，结果受本次调用上下文约束。
        /// <para>Uses Available in the ConfirmPeer path for invoke.</para>
        /// </summary>
        public void Invoke() { if (!owner.Available()) throw new ElementNotEnabledException(); owner.AssistiveInvoke(); }
        /// <summary>
        /// 供 ConfirmPeer 在处理 Is Read Only 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for is read only in ConfirmPeer. Re-evaluate after a state change.</para>
        /// </summary>
        public bool IsReadOnly => true;
        /// <summary>
        /// 由当前实例的 <c>0</c> 计算，读取时以 ConfirmPeer 的状态为准。
        /// <para>Derived from <c>0</c> in the current ConfirmPeer context.</para>
        /// </summary>
        public double LargeChange => 0;
        /// <summary>
        /// 由当前实例的 <c>0</c> 计算，读取时以 ConfirmPeer 的状态为准。
        /// <para>Derived from <c>0</c> in the current ConfirmPeer context.</para>
        /// </summary>
        public double SmallChange => 0;
        /// <summary>
        /// 允许区间的下界，需与上界一起核对。
        /// <para>Lower limit to evaluate alongside the maximum.</para>
        /// </summary>
        public double Minimum => 0;
        /// <summary>
        /// 允许区间的上界，需与下界一起核对。
        /// <para>Upper limit to evaluate alongside the minimum.</para>
        /// </summary>
        public double Maximum => 1;
        /// <summary>
        /// 由当前实例的 <c>owner._gesture.Progress</c> 计算，读取时以 ConfirmPeer 的状态为准。
        /// <para>Derived from <c>owner._gesture.Progress</c> in the current ConfirmPeer context.</para>
        /// </summary>
        public double Value => owner._gesture.Progress;
        /// <summary>
        /// 为 ConfirmPeer 约定 Set Value 的调用边界，依据操作确认的当前状态处理。
        /// <para>Defines the set value operation for operator confirmation within ConfirmPeer.</para>
        /// </summary>
        /// <param name="value">传给 SetValue 的 double 输入。 / double input to SetValue.</param>
        /// <exception cref="InvalidOperationException">当前状态无法完成 SetValue 所要求的操作。 / The current state prevents completion of set value.</exception>
        public void SetValue(double value) => throw new InvalidOperationException("Confirmation progress is read-only.");
    }
}
