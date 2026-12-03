using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace WinUI.DFUI.Controls;

/// <summary>A templated, single-selection native list with consumer-owned data and loading state. Give it a finite viewport.</summary>
public class IndustrialDataList : Control
{
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialDataList), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedItemProperty = DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(nameof(State), typeof(IndustrialViewState), typeof(IndustrialDataList), new PropertyMetadata(IndustrialViewState.Empty));
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(nameof(Description), typeof(string), typeof(IndustrialDataList), new PropertyMetadata(""));
    public static readonly DependencyProperty RetryCommandProperty = DependencyProperty.Register(nameof(RetryCommand), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(nameof(Footer), typeof(object), typeof(IndustrialDataList), new PropertyMetadata(null));
    private ListViewBase? _list;
    private IndustrialStateView? _stateView;
    private bool _attached;
    public IndustrialDataList()
    {
        DefaultStyleKey = typeof(IndustrialDataList);
        Loaded += (_, _) => { _attached = true; Attach(); };
        Unloaded += (_, _) => { _attached = false; if (_list is not null) _list.ItemClick -= OnItemClick; };
    }
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public IndustrialViewState State { get => (IndustrialViewState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public string Description { get => (string)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }
    public ICommand? RetryCommand { get => (ICommand?)GetValue(RetryCommandProperty); set => SetValue(RetryCommandProperty, value); }
    public object? Header { get => GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
    public object? Footer { get => GetValue(FooterProperty); set => SetValue(FooterProperty, value); }
    /// <summary>Raised on the owning UI thread when a native row is activated in content state.</summary>
    public event EventHandler<object>? ItemInvoked;
    protected override void OnApplyTemplate()
    {
        var previous = _list; var state = _stateView;
        if (previous is not null) previous.ItemClick -= OnItemClick;
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListViewBase;
        _stateView = GetTemplateChild("PART_State") as IndustrialStateView;
        if (previous is not null && !ReferenceEquals(previous, _list))
        {
            // Remove the two-way selection link before clearing the source.
            previous.ClearValue(ListView.SelectedItemProperty);
            previous.ClearValue(ListView.ItemsSourceProperty);
            previous.ClearValue(ListView.ItemTemplateProperty);
            previous.IsEnabled = false;
        }
        if (state is not null && !ReferenceEquals(state, _stateView)) state.ClearValue(IndustrialStateView.RetryCommandProperty);
        Attach();
    }
    private void Attach()
    {
        if (_list is null) return;
        _list.ItemClick -= OnItemClick;
        if (_attached) _list.ItemClick += OnItemClick;
    }
    private void OnItemClick(object sender, ItemClickEventArgs args)
    {
        if (_attached && IsLoaded && IsEnabled && State == IndustrialViewState.Content) ItemInvoked?.Invoke(this, args.ClickedItem);
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new DataListPeer(this);
    private sealed class DataListPeer(IndustrialDataList owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(IndustrialDataList);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(owner)) ? ControlsText.Get("DataListName") : base.GetNameCore();
    }
}
