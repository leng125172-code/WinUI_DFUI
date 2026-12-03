using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Shared page gutters and header/toolbar/body/footer slots. The body keeps its finite viewport;
/// callers supply a ScrollViewer only for document-style content.</summary>
public class IndustrialPageLayout : ContentControl
{
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    public static readonly DependencyProperty ToolbarProperty = DependencyProperty.Register(nameof(Toolbar), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialPageLayout), new PropertyMetadata(null, OnSlotsChanged));
    public static readonly DependencyProperty HeaderVisibilityProperty = DependencyProperty.Register(nameof(HeaderVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    public static readonly DependencyProperty ToolbarVisibilityProperty = DependencyProperty.Register(nameof(ToolbarVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    public static readonly DependencyProperty FooterVisibilityProperty = DependencyProperty.Register(nameof(FooterVisibility), typeof(Visibility), typeof(IndustrialPageLayout), new PropertyMetadata(Visibility.Collapsed));
    public static readonly DependencyProperty SectionSpacingProperty = DependencyProperty.Register(nameof(SectionSpacing), typeof(double), typeof(IndustrialPageLayout), new PropertyMetadata(16d));
    public static readonly DependencyProperty CompactPaddingProperty = DependencyProperty.Register(nameof(CompactPadding), typeof(Thickness), typeof(IndustrialPageLayout), new PropertyMetadata(default(Thickness), OnMetricsChanged));
    public static readonly DependencyProperty CompactBreakpointProperty = DependencyProperty.Register(nameof(CompactBreakpoint), typeof(double), typeof(IndustrialPageLayout), new PropertyMetadata(850d, OnMetricsChanged));
    public static readonly DependencyProperty EffectivePaddingProperty = DependencyProperty.Register(nameof(EffectivePadding), typeof(Thickness), typeof(IndustrialPageLayout), new PropertyMetadata(default(Thickness)));

    public IndustrialPageLayout()
    {
        DefaultStyleKey = typeof(IndustrialPageLayout);
        SizeChanged += (_, _) => UpdateMetrics();
        Loaded += (_, _) => UpdateMetrics();
        RegisterPropertyChangedCallback(PaddingProperty, (_, _) => UpdateMetrics());
    }

    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public object? Toolbar { get => GetValue(ToolbarProperty); set => SetValue(ToolbarProperty, value); }
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    public Visibility HeaderVisibility => (Visibility)GetValue(HeaderVisibilityProperty);
    public Visibility ToolbarVisibility => (Visibility)GetValue(ToolbarVisibilityProperty);
    public Visibility FooterVisibility => (Visibility)GetValue(FooterVisibilityProperty);
    public double SectionSpacing
    {
        get => (double)GetValue(SectionSpacingProperty);
        set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(SectionSpacingProperty, value); }
    }
    public Thickness CompactPadding { get => (Thickness)GetValue(CompactPaddingProperty); set => SetValue(CompactPaddingProperty, value); }
    public double CompactBreakpoint
    {
        get => (double)GetValue(CompactBreakpointProperty);
        set { if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); SetValue(CompactBreakpointProperty, value); }
    }
    /// <summary>Resolved gutter for the current available page width, exposed for replacement templates.</summary>
    public Thickness EffectivePadding => (Thickness)GetValue(EffectivePaddingProperty);

    protected override void OnApplyTemplate() { base.OnApplyTemplate(); UpdateMetrics(); }
    private static void OnMetricsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialPageLayout)owner).UpdateMetrics();
    private static void OnSlotsChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        var page = (IndustrialPageLayout)owner;
        page.SetValue(HeaderVisibilityProperty, page.Header is null ? Visibility.Collapsed : Visibility.Visible);
        page.SetValue(ToolbarVisibilityProperty, page.Toolbar is null ? Visibility.Collapsed : Visibility.Visible);
        page.SetValue(FooterVisibilityProperty, page.Footer is null ? Visibility.Collapsed : Visibility.Visible);
    }
    private void UpdateMetrics()
    {
        bool compact = ActualWidth > 0 && ActualWidth < CompactBreakpoint;
        var padding = compact ? CompactPadding : Padding;
        if (!EffectivePadding.Equals(padding)) SetValue(EffectivePaddingProperty, padding);
        VisualStateManager.GoToState(this, compact ? "Compact" : "Wide", false);
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new PageLayoutPeer(this);
    private sealed class PageLayoutPeer(IndustrialPageLayout owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialPageLayout);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner))
            ? ControlsText.Get("PageLayoutName") : base.GetNameCore();
    }
}
