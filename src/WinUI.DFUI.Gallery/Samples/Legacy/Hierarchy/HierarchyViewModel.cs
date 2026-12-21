// ============================================================================
// 文件名称 / File Name   : HierarchyViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Hierarchy 中组织 HierarchyViewModel 的界面状态和数据绑定。
//                          Coordinates view state and data binding for HierarchyViewModel in Hierarchy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 HierarchyViewModel。
//                          Map view data and interaction results to HierarchyViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;

/// <summary>
/// 在 Hierarchy 中组织 HierarchyViewModel 的界面状态和数据绑定。
/// <para>UI-thread lazy hierarchy coordinator. Child operations are independent; late detail results never replace newer selection.</para>
/// </summary>
public sealed class HierarchyViewModel : ObservableObject, IDfuiViewModel
{
    private sealed class Operation
    {
        /// <summary>
        /// 供 Operation 处理组件调用与数据传递时使用的 Cancellation，按 CancellationTokenSource 契约传递。
        /// <para>Carries cancellation as CancellationTokenSource for component calls and data flow in Operation.</para>
        /// </summary>
        public CancellationTokenSource Cancellation { get; } = new();
        /// <summary>
        /// 供等待方观察 Operation 的 Task 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Task milestone in Operation without relying on fixed delays.</para>
        /// </summary>
        public Task Task { get; set; } = Task.CompletedTask;
    }
    private readonly IHierarchySource _source;
    private readonly Dictionary<string, Operation> _loads = [];
    private CancellationTokenSource? _detailRequest;
    private long _detailGeneration;
    private bool _active = true;
    private HierarchyItem? _selected;
    private DevicePageState _detailState = DevicePageState.Empty;
    private string _detailTitle = "请选择节点", _detailText = "选择层级中的设备查看详情。";
    /// <summary>
    /// 为 HierarchyViewModel 绑定本次使用的依赖与初始条件（source）。
    /// <para>Initializes HierarchyViewModel with the supplied source context.</para>
    /// </summary>
    /// <param name="source">传给 HierarchyViewModel 的 IHierarchySource 输入。 / IHierarchySource input to HierarchyViewModel.</param>
    public HierarchyViewModel(IHierarchySource source)
    {
        _source = source; Roots.Add(new("factory", "工厂", true));
        RetryDetailCommand = new RelayCommand(() => { if (SelectedItem is { } item) _ = LoadDetailAsync(item); }, () => DetailState == DevicePageState.Error);
        RetryChildrenCommand = new RelayCommand(() => { if (SelectedItem is { } item) _ = ExpandAsync(item); });
        ClearSelectionCommand = new RelayCommand(ClearSelection);
    }
    /// <summary>
    /// 供 HierarchyViewModel 处理组件调用与数据传递时使用的 Roots，按 ObservableCollection&lt;HierarchyItem&gt; 契约传递。
    /// <para>Carries roots as ObservableCollection&lt;HierarchyItem&gt; for component calls and data flow in HierarchyViewModel.</para>
    /// </summary>
    public ObservableCollection<HierarchyItem> Roots { get; } = [];
    /// <summary>
    /// 将 HierarchyViewModel 的 Retry Detail 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Retry Detail through the command bound to HierarchyViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand RetryDetailCommand { get; }
    /// <summary>
    /// 将 HierarchyViewModel 的 Retry Children 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Retry Children through the command bound to HierarchyViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand RetryChildrenCommand { get; }
    /// <summary>
    /// 将 HierarchyViewModel 的 Clear Selection 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear Selection through the command bound to HierarchyViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearSelectionCommand { get; }
    /// <summary>
    /// 当前选择可能随数据源刷新失效，执行操作前需重新核对。
    /// <para>Selection may become stale when the data source changes. Recheck before acting.</para>
    /// </summary>
    public HierarchyItem? SelectedItem
    {
        get => _selected;
        set { if (value is not null && !ReferenceEquals(value, _selected)) _ = SelectAsync(value); }
    }
    /// <summary>
    /// 供 HierarchyViewModel 呈现 Selection Label，不作为持久化标识。
    /// <para>Presentation text for HierarchyViewModel selection label. Do not use it as a persisted key.</para>
    /// </summary>
    public string SelectionLabel => SelectedItem is null ? "未选择节点" : "已选择：" + SelectedItem.Name;
    /// <summary>
    /// 供 HierarchyViewModel 处理组件调用与数据传递时使用的 NodeStatus，按 string 契约传递。
    /// <para>Carries node status as string for component calls and data flow in HierarchyViewModel.</para>
    /// </summary>
    public string NodeStatus => SelectedItem?.Status ?? "请选择节点";
    /// <summary>
    /// 供 HierarchyViewModel 处理组件调用与数据传递时使用的 DetailState，按 DevicePageState 契约传递。
    /// <para>Carries detail state as DevicePageState for component calls and data flow in HierarchyViewModel.</para>
    /// </summary>
    public DevicePageState DetailState { get => _detailState; private set { if (SetProperty(ref _detailState, value)) RetryDetailCommand.NotifyCanExecuteChanged(); } }
    /// <summary>
    /// 供 HierarchyViewModel 呈现 Detail Title，不作为持久化标识。
    /// <para>Presentation text for HierarchyViewModel detail title. Do not use it as a persisted key.</para>
    /// </summary>
    public string DetailTitle { get => _detailTitle; private set => SetProperty(ref _detailTitle, value); }
    /// <summary>
    /// 供 HierarchyViewModel 呈现 Detail Text，不作为持久化标识。
    /// <para>Presentation text for HierarchyViewModel detail text. Do not use it as a persisted key.</para>
    /// </summary>
    public string DetailText { get => _detailText; private set => SetProperty(ref _detailText, value); }
    private IEnumerable<HierarchyItem> Walk(HierarchyItem item)
    { yield return item; foreach (var child in item.Children) foreach (var descendant in Walk(child)) yield return descendant; }
    private IEnumerable<HierarchyItem> All() => Roots.SelectMany(Walk);
    private bool Owns(HierarchyItem item) => All().Any(node => ReferenceEquals(node, item));
    /// <summary>
    /// 在 HierarchyViewModel 中调度 Expand，调用方需要观察异步结果及异常。
    /// <para>Coordinates expand in HierarchyViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="item">传给 LoadChildrenAsync 的 HierarchyItem 输入。 / HierarchyItem input to LoadChildrenAsync.</param>
    /// <param name="fail">传给 LoadChildrenAsync 的 bool 输入。省略时为 <c>false</c>。 / bool input to LoadChildrenAsync. Defaults to <c>false</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task ExpandAsync(HierarchyItem item, bool fail = false)
    {
        if (!_active || !Owns(item) || !item.CanExpand) return Task.CompletedTask;
        if (item.HasLoaded) { item.IsExpanded = true; return Task.CompletedTask; }
        if (_loads.TryGetValue(item.Id, out var pending)) return pending.Task;
        var operation = new Operation(); _loads.Add(item.Id, operation);
        item.IsLoading = true; item.Status = "正在加载子项"; item.IsExpanded = true;
        operation.Task = LoadChildrenAsync(item, operation, fail); return operation.Task;
    }
    private bool Current(HierarchyItem item, Operation operation) => _active && _loads.TryGetValue(item.Id, out var current) && ReferenceEquals(current, operation);
    private async Task LoadChildrenAsync(HierarchyItem item, Operation operation, bool fail)
    {
        try
        {
            var children = await _source.LoadChildrenAsync(item.Id, fail, operation.Cancellation.Token);
            if (!Current(item, operation) || operation.Cancellation.IsCancellationRequested) return;
            var ids = All().Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
            if (children.Any(child => string.IsNullOrWhiteSpace(child.Id) || !ids.Add(child.Id) || child.Children.Count != 0))
                throw new InvalidOperationException("子项ID重复、循环或包含未声明的层级。");
            foreach (var child in children) item.Children.Add(child);
            item.HasLoaded = true; item.HasUnrealizedChildren = false;
            item.Status = children.Count == 0 ? "没有子项" : $"已加载 {children.Count} 个子项";
        }
        catch (OperationCanceledException) when (operation.Cancellation.IsCancellationRequested) { }
        catch (Exception error) { if (Current(item, operation)) item.Status = "加载失败：" + error.Message; }
        finally
        {
            if (Current(item, operation)) { _loads.Remove(item.Id); item.IsLoading = false; }
            operation.Cancellation.Dispose();
        }
    }
    /// <summary>
    /// HierarchyViewModel 处理 Collapse 时使用 Owns，结果受本次调用上下文约束。
    /// <para>Uses Owns in the HierarchyViewModel path for collapse.</para>
    /// </summary>
    /// <param name="item">传给 Walk 的 HierarchyItem 输入。 / HierarchyItem input to Walk.</param>
    public void Collapse(HierarchyItem item)
    {
        if (!Owns(item)) return;
        item.IsExpanded = false;
        foreach (var node in Walk(item))
            if (_loads.Remove(node.Id, out var operation)) { operation.Cancellation.Cancel(); node.IsLoading = false; node.Status = "加载已取消，可重新展开"; }
    }
    /// <summary>
    /// 在 HierarchyViewModel 中执行 Select，等待 LoadDetailAsync 返回后再继续后续处理。
    /// <para>Coordinates select in HierarchyViewModel, awaiting LoadDetailAsync before continuing.</para>
    /// </summary>
    /// <param name="item">传给 LoadDetailAsync 的 HierarchyItem 输入。 / HierarchyItem input to LoadDetailAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task SelectAsync(HierarchyItem item)
    {
        if (!_active || !Owns(item)) return;
        if (_selected is not null) _selected.PropertyChanged -= OnSelectedChanged;
        _selected = item; item.PropertyChanged += OnSelectedChanged;
        OnPropertyChanged(nameof(SelectedItem)); OnPropertyChanged(nameof(SelectionLabel)); OnPropertyChanged(nameof(NodeStatus));
        await LoadDetailAsync(item);
    }
    private void OnSelectedChanged(object? sender, PropertyChangedEventArgs args)
    { if (args.PropertyName == nameof(HierarchyItem.Status)) OnPropertyChanged(nameof(NodeStatus)); }
    /// <summary>
    /// 在 HierarchyViewModel 中调度 Fail Detail，调用方需要观察异步结果及异常。
    /// <para>Coordinates fail detail in HierarchyViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task FailDetailAsync() => SelectedItem is { } item ? LoadDetailAsync(item, true) : Task.CompletedTask;
    /// <summary>
    /// 在 HierarchyViewModel 中调度 Retry Detail，调用方需要观察异步结果及异常。
    /// <para>Coordinates retry detail in HierarchyViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task RetryDetailAsync() => SelectedItem is { } item ? LoadDetailAsync(item) : Task.CompletedTask;
    private async Task LoadDetailAsync(HierarchyItem item, bool fail = false)
    {
        if (!_active || !Owns(item)) return;
        long generation = ++_detailGeneration; var previous = _detailRequest; var current = new CancellationTokenSource(); _detailRequest = current; previous?.Cancel();
        DetailState = DevicePageState.Busy; DetailTitle = "正在读取详情"; DetailText = item.Name;
        try
        {
            var detail = await _source.LoadDetailAsync(item.Id, fail, current.Token);
            if (generation != _detailGeneration || !_active || current.IsCancellationRequested || !ReferenceEquals(SelectedItem, item)) return;
            DetailTitle = detail.Title; DetailText = detail.Description; DetailState = DevicePageState.Content;
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (Exception error) { if (generation == _detailGeneration && _active) { DetailTitle = "详情读取失败"; DetailText = error.Message; DetailState = DevicePageState.Error; } }
        finally { if (ReferenceEquals(_detailRequest, current)) _detailRequest = null; current.Dispose(); }
    }
    /// <summary>
    /// HierarchyViewModel 处理 Clear Selection 时使用 Cancel，结果受本次调用上下文约束。
    /// <para>Uses Cancel in the HierarchyViewModel path for clear selection.</para>
    /// </summary>
    public void ClearSelection()
    {
        ++_detailGeneration; _detailRequest?.Cancel();
        if (_selected is not null) _selected.PropertyChanged -= OnSelectedChanged;
        _selected = null; OnPropertyChanged(nameof(SelectedItem)); OnPropertyChanged(nameof(SelectionLabel)); OnPropertyChanged(nameof(NodeStatus));
        DetailTitle = "请选择节点"; DetailText = "选择层级中的设备查看详情。"; DetailState = DevicePageState.Empty;
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        _active = true;
        foreach (var node in All().ToArray()) if (node.IsExpanded && !node.HasLoaded) _ = ExpandAsync(node);
        if (SelectedItem is { } selected) { OnPropertyChanged(nameof(SelectedItem)); _ = LoadDetailAsync(selected); }
    }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)
    {
        _active = false; ++_detailGeneration; _detailRequest?.Cancel();
        var pending = _loads.ToArray(); _loads.Clear();
        foreach (var (id, operation) in pending)
        {
            operation.Cancellation.Cancel(); var node = All().FirstOrDefault(item => item.Id == id);
            if (node is not null) { node.IsLoading = false; node.Status = "离页取消，可重新展开"; }
        }
        if (DetailState == DevicePageState.Busy) DetailState = DevicePageState.Canceled;
    }
}
