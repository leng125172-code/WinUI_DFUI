using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

public enum IndustrialStatus { Neutral, Ready, Attention, Fault }

public class IndustrialStatusBadge : Control
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label), typeof(string), typeof(IndustrialStatusBadge), new PropertyMetadata("", OnLabelChanged));

    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(IndustrialStatus), typeof(IndustrialStatusBadge),
        new PropertyMetadata(IndustrialStatus.Neutral, OnStatusChanged));

    public IndustrialStatusBadge() => DefaultStyleKey = typeof(IndustrialStatusBadge);

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public IndustrialStatus Status
    {
        get => (IndustrialStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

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
        protected override string GetClassNameCore() => nameof(IndustrialStatusBadge);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(badge))
            ? badge.Label
            : base.GetNameCore();
    }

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
