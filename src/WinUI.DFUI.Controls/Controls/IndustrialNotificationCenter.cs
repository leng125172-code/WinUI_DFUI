using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Localization;
using Windows.Foundation;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace WinUI.DFUI.Controls;

/// <summary>Finds the notification registration attached to a managed window's original root.</summary>
public static class DfuiNotifications
{
    internal static readonly DependencyProperty ContextProperty = DependencyProperty.RegisterAttached(
        "Context", typeof(object), typeof(DfuiNotifications), new PropertyMetadata(null));

    public static IDfuiNotificationWindow? FindWindowContext(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current.GetValue(ContextProperty) is IDfuiNotificationWindow context) return context;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
}

internal sealed class NotificationWindowContribution(IDfuiNotificationService notifications) : IDfuiWindowContribution
{
    private readonly Dictionary<Window, (IDfuiNotificationWindow Context, TypedEventHandler<object, WindowActivatedEventArgs> Activated)> _windows = [];
    public void Attach(Window window, FrameworkElement root)
    {
        var dispatcher = new DfuiDispatcher();
        dispatcher.Attach(window.DispatcherQueue);
        var context = notifications.AttachWindow(Guid.NewGuid().ToString("N"), dispatcher);
        TypedEventHandler<object, WindowActivatedEventArgs> activated = (_, args) => context.SetActive(args.WindowActivationState != WindowActivationState.Deactivated);
        window.Activated += activated;
        _windows.Add(window, (context, activated));
        root.SetValue(DfuiNotifications.ContextProperty, context);
    }
    public void Detach(Window window, FrameworkElement root)
    {
        if (!_windows.Remove(window, out var registration)) return;
        window.Activated -= registration.Activated;
        root.ClearValue(DfuiNotifications.ContextProperty);
        registration.Context.Dispose();
    }
}

public class IndustrialNotificationCenter : Control
{
    public static readonly DependencyProperty WindowContextProperty = DependencyProperty.Register(nameof(WindowContext),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null, OnContextChanged));
    public static readonly DependencyProperty IncludeHistoryProperty = DependencyProperty.Register(nameof(IncludeHistory),
        typeof(bool), typeof(IndustrialNotificationCenter), new PropertyMetadata(true, OnContextChanged));
    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(nameof(ItemsSource),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null, OnContextChanged));
    public static readonly DependencyProperty PresentedItemsProperty = DependencyProperty.Register(nameof(PresentedItems),
        typeof(object), typeof(IndustrialNotificationCenter), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate),
        typeof(DataTemplate), typeof(IndustrialNotificationCenter), new PropertyMetadata(null));
    private readonly ObservableCollection<DfuiNotificationSnapshot> _items = [];
    private IDfuiNotificationWindow? _scope;
    private ListView? _list;
    private readonly LocalizedControlDefault _listName = new(AutomationProperties.NameProperty);
    internal IDfuiNotificationWindow? ActiveContext => _scope ?? WindowContext ?? DfuiNotifications.FindWindowContext(this);

    public IndustrialNotificationCenter()
    {
        DefaultStyleKey = typeof(IndustrialNotificationCenter);
        SetValue(PresentedItemsProperty, _items);
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }
    public IDfuiNotificationWindow? WindowContext { get => (IDfuiNotificationWindow?)GetValue(WindowContextProperty); set => SetValue(WindowContextProperty, value); }
    public bool IncludeHistory { get => (bool)GetValue(IncludeHistoryProperty); set => SetValue(IncludeHistoryProperty, value); }
    public object? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? PresentedItems => GetValue(PresentedItemsProperty);
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListView;
        UpdateListName();
    }
    private void UpdateListName()
    {
        if (_list is not null) _listName.Apply(_list, string.IsNullOrEmpty(AutomationProperties.GetName(this))
            ? ControlsText.Get("NotificationCenterName") : AutomationProperties.GetName(this));
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new NotificationCenterPeer(this);
    private sealed class NotificationCenterPeer(IndustrialNotificationCenter center) : FrameworkElementAutomationPeer(center)
    {
        protected override string GetClassNameCore() => nameof(IndustrialNotificationCenter);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(center)) ? ControlsText.Get("NotificationCenterName") : base.GetNameCore();
    }
    private static void OnContextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var center = (IndustrialNotificationCenter)sender;
        if (center.IsLoaded) center.Attach();
        else center.SetValue(PresentedItemsProperty, center.ItemsSource ?? center._items);
    }
    private void Attach()
    {
        Detach();
        UpdateListName();
        if (ItemsSource is not null) return;
        _scope = WindowContext ?? DfuiNotifications.FindWindowContext(this);
        if (_scope is null) return;
        _scope.Changed += OnChanged;
        Refresh();
    }
    private void Detach()
    {
        if (_scope is not null) _scope.Changed -= OnChanged;
        _scope = null;
        _items.Clear();
        SetValue(PresentedItemsProperty, ItemsSource ?? _items);
    }
    private void OnChanged(object? sender, EventArgs args) => Refresh();
    private void Refresh()
    {
        UpdateListName();
        if (_scope is null) return;
        var snapshots = _scope.GetSnapshots().Where(item => IncludeHistory || item.IsOpen).ToArray();
        var ids = snapshots.Select(item => item.Id).ToHashSet();
        for (int index = _items.Count - 1; index >= 0; index--)
            if (!ids.Contains(_items[index].Id)) _items.RemoveAt(index);
        foreach (var snapshot in snapshots)
        {
            int index = -1;
            for (int i = 0; i < _items.Count; i++) if (_items[i].Id == snapshot.Id) { index = i; break; }
            if (index < 0) _items.Insert(0, snapshot);
            else if (_items[index].Revision != snapshot.Revision) _items[index] = snapshot;
        }
    }
}

public class IndustrialNotificationCard : Control
{
    public static readonly DependencyProperty NotificationProperty = DependencyProperty.Register(nameof(Notification),
        typeof(DfuiNotificationSnapshot), typeof(IndustrialNotificationCard), new PropertyMetadata(null, OnNotificationChanged));
    public static readonly DependencyProperty WindowContextProperty = DependencyProperty.Register(nameof(WindowContext),
        typeof(object), typeof(IndustrialNotificationCard), new PropertyMetadata(null));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText),
        typeof(string), typeof(IndustrialNotificationCard), new PropertyMetadata(""));
    private Button? _action, _dismiss;
    private InfoBar? _info;
    private readonly LocalizedControlDefault _dismissName = new(AutomationProperties.NameProperty);
    private readonly LocalizedControlDefault _dismissTip = new(ToolTipService.ToolTipProperty);
    public IndustrialNotificationCard()
    {
        DefaultStyleKey = typeof(IndustrialNotificationCard);
        Loaded += (_, _) => UpdateSeverity();
    }
    public DfuiNotificationSnapshot? Notification { get => (DfuiNotificationSnapshot?)GetValue(NotificationProperty); set => SetValue(NotificationProperty, value); }
    public IDfuiNotificationWindow? WindowContext { get => (IDfuiNotificationWindow?)GetValue(WindowContextProperty); set => SetValue(WindowContextProperty, value); }
    public string StatusText => (string)GetValue(StatusTextProperty);
    protected override void OnApplyTemplate()
    {
        if (_action is not null) _action.Click -= OnAction;
        if (_dismiss is not null) _dismiss.Click -= OnDismiss;
        base.OnApplyTemplate();
        _action = GetTemplateChild("PART_Action") as Button;
        _dismiss = GetTemplateChild("PART_Dismiss") as Button;
        _info = GetTemplateChild("PART_InfoBar") as InfoBar;
        if (_action is not null) _action.Click += OnAction;
        if (_dismiss is not null) _dismiss.Click += OnDismiss;
        UpdateSeverity();
    }
    private static void OnNotificationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((IndustrialNotificationCard)sender).UpdateSeverity();
    private void UpdateSeverity()
    {
        if (_dismiss is not null)
        {
            string label = ControlsText.Get("NotificationDismiss");
            _dismissName.Apply(_dismiss, label); _dismissTip.Apply(_dismiss, label);
        }
        SetValue(StatusTextProperty, Notification is { } snapshot ? ControlsText.Get("Notification" + snapshot.State) : "");
        if (_info is not null) _info.Severity = Notification?.Severity switch
        {
            DfuiNotificationSeverity.Success => InfoBarSeverity.Success,
            DfuiNotificationSeverity.Warning => InfoBarSeverity.Warning,
            DfuiNotificationSeverity.Error => InfoBarSeverity.Error,
            _ => InfoBarSeverity.Informational
        };
    }
    private IDfuiNotificationWindow? ResolveContext()
    {
        if (WindowContext is not null) return WindowContext;
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is IndustrialNotificationCenter center) return center.ActiveContext;
            current = VisualTreeHelper.GetParent(current);
        }
        return DfuiNotifications.FindWindowContext(this);
    }
    private void OnDismiss(object sender, RoutedEventArgs args)
    { if (Notification is { } snapshot) ResolveContext()?.Dismiss(snapshot.Id); }
    private async void OnAction(object sender, RoutedEventArgs args)
    {
        if (Notification is { } snapshot && ResolveContext() is { } context)
            await context.InvokeActionAsync(snapshot.Id).ConfigureAwait(true);
    }
}
