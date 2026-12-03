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

public enum IndustrialConfirmationMode { Hold, Slide }

/// <summary>Deliberate hold/slide confirmation. The application owns authorization and the consequential command.</summary>
public class IndustrialConfirmAction : Control
{
    public static readonly DependencyProperty ModeProperty = DependencyProperty.Register(nameof(Mode), typeof(IndustrialConfirmationMode), typeof(IndustrialConfirmAction), new PropertyMetadata(IndustrialConfirmationMode.Hold, OnPolicyChanged));
    public static readonly DependencyProperty HoldDurationProperty = DependencyProperty.Register(nameof(HoldDuration), typeof(TimeSpan), typeof(IndustrialConfirmAction), new PropertyMetadata(TimeSpan.FromSeconds(1.5), OnPolicyChanged));
    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(nameof(Command), typeof(object), typeof(IndustrialConfirmAction), new PropertyMetadata(null, OnPolicyChanged));
    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(IndustrialConfirmAction), new PropertyMetadata(null, OnPolicyChanged));
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(nameof(Label), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata("", OnPolicyChanged));
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double), typeof(IndustrialConfirmAction), new PropertyMetadata(0d));
    public static readonly DependencyProperty SlideOffsetProperty = DependencyProperty.Register(nameof(SlideOffset), typeof(double), typeof(IndustrialConfirmAction), new PropertyMetadata(0d));
    public static readonly DependencyProperty IsConfirmingProperty = DependencyProperty.Register(nameof(IsConfirming), typeof(bool), typeof(IndustrialConfirmAction), new PropertyMetadata(false));
    public static readonly DependencyProperty IsAvailableProperty = DependencyProperty.Register(nameof(IsAvailable), typeof(bool), typeof(IndustrialConfirmAction), new PropertyMetadata(false));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata(""));
    public static readonly DependencyProperty HintTextProperty = DependencyProperty.Register(nameof(HintText), typeof(string), typeof(IndustrialConfirmAction), new PropertyMetadata(""));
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
    public IndustrialConfirmationMode Mode { get => (IndustrialConfirmationMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
    public TimeSpan HoldDuration { get => (TimeSpan)GetValue(HoldDurationProperty); set => SetValue(HoldDurationProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public double Progress => (double)GetValue(ProgressProperty);
    public double SlideOffset => (double)GetValue(SlideOffsetProperty);
    public bool IsConfirming => (bool)GetValue(IsConfirmingProperty);
    public bool IsAvailable => (bool)GetValue(IsAvailableProperty);
    public string StatusText => (string)GetValue(StatusTextProperty);
    public string HintText => (string)GetValue(HintTextProperty);
    public string CancelLabel => (string)GetValue(CancelLabelProperty);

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
    /// <summary>Cancels the current gesture without requesting the application command.</summary>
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
    protected override void OnLostFocus(RoutedEventArgs args) { base.OnLostFocus(args); Cancel(); }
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
    protected override void OnPointerCanceled(PointerRoutedEventArgs args) { base.OnPointerCanceled(args); if (_pointer?.PointerId == args.Pointer.PointerId) Cancel(); }
    protected override void OnPointerCaptureLost(PointerRoutedEventArgs args) { base.OnPointerCaptureLost(args); if (_pointer?.PointerId == args.Pointer.PointerId) Cancel(); }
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
    protected override AutomationPeer OnCreateAutomationPeer() => new ConfirmPeer(this);
    private sealed class ConfirmPeer(IndustrialConfirmAction owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider, IRangeValueProvider
    {
        protected override string GetClassNameCore() => nameof(IndustrialConfirmAction);
        protected override bool IsEnabledCore() => owner.IsAvailable;
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.Label : base.GetNameCore();
        protected override string GetHelpTextCore() => owner.HintText;
        protected override string GetItemStatusCore() => owner.StatusText;
        protected override object GetPatternCore(PatternInterface pattern) => pattern is PatternInterface.Invoke or PatternInterface.RangeValue ? this : base.GetPatternCore(pattern);
        public void Invoke() { if (!owner.Available()) throw new ElementNotEnabledException(); owner.AssistiveInvoke(); }
        public bool IsReadOnly => true;
        public double LargeChange => 0;
        public double SmallChange => 0;
        public double Minimum => 0;
        public double Maximum => 1;
        public double Value => owner._gesture.Progress;
        public void SetValue(double value) => throw new InvalidOperationException("Confirmation progress is read-only.");
    }
}
