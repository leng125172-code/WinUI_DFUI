using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace WinUI.DFUI.Controls;

public class IndustrialNavigationRailItem : Button
{
    public static readonly DependencyProperty RouteKeyProperty = DependencyProperty.Register(
        nameof(RouteKey), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(null));

    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(""));

    public static readonly DependencyProperty IconDataProperty = DependencyProperty.Register(
        nameof(IconData), typeof(Geometry), typeof(IndustrialNavigationRailItem),
        new PropertyMetadata(null, (sender, _) => ((IndustrialNavigationRailItem)sender).UpdateIconState()));

    public static readonly DependencyProperty LabelAutomationIdProperty = DependencyProperty.Register(
        nameof(LabelAutomationId), typeof(string), typeof(IndustrialNavigationRailItem), new PropertyMetadata(""));

    private bool _selected;
    private bool _expanded;

    public IndustrialNavigationRailItem() => DefaultStyleKey = typeof(IndustrialNavigationRailItem);

    public string? RouteKey { get => (string?)GetValue(RouteKeyProperty); set => SetValue(RouteKeyProperty, value); }
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    public Geometry? IconData { get => (Geometry?)GetValue(IconDataProperty); set => SetValue(IconDataProperty, value); }
    public string LabelAutomationId { get => (string)GetValue(LabelAutomationIdProperty); set => SetValue(LabelAutomationIdProperty, value); }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateIconState();
        UpdateStates();
    }

    internal void Update(bool selected, bool expanded)
    {
        _selected = selected;
        _expanded = expanded;
        UpdateStates();
    }

    private void UpdateIconState() =>
        VisualStateManager.GoToState(this, IconData is null ? "GlyphIcon" : "GeometryIcon", false);

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, _selected ? "Selected" : "Unselected", false);
        VisualStateManager.GoToState(this, _expanded ? "Expanded" : "Compact", false);
    }
}
