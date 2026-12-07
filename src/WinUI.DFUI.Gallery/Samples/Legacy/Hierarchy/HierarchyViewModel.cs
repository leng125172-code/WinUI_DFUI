using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;
public sealed class HierarchyItem(string id, string name, bool canExpand) : ObservableObject
{
    private bool _expanded, _loading, _loaded, _unrealized = canExpand;
    private string _status = canExpand ? "尚未加载子项" : "设备节点";
    public string Id { get; } = id;
    public string Name { get; } = name;
    public bool CanExpand { get; } = canExpand;
    public ObservableCollection<HierarchyItem> Children { get; } = [];
    public bool IsExpanded { get => _expanded; set => SetProperty(ref _expanded, value); }
    public bool IsLoading { get => _loading; internal set => SetProperty(ref _loading, value); }
    public bool HasLoaded { get => _loaded; internal set => SetProperty(ref _loaded, value); }
    public bool HasUnrealizedChildren { get => _unrealized; internal set => SetProperty(ref _unrealized, value); }
    public string Status { get => _status; internal set => SetProperty(ref _status, value); }
    public override string ToString() => Name;
}
public sealed record HierarchyDetail(string Title, string Description);
public interface IHierarchySource
{
    Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token);
    Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token);
}

/// <summary>UI-thread lazy hierarchy coordinator. Child operations are independent; late detail results never replace newer selection.</summary>
public sealed class HierarchyViewModel : ObservableObject, IDfuiViewModel
{
    private sealed class Operation
    {
        public CancellationTokenSource Cancellation { get; } = new();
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
    public HierarchyViewModel(IHierarchySource source)
    {
        _source = source; Roots.Add(new("factory", "工厂", true));
        RetryDetailCommand = new RelayCommand(() => { if (SelectedItem is { } item) _ = LoadDetailAsync(item); }, () => DetailState == DevicePageState.Error);
        RetryChildrenCommand = new RelayCommand(() => { if (SelectedItem is { } item) _ = ExpandAsync(item); });
        ClearSelectionCommand = new RelayCommand(ClearSelection);
    }
    public ObservableCollection<HierarchyItem> Roots { get; } = [];
    public IRelayCommand RetryDetailCommand { get; }
    public IRelayCommand RetryChildrenCommand { get; }
    public IRelayCommand ClearSelectionCommand { get; }
    public HierarchyItem? SelectedItem
    {
        get => _selected;
        set { if (value is not null && !ReferenceEquals(value, _selected)) _ = SelectAsync(value); }
    }
    public string SelectionLabel => SelectedItem is null ? "未选择节点" : "已选择：" + SelectedItem.Name;
    public string NodeStatus => SelectedItem?.Status ?? "请选择节点";
    public DevicePageState DetailState { get => _detailState; private set { if (SetProperty(ref _detailState, value)) RetryDetailCommand.NotifyCanExecuteChanged(); } }
    public string DetailTitle { get => _detailTitle; private set => SetProperty(ref _detailTitle, value); }
    public string DetailText { get => _detailText; private set => SetProperty(ref _detailText, value); }
    private IEnumerable<HierarchyItem> Walk(HierarchyItem item)
    { yield return item; foreach (var child in item.Children) foreach (var descendant in Walk(child)) yield return descendant; }
    private IEnumerable<HierarchyItem> All() => Roots.SelectMany(Walk);
    private bool Owns(HierarchyItem item) => All().Any(node => ReferenceEquals(node, item));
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
    public void Collapse(HierarchyItem item)
    {
        if (!Owns(item)) return;
        item.IsExpanded = false;
        foreach (var node in Walk(item))
            if (_loads.Remove(node.Id, out var operation)) { operation.Cancellation.Cancel(); node.IsLoading = false; node.Status = "加载已取消，可重新展开"; }
    }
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
    public Task FailDetailAsync() => SelectedItem is { } item ? LoadDetailAsync(item, true) : Task.CompletedTask;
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
    public void ClearSelection()
    {
        ++_detailGeneration; _detailRequest?.Cancel();
        if (_selected is not null) _selected.PropertyChanged -= OnSelectedChanged;
        _selected = null; OnPropertyChanged(nameof(SelectedItem)); OnPropertyChanged(nameof(SelectionLabel)); OnPropertyChanged(nameof(NodeStatus));
        DetailTitle = "请选择节点"; DetailText = "选择层级中的设备查看详情。"; DetailState = DevicePageState.Empty;
    }
    public void Activate(DfuiNavigationContext context)
    {
        _active = true;
        foreach (var node in All().ToArray()) if (node.IsExpanded && !node.HasLoaded) _ = ExpandAsync(node);
        if (SelectedItem is { } selected) { OnPropertyChanged(nameof(SelectedItem)); _ = LoadDetailAsync(selected); }
    }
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
public sealed class DemoHierarchySource : IHierarchySource
{
    public async Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token)
    {
        await Task.Delay(600, token);
        if (fail) throw new IOException("模拟层级读取失败");
        return id switch
        {
            "factory" => [new("line-a", "装配线 A", true), new("line-b", "装配线 B", true), new("empty", "空分组", true)],
            "line-a" => [new("a01", "工位 A-01", false), new("a02", "工位 A-02", false)],
            "line-b" => [new("b01", "工位 B-01", false), new("b02", "工位 B-02", false)],
            _ => []
        };
    }
    public async Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token)
    {
        await Task.Delay(id == "a01" ? 800 : 150, id == "a01" ? CancellationToken.None : token);
        if (fail) throw new IOException("模拟详情读取失败，请重试。");
        return new("节点详情：" + id, $"节点编号：{id}。这里展示应用提供的设备说明与参数摘要。");
    }
}
