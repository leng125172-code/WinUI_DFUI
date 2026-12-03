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

/// <summary>A window-local, live alarm strip. Acknowledgment and audible-output control belong to the application.</summary>
public class IndustrialAlarmBanner : Control
{
    public static readonly DependencyProperty AlarmServiceProperty = DependencyProperty.Register(nameof(AlarmService), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnServiceChanged));
    public static readonly DependencyProperty AcknowledgeCommandProperty = DependencyProperty.Register(nameof(AcknowledgeCommand), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnCommandChanged));
    public static readonly DependencyProperty SilenceCommandProperty = DependencyProperty.Register(nameof(SilenceCommand), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null, OnCommandChanged));
    public static readonly DependencyProperty CurrentItemProperty = DependencyProperty.Register(nameof(CurrentItem), typeof(object), typeof(IndustrialAlarmBanner), new PropertyMetadata(null));
    public static readonly DependencyProperty UnacknowledgedCountProperty = DependencyProperty.Register(nameof(UnacknowledgedCount), typeof(int), typeof(IndustrialAlarmBanner), new PropertyMetadata(0));
    public static readonly DependencyProperty DisplayCountProperty = DependencyProperty.Register(nameof(DisplayCount), typeof(int), typeof(IndustrialAlarmBanner), new PropertyMetadata(0));
    public static readonly DependencyProperty MessageTextProperty = DependencyProperty.Register(nameof(MessageText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(nameof(PositionText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty SeverityTextProperty = DependencyProperty.Register(nameof(SeverityText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty AcknowledgeLabelProperty = DependencyProperty.Register(nameof(AcknowledgeLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty SilenceLabelProperty = DependencyProperty.Register(nameof(SilenceLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty PreviousLabelProperty = DependencyProperty.Register(nameof(PreviousLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    public static readonly DependencyProperty NextLabelProperty = DependencyProperty.Register(nameof(NextLabel), typeof(string), typeof(IndustrialAlarmBanner), new PropertyMetadata(""));
    private readonly AlarmBannerSelection _selection = new();
    private readonly RelayCommand _previous, _next, _acknowledge, _silence;
    private readonly List<ICommand> _observed = [];
    private DispatcherQueueTimer? _timer;
    private Button? _previousButton, _nextButton, _acknowledgeButton, _silenceButton;
    private bool _attached;
    private int _lifetime;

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
    public IDfuiAlarmService? AlarmService { get => (IDfuiAlarmService?)GetValue(AlarmServiceProperty); set => SetValue(AlarmServiceProperty, value); }
    public ICommand? AcknowledgeCommand { get => (ICommand?)GetValue(AcknowledgeCommandProperty); set => SetValue(AcknowledgeCommandProperty, value); }
    public ICommand? SilenceCommand { get => (ICommand?)GetValue(SilenceCommandProperty); set => SetValue(SilenceCommandProperty, value); }
    public DfuiAlarmOccurrence? CurrentItem => (DfuiAlarmOccurrence?)GetValue(CurrentItemProperty);
    public int UnacknowledgedCount => (int)GetValue(UnacknowledgedCountProperty);
    public int DisplayCount => (int)GetValue(DisplayCountProperty);
    public string MessageText => (string)GetValue(MessageTextProperty);
    public string StatusText => (string)GetValue(StatusTextProperty);
    public string PositionText => (string)GetValue(PositionTextProperty);
    public string SeverityText => (string)GetValue(SeverityTextProperty);
    public string StateText => (string)GetValue(StateTextProperty);
    public string AcknowledgeLabel => (string)GetValue(AcknowledgeLabelProperty);
    public string SilenceLabel => (string)GetValue(SilenceLabelProperty);
    public string PreviousLabel => (string)GetValue(PreviousLabelProperty);
    public string NextLabel => (string)GetValue(NextLabelProperty);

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
    protected override AutomationPeer OnCreateAutomationPeer() => new BannerPeer(this);
    private sealed class BannerPeer(IndustrialAlarmBanner owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialAlarmBanner);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.StatusText : base.GetNameCore();
        protected override string GetItemStatusCore() => owner.StatusText;
    }
}
