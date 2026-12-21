// ============================================================================
// 文件名称 / File Name   : App.CapabilityChecks.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 按分部类命名，原文件 CapabilityChecks.cs / Renamed from CapabilityChecks.cs to identify the partial type
// 功能说明 / Description : 在包消费者中检查通知中心的数据绑定。
//                          Checks notification center bindings in the package consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将 PackageSmoke 的实际输出与场景预期比对。
//                          Compare the observed PackageSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 CapabilityChecks 中隔离 App 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for App within CapabilityChecks.</para>
/// </summary>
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

    /// <summary>
    /// 在 CapabilityChecks 中隔离 CapabilityState 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for CapabilityState within CapabilityChecks.</para>
    /// </summary>
    public sealed class CapabilityState
    {
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 记录 CapabilityState 场景中的 Context，用于核对预期和实际行为。
        /// <para>Captures context for comparing expected and observed behavior in CapabilityState.</para>
        /// </summary>
        public DfuiTaskContext? Context;
    }
    /// <summary>
    /// 在 CapabilityChecks 中隔离 CapabilityWaitTask 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for CapabilityWaitTask within CapabilityChecks.</para>
    /// </summary>
    /// <param name="state">本次调用的 state 输入，按 CapabilityState 约定处理。 / CapabilityState input for state in this operation.</param>
    public sealed class CapabilityWaitTask(CapabilityState state) : IDfuiTask
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 CapabilityWaitTask 中执行 Execute，等待 Delay 返回后再继续后续处理。
        /// <para>Coordinates execute in CapabilityWaitTask, awaiting Delay before continuing.</para>
        /// </remarks>
        public async Task ExecuteAsync(DfuiTaskContext context)
        { state.Context = context; state.Entered.TrySetResult(); await Task.Delay(Timeout.Infinite, context.CancellationToken); }
    }
    /// <summary>
    /// 在 CapabilityChecks 中隔离 CapabilityItems 的组件调用与数据传递。
    /// <para>Isolates component calls and data flow for CapabilityItems within CapabilityChecks.</para>
    /// </summary>
    [Microsoft.UI.Xaml.Data.Bindable]
    public sealed class CapabilityItems : INotifyPropertyChanged
    {
        private object _items = new ObservableCollection<string> { "first" };
        /// <summary>
        /// 由当前实例的 <c>_items; set { _items = value; PropertyChanged?.Invoke(this, new(nameof(Items))); } }</c> 计算，读取时以 CapabilityItems 的状态为准。
        /// <para>Derived from <c>_items; set { _items = value; PropertyChanged?.Invoke(this, new(nameof(Items))); } }</c> in the current CapabilityItems context.</para>
        /// </summary>
        public object Items { get => _items; set { _items = value; PropertyChanged?.Invoke(this, new(nameof(Items))); } }
        /// <summary>
        /// 在 CapabilityItems 的 Property Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies CapabilityItems subscribers of Property Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;
    }
    private sealed class CapabilityCountingTasks(IDfuiTaskService inner) : IDfuiTaskService
    {
        /// <summary>
        /// 记录 CapabilityCountingTasks 场景中的 Reads，用于核对预期和实际行为。
        /// <para>Captures reads for comparing expected and observed behavior in CapabilityCountingTasks.</para>
        /// </summary>
        public int Reads;
        /// <summary>
        /// 记录 CapabilityCountingTasks 场景中的 MissingExecution，用于核对预期和实际行为。
        /// <para>Captures missing execution for comparing expected and observed behavior in CapabilityCountingTasks.</para>
        /// </summary>
        public Guid? MissingExecution;
        /// <summary>
        /// 由当前实例的 <c>inner.DroppedEvents</c> 计算，读取时以 CapabilityCountingTasks 的状态为准。
        /// <para>Derived from <c>inner.DroppedEvents</c> in the current CapabilityCountingTasks context.</para>
        /// </summary>
        public long DroppedEvents => inner.DroppedEvents;
        /// <summary>
        /// 由当前实例的 <c>inner.FailedEvents</c> 计算，读取时以 CapabilityCountingTasks 的状态为准。
        /// <para>Derived from <c>inner.FailedEvents</c> in the current CapabilityCountingTasks context.</para>
        /// </summary>
        public long FailedEvents => inner.FailedEvents;
        /// <summary>
        /// 为 CapabilityCountingTasks 约定 Cancel 的调用边界，依据组件调用与数据传递的当前状态处理。
        /// <para>Defines the cancel operation for component calls and data flow within CapabilityCountingTasks.</para>
        /// </summary>
        /// <param name="id">传给 Cancel 的 Guid 输入。 / Guid input to Cancel.</param>
        /// <returns>满足 Cancel 判定条件时为真。 / True when the cancel condition holds.</returns>
        public bool Cancel(Guid id) => inner.Cancel(id);
        /// <summary>
        /// 在 CapabilityCountingTasks 中调度 Enqueue，调用方需要观察异步结果及异常。
        /// <para>Coordinates enqueue in CapabilityCountingTasks. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="id">传给 Enqueue 的 string 输入。 / string input to Enqueue.</param>
        /// <returns>异步完成后提供 Enqueue 的处理结果。 / Await for the result of enqueue.</returns>
        public DfuiTaskHandle Enqueue(string id) => inner.Enqueue(id);
        /// <summary>
        /// 在 CapabilityCountingTasks 中调度 Retry，调用方需要观察异步结果及异常。
        /// <para>Coordinates retry in CapabilityCountingTasks. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="id">传给 Retry 的 Guid 输入。 / Guid input to Retry.</param>
        /// <returns>异步完成后提供 Retry 的处理结果。 / Await for the result of retry.</returns>
        public DfuiTaskHandle Retry(Guid id) => inner.Retry(id);
        /// <summary>
        /// 在调用时取得状态视图，后续状态变化需重新读取。
        /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
        /// </summary>
        /// <param name="id">传给 GetSnapshot 的 Guid 输入。 / Guid input to GetSnapshot.</param>
        /// <returns>异步完成后提供 GetSnapshot 的处理结果。 / Await for the result of get snapshot.</returns>
        public DfuiTaskSnapshot? GetSnapshot(Guid id) { Reads++; return id == MissingExecution ? null : inner.GetSnapshot(id); }
        /// <summary>
        /// 在 CapabilityCountingTasks 中调度 Get Snapshots，调用方需要观察异步结果及异常。
        /// <para>Coordinates get snapshots in CapabilityCountingTasks. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <returns>异步完成后提供 GetSnapshots 的处理结果。 / Await for the result of get snapshots.</returns>
        public IReadOnlyList<DfuiTaskSnapshot> GetSnapshots() { Reads++; return inner.GetSnapshots(); }
    }
    private sealed class CapabilityMessages : IDfuiMessageBus
    {
        /// <summary>
        /// 记录 CapabilityMessages 场景中的 ActiveScopes，用于核对预期和实际行为。
        /// <para>Captures active scopes for comparing expected and observed behavior in CapabilityMessages.</para>
        /// </summary>
        public int ActiveScopes;
        /// <summary>
        /// 建立独立的依赖解析范围，关联服务使用完毕后由调用方释放。
        /// <para>Creates a dependency scope that the caller releases after its services are no longer needed.</para>
        /// </summary>
        /// <returns>供调用方继续处理的 IDfuiMessageScope 结果。 / IDfuiMessageScope result for the caller of create scope.</returns>
        public IDfuiMessageScope CreateScope() { ActiveScopes++; return new Scope(this); }
        /// <summary>
        /// 异步提交消息，按协议区分本地接纳和对端应答。
        /// <para>Submits a message asynchronously while distinguishing local admission from remote acknowledgement.</para>
        /// </summary>
        /// <typeparam name="T">约束 PublishAsync 所用的 T 类型。 / Type used for the T contract in PublishAsync.</typeparam>
        /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
        /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task PublishAsync<T>(T message, string? channel = null, CancellationToken cancellationToken = default) where T : class => Task.CompletedTask;
        private sealed class Scope(CapabilityMessages owner) : IDfuiMessageScope
        {
            private bool _disposed;
            /// <summary>
            /// 建立事件投递关系，调用方应在所属作用域结束时解除订阅。
            /// <para>Establishes delivery for a consumer. Release the subscription when its scope ends.</para>
            /// </summary>
            /// <typeparam name="T">约束 Subscribe 所用的 T 类型。 / Type used for the T contract in Subscribe.</typeparam>
            /// <param name="handler">本次调用使用的 handler 委托，由调用方提供。 / Caller-provided delegate for handler.</param>
            /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
            /// <param name="delivery">决定消息处理程序的调用方式与调度位置。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / Dispatch policy controlling handler invocation. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
            public void Subscribe<T>(Action<T> handler, string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where T : class { }
            /// <summary>
            /// 为 Scope 约定 Subscribe 的调用边界，依据组件调用与数据传递的当前状态处理。
            /// <para>Defines the subscribe operation for component calls and data flow within Scope.</para>
            /// </summary>
            /// <typeparam name="T">约束 SubscribeAsync 所用的 T 类型。 / Type used for the T contract in SubscribeAsync.</typeparam>
            /// <param name="handler">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
            /// <param name="channel">区分同一消息类型的订阅范围，发布端与订阅端应匹配。省略时为 <c>null</c>。 / Scopes subscriptions for a message type. Match the channel at both ends. Defaults to <c>null</c>.</param>
            /// <param name="delivery">决定消息处理程序的调用方式与调度位置。省略时为 <c>DfuiMessageDelivery.Caller</c>。 / Dispatch policy controlling handler invocation. Defaults to <c>DfuiMessageDelivery.Caller</c>.</param>
            public void SubscribeAsync<T>(Func<T, CancellationToken, Task> handler, string? channel = null, DfuiMessageDelivery delivery = DfuiMessageDelivery.Caller) where T : class { }
            /// <inheritdoc />
            /// <remarks>
            /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
            /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
            /// </remarks>
            public void Dispose() { if (!_disposed) { _disposed = true; owner.ActiveScopes--; } }
        }
    }
}
#endif
