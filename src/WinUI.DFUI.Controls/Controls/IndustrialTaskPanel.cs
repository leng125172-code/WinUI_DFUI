// ============================================================================
// 文件名称 / File Name   : IndustrialTaskPanel.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 TaskPanel 的后台任务与进度。
//                          Coordinates background tasks and progress for TaskPanel in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 TaskPanel。
//                          Map view data and interaction results to TaskPanel.
// 关键约束 / Constraints : 取消请求与执行结束分别记录，释放资源前等待在途工作。
//                          Distinguish cancellation requests from completion and drain work before release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

/// <summary>
/// 在 Controls 中组织 TaskPanel 的后台任务与进度。
/// <para>Observes host-owned tasks. Unloading this control never cancels executions.</para>
/// </summary>
public class IndustrialTaskPanel : Control, IDisposable
{
    /// <summary>
    /// TaskService 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSourceChanged。
    /// <para>TaskService defaults to <c>null</c> in metadata. Effective changes invoke OnSourceChanged.</para>
    /// </summary>
    public static readonly DependencyProperty TaskServiceProperty = DependencyProperty.Register(nameof(TaskService), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null, OnSourceChanged));
    /// <summary>
    /// MessageBus 的元数据默认值为 <c>null</c>，有效值变化时调用 OnSourceChanged。
    /// <para>MessageBus defaults to <c>null</c> in metadata. Effective changes invoke OnSourceChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MessageBusProperty = DependencyProperty.Register(nameof(MessageBus), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null, OnSourceChanged));
    /// <summary>
    /// 供 IndustrialTaskPanel 的绑定和样式定位 DefinitionId 的依赖属性标识，值按实例保存。
    /// <para>Binding and style key for IndustrialTaskPanel.DefinitionId. The effective value belongs to each control instance.</para>
    /// </summary>
    public static readonly DependencyProperty DefinitionIdProperty = DependencyProperty.Register(nameof(DefinitionId), typeof(string), typeof(IndustrialTaskPanel), new PropertyMetadata("", OnSourceChanged));
    /// <summary>
    /// MaximumItems 的元数据默认值为 <c>12</c>，有效值变化时调用 OnSourceChanged。
    /// <para>MaximumItems defaults to <c>12</c> in metadata. Effective changes invoke OnSourceChanged.</para>
    /// </summary>
    public static readonly DependencyProperty MaximumItemsProperty = DependencyProperty.Register(nameof(MaximumItems), typeof(int), typeof(IndustrialTaskPanel), new PropertyMetadata(12, OnSourceChanged));
    /// <summary>
    /// Items 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>Items uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(nameof(Items), typeof(object), typeof(IndustrialTaskPanel), new PropertyMetadata(null));
    /// <summary>
    /// ItemTemplate 未由样式、绑定或本地赋值覆盖时，采用元数据默认值 <c>null</c>。
    /// <para>ItemTemplate uses the metadata default <c>null</c> when no higher-priority source supplies a value.</para>
    /// </summary>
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

    /// <summary>
    /// 建立 IndustrialTaskPanel 的初始状态，供后台任务与进度使用。
    /// <para>Prepares the initial IndustrialTaskPanel state for background tasks and progress.</para>
    /// </summary>
    public IndustrialTaskPanel()
    {
        DefaultStyleKey = typeof(IndustrialTaskPanel);
        _dispatcher = DispatcherQueue;
        SetValue(ItemsProperty, _items);
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }
    /// <summary>
    /// 由 IndustrialTaskPanel 的绑定或样式提供 TaskService，本地赋值时注意依赖属性优先级。
    /// <para>Controls task service on IndustrialTaskPanel. Local values take precedence over styles.</para>
    /// </summary>
    public IDfuiTaskService? TaskService { get => (IDfuiTaskService?)GetValue(TaskServiceProperty); set => SetValue(TaskServiceProperty, value); }
    /// <summary>
    /// 由 IndustrialTaskPanel 的绑定或样式提供 MessageBus，本地赋值时注意依赖属性优先级。
    /// <para>Controls message bus on IndustrialTaskPanel. Local values take precedence over styles.</para>
    /// </summary>
    public IDfuiMessageBus? MessageBus { get => (IDfuiMessageBus?)GetValue(MessageBusProperty); set => SetValue(MessageBusProperty, value); }
    /// <summary>
    /// 由 IndustrialTaskPanel 的绑定或样式提供 DefinitionId，本地赋值时注意依赖属性优先级。
    /// <para>Controls definition id on IndustrialTaskPanel. Local values take precedence over styles.</para>
    /// </summary>
    public string DefinitionId { get => (string)GetValue(DefinitionIdProperty); set => SetValue(DefinitionIdProperty, value); }
    /// <summary>
    /// 由 IndustrialTaskPanel 的绑定或样式提供 MaximumItems，本地赋值时注意依赖属性优先级。
    /// <para>Controls maximum items on IndustrialTaskPanel. Local values take precedence over styles.</para>
    /// </summary>
    public int MaximumItems { get => (int)GetValue(MaximumItemsProperty); set => SetValue(MaximumItemsProperty, value); }
    /// <summary>
    /// 允许页面通过 Items 提供自定义内容，具体呈现由控件模板决定。
    /// <para>Supplies custom items content for the control template.</para>
    /// </summary>
    public object? Items => GetValue(ItemsProperty);
    /// <summary>
    /// 决定集合中每一项的视觉结构，模板的数据上下文为当前项。
    /// <para>Defines each item's visual structure using that item as the data context.</para>
    /// </summary>
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    /// <summary>
    /// 在 IndustrialTaskPanel 的 Execution Invoked 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Raised on the owning UI thread when a native list row is activated.</para>
    /// </summary>
    public event EventHandler<DfuiTaskSnapshot>? ExecutionInvoked;
    /// <inheritdoc />
    /// <remarks>
    /// 重新解析控件模板部件，模板替换后不能继续使用旧部件。
    /// <para>Resolves parts for the active control template. Discard references to replaced parts.</para>
    /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 为辅助技术提供当前控件的语义入口，避免依赖模板的视觉层级。
    /// <para>Exposes the control to assistive technology independently of its visual template.</para>
    /// </remarks>
    protected override AutomationPeer OnCreateAutomationPeer() => new TaskPanelPeer(this);
    private sealed class TaskPanelPeer(IndustrialTaskPanel panel) : FrameworkElementAutomationPeer(panel)
    {
        /// <inheritdoc />
        /// <remarks>
        /// 提供供自动化客户端识别控件类型的稳定名称。
        /// <para>Identifies the control class to automation clients independently of the displayed label.</para>
        /// </remarks>
        protected override string GetClassNameCore() => nameof(IndustrialTaskPanel);
        /// <inheritdoc />
        /// <remarks>
        /// 向自动化客户端声明交互角色，影响屏幕阅读器的操作提示。
        /// <para>Identifies the interaction role used by screen readers and automation clients.</para>
        /// </remarks>
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
        /// <inheritdoc />
        /// <remarks>
        /// 提供屏幕阅读器用于区分当前控件的名称。
        /// <para>Supplies the name used by screen readers to distinguish this control.</para>
        /// </remarks>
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
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!_dispatcher.HasThreadAccess</c>。 / Rejected when a guard holds, including <c>!_dispatcher.HasThreadAccess</c>.</exception>
    public void Dispose()
    {
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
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
