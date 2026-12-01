using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>Native single-selection tree and application-owned detail content with responsive layout.</summary>
public class IndustrialTreeDetails : Control
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(nameof(Detail), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty DetailTemplateProperty = DependencyProperty.Register(nameof(DetailTemplate), typeof(DataTemplate), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialTreeDetails), new PropertyMetadata(IndustrialViewState.Content));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialTreeDetails), new PropertyMetadata(""));
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialTreeDetails), new PropertyMetadata(null));
    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(IndustrialTreeDetails), new PropertyMetadata(false));
    private TreeView? _tree;
    private IndustrialStateView? _state;
    private bool _attached;
    public IndustrialTreeDetails()
    {
        DefaultStyleKey = typeof(IndustrialTreeDetails);
        Loaded += (_, _) => { _attached = true; Attach(); UpdateLayoutState(); };
        Unloaded += (_, _) => { _attached = false; Detach(_tree); };
        SizeChanged += (_, _) => UpdateLayoutState();
    }
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public object? Detail { get => GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    public DataTemplate? DetailTemplate { get => (DataTemplate?)GetValue(DetailTemplateProperty); set => SetValue(DetailTemplateProperty, value); }
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public IndustrialViewState State { get => (IndustrialViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    public bool IsCompact => (bool)GetValue(IsCompactProperty);
    /// <summary>Forwards the native expansion request on the UI thread; the consumer owns loading.</summary>
    public event EventHandler<TreeViewExpandingEventArgs>? NodeExpanding;
    /// <summary>Forwards native collapse on the UI thread; the consumer chooses cancellation policy.</summary>
    public event EventHandler<TreeViewCollapsedEventArgs>? NodeCollapsed;
    protected override void OnApplyTemplate()
    {
        var previous = _tree; var state = _state; Detach(previous);
        base.OnApplyTemplate();
        _tree = GetTemplateChild("PART_Tree") as TreeView;
        _state = GetTemplateChild("PART_State") as IndustrialStateView;
        if (previous is not null && !ReferenceEquals(previous, _tree))
        {
            previous.ClearValue(TreeView.SelectedItemProperty);
            previous.ClearValue(TreeView.ItemsSourceProperty);
            previous.ClearValue(TreeView.ItemTemplateProperty);
            previous.IsEnabled = false;
        }
        if (state is not null && !ReferenceEquals(state, _state)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        Attach(); UpdateLayoutState();
    }
    private void Attach()
    {
        Detach(_tree);
        if (_tree is null || !_attached) return;
        _tree.Expanding += OnExpanding; _tree.Collapsed += OnCollapsed;
    }
    private void Detach(TreeView? tree)
    { if (tree is not null) { tree.Expanding -= OnExpanding; tree.Collapsed -= OnCollapsed; } }
    private void OnExpanding(TreeView sender, TreeViewExpandingEventArgs args)
    { if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) NodeExpanding?.Invoke(this, args); }
    private void OnCollapsed(TreeView sender, TreeViewCollapsedEventArgs args)
    { if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) NodeCollapsed?.Invoke(this, args); }
    private void UpdateLayoutState()
    {
        bool compact = ActualWidth > 0 && ActualWidth < 640;
        SetValue(IsCompactProperty, compact);
        VisualStateManager.GoToState(this, compact ? "LayoutCompact" : "LayoutWide", false);
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new TreeDetailsPeer(this);
    private sealed class TreeDetailsPeer(IndustrialTreeDetails owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialTreeDetails);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("TreeDetailsName") : base.GetNameCore();
    }
}
