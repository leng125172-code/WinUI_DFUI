using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>A templated read-only step. Position is one-based; zero means no ordinal metadata.</summary>
public class IndustrialStepItem : Control
{
    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(nameof(Step), typeof(IndustrialProcessStep), typeof(IndustrialStepItem), new PropertyMetadata(null, Changed));
    public static readonly DependencyProperty PositionProperty = DependencyProperty.Register(nameof(Position), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(0, Changed));
    public static readonly DependencyProperty StepCountProperty = DependencyProperty.Register(nameof(StepCount), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(0, Changed));
    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(IndustrialStepItem), new PropertyMetadata(Orientation.Horizontal, Changed));
    public static readonly DependencyProperty IdTextProperty = DependencyProperty.Register(nameof(IdText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty PositionTextProperty = DependencyProperty.Register(nameof(PositionText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty LabelTextProperty = DependencyProperty.Register(nameof(LabelText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty DescriptionTextProperty = DependencyProperty.Register(nameof(DescriptionText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty StateTextProperty = DependencyProperty.Register(nameof(StateText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty SymbolTextProperty = DependencyProperty.Register(nameof(SymbolText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty AccessibleTextProperty = DependencyProperty.Register(nameof(AccessibleText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(nameof(Status), typeof(IndustrialStatus), typeof(IndustrialStepItem), new PropertyMetadata(IndustrialStatus.Neutral));
    public static readonly DependencyProperty ConnectorTextProperty = DependencyProperty.Register(nameof(ConnectorText), typeof(string), typeof(IndustrialStepItem), new PropertyMetadata(""));
    public static readonly DependencyProperty CardColumnSpanProperty = DependencyProperty.Register(nameof(CardColumnSpan), typeof(int), typeof(IndustrialStepItem), new PropertyMetadata(2));
    public static readonly DependencyProperty ConnectorVisibilityProperty = DependencyProperty.Register(nameof(ConnectorVisibility), typeof(Visibility), typeof(IndustrialStepItem), new PropertyMetadata(Visibility.Collapsed));
    private bool _refreshing, _again; private int _generation, _queued;
    public IndustrialStepItem()
    {
        DefaultStyleKey = typeof(IndustrialStepItem);
        Loaded += (_, _) => Refresh(); Unloaded += (_, _) => { _generation++; _queued = 0; };
        IsEnabledChanged += (_, _) => Refresh(); RegisterPropertyChangedCallback(FlowDirectionProperty, (_, _) => Refresh()); Refresh();
    }
    public IndustrialProcessStep? Step { get => (IndustrialProcessStep?)GetValue(StepProperty); set => SetValue(StepProperty, value); }
    public int Position { get => (int)GetValue(PositionProperty); set { ArgumentOutOfRangeException.ThrowIfNegative(value); SetValue(PositionProperty, value); } }
    public int StepCount { get => (int)GetValue(StepCountProperty); set { ArgumentOutOfRangeException.ThrowIfNegative(value); SetValue(StepCountProperty, value); } }
    public Orientation Orientation { get => (Orientation)GetValue(OrientationProperty); set { if (value is not (Orientation.Horizontal or Orientation.Vertical)) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(OrientationProperty, value); } }
    public string IdText => (string)GetValue(IdTextProperty);
    public string PositionText => (string)GetValue(PositionTextProperty);
    public string LabelText => (string)GetValue(LabelTextProperty);
    public string DescriptionText => (string)GetValue(DescriptionTextProperty);
    public string StateText => (string)GetValue(StateTextProperty);
    public string SymbolText => (string)GetValue(SymbolTextProperty);
    public string AccessibleText => (string)GetValue(AccessibleTextProperty);
    public IndustrialStatus Status => (IndustrialStatus)GetValue(StatusProperty);
    public string ConnectorText => (string)GetValue(ConnectorTextProperty);
    public int CardColumnSpan => (int)GetValue(CardColumnSpanProperty);
    public Visibility ConnectorVisibility => (Visibility)GetValue(ConnectorVisibilityProperty);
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
    protected override AutomationPeer OnCreateAutomationPeer() => new StepPeer(this);
    private sealed class StepPeer(IndustrialStepItem owner) : FrameworkElementAutomationPeer(owner)
    {
        private string _name = owner.AccessibleText, _status = owner.StateText;
        protected override string GetClassNameCore() => nameof(IndustrialStepItem);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.AccessibleText : base.GetNameCore();
        protected override string GetItemStatusCore() => owner.StateText;
        protected override string GetHelpTextCore() => owner.AccessibleText;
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
