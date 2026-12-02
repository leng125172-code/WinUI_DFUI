#if SMOKE_CONTROLS
using System.Collections;
using Windows.UI.ViewManagement;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Tasks;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    private void LaunchCapabilities(string report)
    {
        _lifecycle.InitializeResources(this);
        var root = new StackPanel { Padding = new Thickness(20), Spacing = 8 };
        var status = new TextBlock { Text = "Running capability checks" };
        root.Children.Add(status);
        var window = new Window { Title = "DFUI Capability Package Smoke", Content = root };
        PrepareSystemAcceptance(window);
        _lifecycle.LaunchWindow(window, onWindowStarted: async (_, token) =>
        {
            try
            {
                await WaitForCondition(() => root.IsLoaded,token);
                var checks = await VerifyCapabilities(root, token);
                status.Text = "CAPABILITIES PASSED";
                WriteReport(report, new { Result = "PASS", Checks = checks, RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast });
            }
            catch (Exception error) { status.Text = "CAPABILITIES FAILED"; WriteReport(report, new { Result = "FAIL", Error = error.ToString() }); }
        });
    }

    private async Task<string[]> VerifyCapabilities(Panel root, CancellationToken token)
    {
        var checks = new List<string>();
        var notifications = _lifecycle.GetRequiredService<IDfuiNotificationService>();
        var scope = DfuiNotifications.FindWindowContext(root) ?? throw new Exception("Managed window notification scope missing.");
        var center = new IndustrialNotificationCenter { Height = 100 };
        root.Children.Add(center);
        await WaitForLoaded(center, center, token);
        var notice = notifications.Show(new() { Title = "Binding fixture", Duration = null }, scope.WindowId);
        await WaitForCondition(() => ((IEnumerable)center.PresentedItems!).Cast<object>().Any(), token);
        var defaultItemTemplate = center.ItemTemplate;
        center.ItemTemplate = (DataTemplate)XamlReader.Load("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><TextBlock Text="{Binding}" /></DataTemplate>
            """);
        var model = new CapabilityItems();
        center.SetBinding(IndustrialNotificationCenter.ItemsSourceProperty, new Binding { Source = model, Path = new PropertyPath(nameof(CapabilityItems.Items)) });
        var external = model.Items;
        center.IncludeHistory = !center.IncludeHistory;
        center.WindowContext = scope;
        Require(ReferenceEquals(center.ItemsSource, external) && ReferenceEquals(center.PresentedItems, external)
            && center.GetBindingExpression(IndustrialNotificationCenter.ItemsSourceProperty) is not null, "Notification center replaced an external binding.");
        model.Items = new ObservableCollection<string> { "second" };
        await WaitForCondition(() => ReferenceEquals(center.PresentedItems, model.Items), token);
        checks.Add("external notification source binding survives configuration changes");
        center.ClearValue(IndustrialNotificationCenter.ItemsSourceProperty);
        center.ItemTemplate = defaultItemTemplate;
        center.WindowContext = null;
        await WaitForCondition(() => ((IEnumerable)center.PresentedItems!).Cast<object>().Any(), token);
        for (int cycle = 0; cycle < 3; cycle++)
        {
            var isolated = new StackPanel();
            var unmanaged = new Window { Title = "DFUI Reparenting Fixture", Content = isolated };
            try
            {
                await MoveCapabilityElement(center, root, isolated, unmanaged, token);
                Require(!((IEnumerable)center.PresentedItems!).Cast<object>().Any(), "Reparented center retained another window's rows.");
                await MoveCapabilityElement(center, isolated, root, _lifecycle.WindowManager.PrimaryWindow!, token);
                await WaitForCondition(() => ((IEnumerable)center.PresentedItems!).Cast<object>().Any(), token,
                    () => $"Reparented center did not restore rows: scope={scope.WindowId}; snapshots={scope.GetSnapshots().Count}; discovered={DfuiNotifications.FindWindowContext(center)?.WindowId}; loaded={center.IsLoaded}.");
            }
            finally { unmanaged.Close(); }
        }
        checks.Add("notification center clears and restores its scope across three completed native unload/load cycles");

        int actionCalls = 0;
        var action = notifications.Show(new() { Title = "Action fixture", Duration = null, ActionLabel = "Run", Action = _ => { actionCalls++; return Task.CompletedTask; } }, scope.WindowId);
        var card = new IndustrialNotificationCard { Notification = scope.GetSnapshots().Single(item => item.Id == action.NotificationId), WindowContext = scope };
        root.Children.Add(card);
        await WaitForLoaded(card, card, token);
        card.ApplyTemplate();
        await WaitForCondition(() => Descendants(card).OfType<Button>().Any(item => item.Name == "PART_Action"), token);
        var oldButton = Descendants(card).OfType<Button>().Single(item => item.Name == "PART_Action");
        ((IInvokeProvider)new ButtonAutomationPeer(oldButton).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => actionCalls == 1, token);
        checks.Add("default native notification action invokes its scoped callback");
        var replacementNotice = notifications.Show(new() { Title = "Retemplate fixture", Duration = null, ActionLabel = "Run", Action = _ => { actionCalls++; return Task.CompletedTask; } }, scope.WindowId);
        card.Notification = scope.GetSnapshots().Single(item => item.Id == replacementNotice.NotificationId);
        card.Template = (ControlTemplate)XamlReader.Load("""
            <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><Button x:Name="PART_Action" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Content="Replacement action" /></ControlTemplate>
            """);
        card.ApplyTemplate();
        await WaitForCondition(() => Descendants(card).OfType<Button>().Any(item => item.Name == "PART_Action"), token);
        var oldClicked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler observeOldClick = (_, _) => oldClicked.TrySetResult();
        oldButton.Click += observeOldClick;
        try
        {
            ((IInvokeProvider)new ButtonAutomationPeer(oldButton).GetPattern(PatternInterface.Invoke)).Invoke();
            await oldClicked.Task.WaitAsync(token);
        }
        finally { oldButton.Click -= observeOldClick; }
        Require(actionCalls == 1, "Old notification template button remained subscribed.");
        Require(scope.GetSnapshots().Single(item => item.Id == replacementNotice.NotificationId).State == DfuiNotificationState.Visible,
            "Old template button started a notification action.");
        var newButton = Descendants(card).OfType<Button>().Single(item => item.Name == "PART_Action");
        ((IInvokeProvider)new ButtonAutomationPeer(newButton).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => actionCalls == 2, token);
        checks.Add("notification action retemplating detaches the old native button");
        root.Children.Remove(card);

        var tasks = _lifecycle.GetRequiredService<IDfuiTaskService>();
        var panel = new IndustrialTaskPanel { TaskService = tasks, MaximumItems = 2, Height = 180 };
        root.Children.Add(panel);
        await WaitForLoaded(panel, panel, token);
        var handle = tasks.Enqueue("capability.wait");
        await _lifecycle.GetRequiredService<CapabilityState>().Entered.Task.WaitAsync(token);
        await WaitForCondition(() => ((IEnumerable)panel.Items!).Cast<IndustrialTaskItem>().Any(item => item.Snapshot.ExecutionId == handle.ExecutionId), token);
        checks.Add("task panel reconciles snapshots without a message subscription");
        DfuiTaskSnapshot? invoked = null;
        int invokeCount = 0;
        panel.ExecutionInvoked += (_, snapshot) => { invoked = snapshot; invokeCount++; };
        await WaitForCondition(() => Descendants(panel).OfType<ListViewItem>().Any(), token);
        var taskRow = Descendants(panel).OfType<ListViewItem>().First();
        var rowPeer = FrameworkElementAutomationPeer.CreatePeerForElement(taskRow);
        Require(rowPeer.GetPattern(PatternInterface.Invoke) is IInvokeProvider, "Task row has no native invoke pattern.");
        ((IInvokeProvider)rowPeer.GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => invokeCount == 1, token);
        Require(invoked?.ExecutionId == handle.ExecutionId, "Task activation reported another execution.");
        checks.Add("native task row activation reports the authoritative execution identity");
        var detailTasks = new CapabilityCountingTasks(tasks);
        var detailMessages = new CapabilityMessages();
        var detail = new WinUI.DFUI.Demo.Pages.TaskDetailViewModel(detailTasks, detailMessages);
        var detailContext = new DfuiNavigationContext("detail", handle.ExecutionId, "tasks", Microsoft.UI.Xaml.Navigation.NavigationMode.New, null!);
        detail.Activate(detailContext);
        Require(detail.Snapshot?.ExecutionId == handle.ExecutionId && detailMessages.ActiveScopes == 1, "Detail failed to observe the requested execution.");
        detailTasks.MissingExecution = handle.ExecutionId;
        await WaitForCondition(() => detail.Snapshot is null, token);
        Require(detail.RecordVisibility == Visibility.Collapsed && !string.IsNullOrEmpty(detail.Availability), "Evicted detail retained executable actions.");
        checks.Add("execution detail reconciles missing history without receiving events");
        detail.Deactivate(detailContext);
        int detailReads = detailTasks.Reads;
        await Task.Delay(1200, token);
        Require(detailMessages.ActiveScopes == 0 && detailTasks.Reads == detailReads && !handle.Snapshot.CancellationRequested,
            "Leaving execution details leaked observation or canceled host work.");
        checks.Add("execution detail deactivation releases message scope and reconciliation timer");
        _lifecycle.WindowManager.PrimaryWindow!.Activate();
        await WaitForCondition(() => Descendants(panel).OfType<Button>().Any(item => item.Name == "PART_Cancel"), token);
        var focusedCancel = Descendants(panel).OfType<Button>().First(item => item.Name == "PART_Cancel");
        Require(focusedCancel.Focus(FocusState.Keyboard), "Native cancel button could not receive keyboard focus.");
        _lifecycle.GetRequiredService<CapabilityState>().Context!.ReportProgress(0.2, "Focus regression");
        await WaitForCondition(() => ((IEnumerable)panel.Items!).Cast<IndustrialTaskItem>().First().Snapshot.Progress == 0.2, token);
        Require(ReferenceEquals(Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(root.XamlRoot), focusedCancel),
            "Task snapshot reconciliation replaced the focused native button.");
        checks.Add("task progress refresh retains focused native cancel button");
        root.Children.Remove(panel);
        await WaitForCondition(() => !panel.IsLoaded, token);
        Require(handle.Snapshot.State == DfuiTaskState.Running && !handle.Snapshot.CancellationRequested, "Leaving the panel canceled its task.");
        tasks.Cancel(handle.ExecutionId);
        await handle.Completion.WaitAsync(token);
        root.Children.Add(panel);
        await WaitForLoaded(panel, panel, token);
        await WaitForCondition(() => ((IEnumerable)panel.Items!).Cast<IndustrialTaskItem>().Any(item => item.Snapshot.State == DfuiTaskState.Canceled), token);
        var retry = tasks.Retry(handle.ExecutionId);
        await WaitForCondition(() => ((IEnumerable)panel.Items!).Cast<IndustrialTaskItem>().FirstOrDefault()?.Snapshot.ExecutionId == retry.ExecutionId, token);
        Require(retry.ExecutionId != handle.ExecutionId && retry.Snapshot.RetryOfExecutionId == handle.ExecutionId, "Retry identity was not preserved.");
        checks.Add("page leave preserves execution and reentry restores cancellation and independent retry");

        var reused = new IndustrialTaskCard { Snapshot = handle.Snapshot };
        root.Children.Add(reused);
        await WaitForLoaded(reused, reused, token);
        reused.ApplyTemplate();
        await WaitForCondition(() => Descendants(reused).OfType<Button>().Any(item => item.Name == "PART_Retry"), token);
        var unavailableRetry = Descendants(reused).OfType<Button>().Single(item => item.Name == "PART_Retry");
        ((IInvokeProvider)new ButtonAutomationPeer(unavailableRetry).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => !string.IsNullOrEmpty(reused.OperationMessage), token);
        reused.Snapshot = retry.Snapshot;
        Require(string.IsNullOrEmpty(reused.OperationMessage), "Reused task card retained another execution's error.");
        root.Children.Remove(reused);
        checks.Add("task card reuse clears the previous execution operation error");

        DfuiTaskHandle? notifiedRetry = null;
        reused.TaskService = tasks;
        reused.Snapshot = handle.Snapshot;
        reused.ExecutionRetried += (_, execution) => notifiedRetry = execution;
        root.Children.Add(reused);
        await WaitForLoaded(reused, reused, token);
        await WaitForCondition(() => Descendants(reused).OfType<Button>().Any(item => item.Name == "PART_Retry"), token);
        var observedRetry = Descendants(reused).OfType<Button>().Single(item => item.Name == "PART_Retry");
        ((IInvokeProvider)new ButtonAutomationPeer(observedRetry).GetPattern(PatternInterface.Invoke)).Invoke();
        await WaitForCondition(() => notifiedRetry is not null, token);
        Require(notifiedRetry!.ExecutionId != handle.ExecutionId && notifiedRetry.Snapshot.RetryOfExecutionId == handle.ExecutionId
            && reused.Snapshot.ExecutionId == handle.ExecutionId, "Retry callback lost the original or new execution identity.");
        tasks.Cancel(notifiedRetry.ExecutionId);
        await notifiedRetry.Completion.WaitAsync(token);
        root.Children.Remove(reused);
        checks.Add("task card reports accepted retry handle without replacing its original execution");

        var counter = new CapabilityCountingTasks(tasks);
        var messages = new CapabilityMessages();
        var secondaryPanel = new IndustrialTaskPanel { TaskService = counter, MessageBus = messages };
        var secondary = new Window { Title = "DFUI Task Lifetime Fixture", Content = secondaryPanel };
        _lifecycle.WindowManager.OpenSecondary(secondary);
        await WaitForLoaded(secondaryPanel, secondaryPanel, token);
        Require(messages.ActiveScopes == 1, "Task panel did not subscribe.");
        secondary.Close();
        await WaitForCondition(() => messages.ActiveScopes == 0, token);
        int reads = counter.Reads;
        await Task.Delay(1200, token);
        Require(counter.Reads == reads, "Closed window's task timer remained active.");
        checks.Add("managed window close releases task subscriptions and polling timer");
        var theme = _lifecycle.GetRequiredService<IDfuiThemeService>();
        theme.SetTheme(DfuiThemeMode.Dark);
        await WaitForCondition(() => center.ActualTheme == ElementTheme.Dark && panel.ActualTheme == ElementTheme.Dark, token);
        if(SystemAcceptance)
        {
            Part<ListView>(panel,"PART_List")!.ScrollIntoView(((IEnumerable)panel.Items!).Cast<IndustrialTaskItem>().Single(i=>i.Snapshot.ExecutionId==retry.ExecutionId));
            await Task.Delay(200,token);
        }
        await CaptureSystemPalette(center,"Dark notifications");
        await CaptureSystemPalette(panel,"Dark tasks",Descendants(panel).OfType<IndustrialTaskCard>().First(c=>c.Snapshot?.ExecutionId==retry.ExecutionId));
        theme.SetTheme(DfuiThemeMode.Light);
        await WaitForCondition(() => center.ActualTheme == ElementTheme.Light && panel.ActualTheme == ElementTheme.Light, token);
        await CaptureSystemPalette(center,"Light notifications");
        await CaptureSystemPalette(panel,"Light tasks",Descendants(panel).OfType<IndustrialTaskCard>().First(c=>c.Snapshot?.ExecutionId==retry.ExecutionId));
        checks.Add("notification and task controls follow live dark and light theme changes");
        tasks.Cancel(retry.ExecutionId);
        await retry.Completion.WaitAsync(token);
        return checks.ToArray();
    }

    private static async Task MoveCapabilityElement(FrameworkElement element, Panel from, Panel to, Window target, CancellationToken token)
    {
        // IsLoaded can change before consumers' lifecycle handlers finish. Await the actual events.
        var unloaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RoutedEventHandler onUnloaded = (_, _) => unloaded.TrySetResult();
        RoutedEventHandler onLoaded = (_, _) => loaded.TrySetResult();
        element.Unloaded += onUnloaded;
        element.Loaded += onLoaded;
        try
        {
            Require(from.Children.Remove(element), "Reparenting source did not own the control.");
            await unloaded.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
            to.Children.Add(element);
            target.Activate();
            await loaded.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
        }
        finally { element.Unloaded -= onUnloaded; element.Loaded -= onLoaded; }
    }

    public sealed class CapabilityState
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public DfuiTaskContext? Context;
    }
    public sealed class CapabilityWaitTask(CapabilityState state) : IDfuiTask
    {
        public async Task ExecuteAsync(DfuiTaskContext context)
        { state.Context = context; state.Entered.TrySetResult(); await Task.Delay(Timeout.Infinite, context.CancellationToken); }
    }
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class CapabilityItems : INotifyPropertyChanged
    {
        private object _items = new ObservableCollection<string> { "first" };
        public object Items { get => _items; set { _items = value; PropertyChanged?.Invoke(this, new(nameof(Items))); } }
        public event PropertyChangedEventHandler? PropertyChanged;
    }
    private sealed class CapabilityCountingTasks(IDfuiTaskService inner) : IDfuiTaskService
    {
        public int Reads;
        public Guid? MissingExecution;
        public long DroppedEvents => inner.DroppedEvents;
        public long FailedEvents => inner.FailedEvents;
        public bool Cancel(Guid id) => inner.Cancel(id);
        public DfuiTaskHandle Enqueue(string id) => inner.Enqueue(id);
        public DfuiTaskHandle Retry(Guid id) => inner.Retry(id);
        public DfuiTaskSnapshot? GetSnapshot(Guid id) { Reads++; return id == MissingExecution ? null : inner.GetSnapshot(id); }
        public IReadOnlyList<DfuiTaskSnapshot> GetSnapshots() { Reads++; return inner.GetSnapshots(); }
    }
    private sealed class CapabilityMessages : IDfuiMessageBus
    {
        public int ActiveScopes;
        public IDfuiMessageScope CreateScope() { ActiveScopes++; return new Scope(this); }
        public Task PublishAsync<T>(T message, string? channel = null, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        private sealed class Scope(CapabilityMessages owner) : IDfuiMessageScope
        {
            private bool _disposed;
            public void Subscribe<T>(Action<T> handler, string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where T : class { }
            public void SubscribeAsync<T>(Func<T, CancellationToken, Task> handler, string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where T : class { }
            public void Dispose() { if (!_disposed) { _disposed = true; owner.ActiveScopes--; } }
        }
    }
}
#endif
