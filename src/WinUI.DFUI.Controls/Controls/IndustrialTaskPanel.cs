using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Tasks;
using WinUI.DFUI.Hosting;
using System.ComponentModel;

namespace WinUI.DFUI.Controls;

[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialTaskItem : INotifyPropertyChanged
{
    internal IndustrialTaskItem(DfuiTaskSnapshot snapshot) => Snapshot = snapshot;
    public DfuiTaskSnapshot Snapshot { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Update(DfuiTaskSnapshot snapshot)
    {
        if (Snapshot.Revision == snapshot.Revision) return;
        Snapshot = snapshot;
        PropertyChanged?.Invoke(this, new(nameof(Snapshot)));
    }
    public override string ToString() => Snapshot.ToString();
}

internal sealed class TaskPanelWindowContribution : IDfuiWindowContribution
{
    public void Attach(Window window, FrameworkElement root) { }
    public void Detach(Window window, FrameworkElement root) => DisposePanels(root);
    private static void DisposePanels(DependencyObject element)
    {
        if (element is IndustrialTaskPanel panel) panel.Dispose();
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
            DisposePanels(VisualTreeHelper.GetChild(element, index));
    }
}

/// <summary>Observes host-owned tasks. Unloading this control never cancels executions.</summary>
public class IndustrialTaskPanel : Control, IDisposable
{
    public static readonly DependencyProperty TaskServiceProperty = DependencyProperty.Register(nameof(TaskService), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null, OnSourceChanged));
    public static readonly DependencyProperty MessageBusProperty = DependencyProperty.Register(nameof(MessageBus), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null, OnSourceChanged));
    public static readonly DependencyProperty DefinitionIdProperty = DependencyProperty.Register(nameof(DefinitionId), typeof(string), typeof(IndustrialTaskPanel), new PropertyMetadata("", OnSourceChanged));
    public static readonly DependencyProperty MaximumItemsProperty = DependencyProperty.Register(nameof(MaximumItems), typeof(int), typeof(IndustrialTaskPanel), new PropertyMetadata(12, OnSourceChanged));
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(nameof(Items), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null));
    public static readonly DependencyProperty ItemTemplateProperty = DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(IndustrialTaskPanel), new PropertyMetadata(null));
    private readonly ObservableCollection<IndustrialTaskItem> _items = [];
    private IDfuiMessageScope? _scope;
    private DispatcherQueueTimer? _timer;
    private readonly DispatcherQueue _dispatcher;
    private readonly object _refreshGate = new();
    private int _generation, _pending;
    private bool _disposed;
    private ListView? _list;
    private readonly LocalizedControlDefault _listName = new(AutomationProperties.NameProperty);

    public IndustrialTaskPanel()
    {
        DefaultStyleKey = typeof(IndustrialTaskPanel);
        _dispatcher = DispatcherQueue;
        SetValue(ItemsProperty, _items);
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }
    public IDfuiTaskService? TaskService { get => (IDfuiTaskService?)GetValue(TaskServiceProperty); set => SetValue(TaskServiceProperty, value); }
    public IDfuiMessageBus? MessageBus { get => (IDfuiMessageBus?)GetValue(MessageBusProperty); set => SetValue(MessageBusProperty, value); }
    public string DefinitionId { get => (string)GetValue(DefinitionIdProperty); set => SetValue(DefinitionIdProperty, value); }
    public int MaximumItems { get => (int)GetValue(MaximumItemsProperty); set => SetValue(MaximumItemsProperty, value); }
    public object? Items => GetValue(ItemsProperty);
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>Raised on the owning UI thread when a native list row is activated.</summary>
    public event EventHandler<DfuiTaskSnapshot>? ExecutionInvoked;
    protected override void OnApplyTemplate()
    {
        if (_list is not null) _list.ItemClick -= OnItemClick;
        base.OnApplyTemplate();
        _list = GetTemplateChild("PART_List") as ListView;
        if (_list is not null) _list.ItemClick += OnItemClick;
        UpdateListName();
    }
    private void UpdateListName()
    {
        if (_list is not null) _listName.Apply(_list, string.IsNullOrEmpty(AutomationProperties.GetName(this))
            ? ControlsText.Get("TaskPanelName") : AutomationProperties.GetName(this));
    }
    private void OnItemClick(object sender, ItemClickEventArgs args)
    {
        if (!_disposed && args.ClickedItem is IndustrialTaskItem item)
            ExecutionInvoked?.Invoke(this, item.Snapshot);
    }
    protected override AutomationPeer OnCreateAutomationPeer() => new TaskPanelPeer(this);
    private sealed class TaskPanelPeer(IndustrialTaskPanel panel) : FrameworkElementAutomationPeer(panel)
    {
        protected override string GetClassNameCore() => nameof(IndustrialTaskPanel);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        protected override string GetNameCore() => string.IsNullOrEmpty(AutomationProperties.GetName(panel)) ? ControlsText.Get("TaskPanelName") : base.GetNameCore();
    }
    private static void OnSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    { if (sender is IndustrialTaskPanel { IsLoaded: true } panel) panel.Attach(); }

    private void Attach()
    {
        Detach();
        UpdateListName();
        if (_disposed || TaskService is null) return;
        int generation = _generation;
        if (MessageBus is { } messages)
        {
            _scope = messages.CreateScope();
            _scope.Subscribe<DfuiTaskEvent>(_ => RequestRefresh(generation));
        }
        _timer = _dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimer;
        _timer.Start();
        Refresh();
    }
    private void Detach()
    {
        lock (_refreshGate) { _generation++; _pending = 0; }
        _scope?.Dispose(); _scope = null;
        if (_timer is not null) { _timer.Stop(); _timer.Tick -= OnTimer; _timer = null; }
        _items.Clear();
    }
    public void Dispose()
    {
        if (!_dispatcher.HasThreadAccess) throw new InvalidOperationException("Dispose task panels on their owning UI thread.");
        _disposed = true;
        Detach();
    }
    private void OnTimer(DispatcherQueueTimer sender, object args)
    { if (IsLoaded && ReferenceEquals(sender, _timer)) Refresh(); }
    private void RequestRefresh(int generation)
    {
        lock (_refreshGate)
        { if (generation != _generation || _pending != 0) return; _pending = 1; }
        if (!_dispatcher.TryEnqueue(() =>
        {
            lock (_refreshGate) { if (generation != _generation) return; _pending = 0; }
            if (IsLoaded) Refresh();
        })) lock (_refreshGate) { if (generation == _generation) _pending = 0; }
    }
    private void Refresh()
    {
        UpdateListName();
        if (TaskService is null) { _items.Clear(); return; }
        var snapshots = TaskService.GetSnapshots()
            .Where(item => string.IsNullOrEmpty(DefinitionId) || item.DefinitionId == DefinitionId)
            .OrderByDescending(item => item.QueuedAt).Take(Math.Clamp(MaximumItems, 1, 1000)).ToArray();
        for (int i = 0; i < snapshots.Length; i++)
        {
            var snapshot = snapshots[i];
            if (i < _items.Count && _items[i].Snapshot.ExecutionId == snapshot.ExecutionId)
                _items[i].Update(snapshot);
            else
            {
                int found = -1;
                for (int j = i + 1; j < _items.Count; j++) if (_items[j].Snapshot.ExecutionId == snapshot.ExecutionId) { found = j; break; }
                if (found >= 0) { _items.Move(found, i); _items[i].Update(snapshot); }
                else _items.Insert(i, new IndustrialTaskItem(snapshot));
            }
        }
        while (_items.Count > snapshots.Length) _items.RemoveAt(_items.Count - 1);
    }
}

public class IndustrialTaskCard : Control
{
    public static readonly DependencyProperty SnapshotProperty = DependencyProperty.Register(nameof(Snapshot), typeof(object), typeof(IndustrialTaskCard), new PropertyMetadata(null, OnSnapshotChanged));
    public static readonly DependencyProperty TaskServiceProperty = DependencyProperty.Register(nameof(TaskService), typeof(object), typeof(IndustrialTaskCard), new PropertyMetadata(null));
    public static readonly DependencyProperty StatusTextProperty = DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    public static readonly DependencyProperty CanCancelProperty = DependencyProperty.Register(nameof(CanCancel), typeof(bool), typeof(IndustrialTaskCard), new PropertyMetadata(false));
    public static readonly DependencyProperty CanRetryProperty = DependencyProperty.Register(nameof(CanRetry), typeof(bool), typeof(IndustrialTaskCard), new PropertyMetadata(false));
    public static readonly DependencyProperty OperationMessageProperty = DependencyProperty.Register(nameof(OperationMessage), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    public static readonly DependencyProperty RetrySourceTextProperty = DependencyProperty.Register(nameof(RetrySourceText), typeof(string), typeof(IndustrialTaskCard), new PropertyMetadata(""));
    private Button? _cancel, _retry;
    private readonly LocalizedControlDefault _cancelText = new(ContentControl.ContentProperty);
    private readonly LocalizedControlDefault _retryText = new(ContentControl.ContentProperty);
    /// <summary>Raised after an accepted retry, on the owning UI thread. The original card remains bound to its original execution.</summary>
    public event EventHandler<DfuiTaskHandle>? ExecutionRetried;

    public IndustrialTaskCard()
    {
        DefaultStyleKey = typeof(IndustrialTaskCard);
        Loaded += (_, _) => UpdateText();
    }
    public DfuiTaskSnapshot? Snapshot { get => (DfuiTaskSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public IDfuiTaskService? TaskService { get => (IDfuiTaskService?)GetValue(TaskServiceProperty); set => SetValue(TaskServiceProperty, value); }
    public string StatusText => (string)GetValue(StatusTextProperty);
    public bool CanCancel => (bool)GetValue(CanCancelProperty);
    public bool CanRetry => (bool)GetValue(CanRetryProperty);
    public string OperationMessage => (string)GetValue(OperationMessageProperty);
    public string RetrySourceText => (string)GetValue(RetrySourceTextProperty);
    private static void OnSnapshotChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var card = (IndustrialTaskCard)sender;
        var snapshot = card.Snapshot;
        if ((args.OldValue as DfuiTaskSnapshot)?.ExecutionId != snapshot?.ExecutionId)
            card.SetValue(OperationMessageProperty, "");
        card.UpdateText();
        card.SetValue(CanCancelProperty, snapshot is { CancellationRequested: false, State: DfuiTaskState.Queued or DfuiTaskState.Running });
        card.SetValue(CanRetryProperty, snapshot is { State: DfuiTaskState.Failed or DfuiTaskState.Canceled });
    }
    private void UpdateText()
    {
        var snapshot = Snapshot;
        SetValue(StatusTextProperty, snapshot is null ? "" : ControlsText.Get(
            snapshot is { CancellationRequested: true, State: DfuiTaskState.Running } ? "TaskCanceling" : "Task" + snapshot.State));
        SetValue(RetrySourceTextProperty, snapshot?.RetryOfExecutionId is { } retryOf ? ControlsText.Get("TaskRetrySource") + " " + retryOf : "");
        if (!string.IsNullOrEmpty(OperationMessage)) SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable"));
        if (_cancel is not null) _cancelText.Apply(_cancel, ControlsText.Get("TaskCancel"));
        if (_retry is not null) _retryText.Apply(_retry, ControlsText.Get("TaskRetry"));
    }
    protected override void OnApplyTemplate()
    {
        if (_cancel is not null) _cancel.Click -= OnCancel;
        if (_retry is not null) _retry.Click -= OnRetry;
        base.OnApplyTemplate();
        _cancel = GetTemplateChild("PART_Cancel") as Button;
        _retry = GetTemplateChild("PART_Retry") as Button;
        if (_cancel is not null) _cancel.Click += OnCancel;
        if (_retry is not null) _retry.Click += OnRetry;
        UpdateText();
    }
    private IDfuiTaskService? ResolveService()
    {
        if (TaskService is not null) return TaskService;
        DependencyObject? current = this;
        while (current is not null)
        {
            if (current is IndustrialTaskPanel panel) return panel.TaskService;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }
    private void OnCancel(object sender, RoutedEventArgs args) => Perform(service => service.Cancel(Snapshot!.ExecutionId));
    private void OnRetry(object sender, RoutedEventArgs args)
    {
        DfuiTaskHandle? retry = null;
        Perform(service => { retry = service.Retry(Snapshot!.ExecutionId); return true; });
        if (retry is not null) ExecutionRetried?.Invoke(this, retry);
    }
    private void Perform(Func<IDfuiTaskService, bool> operation)
    {
        SetValue(OperationMessageProperty, "");
        try
        {
            if (Snapshot is null || ResolveService() is not { } service || !operation(service))
                SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable"));
        }
        catch (Exception error) when (error is InvalidOperationException or KeyNotFoundException)
        { SetValue(OperationMessageProperty, ControlsText.Get("TaskOperationUnavailable")); }
    }
}
