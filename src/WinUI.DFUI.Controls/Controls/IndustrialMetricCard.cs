using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>
/// Sharp industrial KPI/telemetry metric card with optional technical index code, unit label, and semantic accent bar.
/// </summary>
public class IndustrialMetricCard : Control
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty IndexTagProperty = DependencyProperty.Register(
        nameof(IndexTag), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata("—"));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty ValueAutomationIdProperty = DependencyProperty.Register(
        nameof(ValueAutomationId), typeof(string), typeof(IndustrialMetricCard), new PropertyMetadata(""));

    public static readonly DependencyProperty ShowAccentProperty = DependencyProperty.Register(
        nameof(ShowAccent), typeof(bool), typeof(IndustrialMetricCard), new PropertyMetadata(false));

    public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
        nameof(Status), typeof(IndustrialStatus), typeof(IndustrialMetricCard), new PropertyMetadata(IndustrialStatus.Neutral, OnStatusChanged));

    public IndustrialMetricCard() => DefaultStyleKey = typeof(IndustrialMetricCard);

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string IndexTag { get => (string)GetValue(IndexTagProperty); set => SetValue(IndexTagProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public string ValueAutomationId { get => (string)GetValue(ValueAutomationIdProperty); set => SetValue(ValueAutomationIdProperty, value); }
    public bool ShowAccent { get => (bool)GetValue(ShowAccentProperty); set => SetValue(ShowAccentProperty, value); }
    public IndustrialStatus Status { get => (IndustrialStatus)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStatusState();
    }

    private static void OnStatusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) =>
        ((IndustrialMetricCard)sender).UpdateStatusState();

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
