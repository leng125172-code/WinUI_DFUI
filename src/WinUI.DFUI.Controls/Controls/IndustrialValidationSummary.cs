using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Native invokable list of application-owned validation messages. The consumer resolves the affected editor.</summary>
public class IndustrialValidationSummary : Control
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(string), typeof(IndustrialValidationSummary), new PropertyMetadata("", OnTitleChanged));
    public static readonly DependencyProperty EffectiveTitleProperty = DependencyProperty.Register(nameof(EffectiveTitle), typeof(string), typeof(IndustrialValidationSummary), new PropertyMetadata(""));
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialValidationSummary), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialValidationSummary), new PropertyMetadata(null));
    private ListView? _list;
    private bool _attached;
    public IndustrialValidationSummary()
    {
        DefaultStyleKey = typeof(IndustrialValidationSummary); UpdateTitle();
        Loaded += (_, _) => { _attached = true; Attach(); UpdateTitle(); };
        Unloaded += (_, _) => { _attached = false; Detach(_list); };
    }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string EffectiveTitle => (string)GetValue(EffectiveTitleProperty);
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>Raised on the UI thread while loaded/enabled; the original source item identifies the application field.</summary>
    public event EventHandler<object>? ErrorInvoked;
    protected override void OnApplyTemplate()
    {
        var previous = _list; Detach(previous); base.OnApplyTemplate(); _list = GetTemplateChild("PART_Errors") as ListView;
        if (previous is not null && !ReferenceEquals(previous, _list))
        { previous.ClearValue(ListView.ItemsSourceProperty); previous.ClearValue(ListView.ItemTemplateProperty); previous.IsEnabled = false; }
        Attach(); UpdateTitle();
    }
    private void Attach() { Detach(_list); if (_attached && _list is not null) _list.ItemClick += OnClick; }
    private void Detach(ListView? list) { if (list is not null) list.ItemClick -= OnClick; }
    private void OnClick(object sender, ItemClickEventArgs args) { if (_attached && IsLoaded && IsEnabled && args.ClickedItem is { } item) ErrorInvoked?.Invoke(this, item); }
    private static void OnTitleChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((IndustrialValidationSummary)owner).UpdateTitle();
    private void UpdateTitle()
    {
        string previous = EffectiveTitle; string next = string.IsNullOrWhiteSpace(Title) ? ControlsText.Get("ValidationSummaryTitle") : Title;
        SetValue(EffectiveTitleProperty, next);
        if (previous != next && FrameworkElementAutomationPeer.FromElement(this) is { } peer)
        {
            if (string.IsNullOrEmpty(AutomationProperties.GetName(this))) peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, previous, next);
            if (IsLoaded && AutomationProperties.GetLiveSetting(this) != AutomationLiveSetting.Off) peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new SummaryPeer(this);
    private sealed class SummaryPeer(IndustrialValidationSummary owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialValidationSummary);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? owner.EffectiveTitle : base.GetNameCore();
    }
}
