using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.DataLists;
public sealed record DeviceListRow(string Id, string Name, string Area)
{ public override string ToString() => $"{Id} · {Name} · {Area}"; }
public sealed record DeviceListQuery(string Filter, bool Descending, int PageIndex, int PageSize, bool Fail = false, string SortKey = "Id");
public sealed record DeviceListPage(int PageIndex, int TotalCount, IReadOnlyList<DeviceListRow> Rows);
public interface IDeviceListSource { Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken cancellationToken); }

/// <summary>UI-thread example: query state and stable selection belong to the application, not the list control.</summary>
public sealed class DeviceListViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDeviceListSource _source;
    private CancellationTokenSource? _request;
    private long _generation;
    private bool _active = true, _descending, _applying;
    private string _sortKey = "Id";
    private string _filter = "", _status = "等待设备查询。";
    private int _pageIndex, _pageSize = 25, _totalCount, _requestedIndex;
    private string? _selectedId;
    private DeviceListRow? _selectedRow;
    private IReadOnlyList<DeviceListRow> _rows = Array.Empty<DeviceListRow>();
    private DevicePageState _state = DevicePageState.Empty;
    public DeviceListViewModel(IDeviceListSource source)
    {
        _source = source;
        RequestCommand = new RelayCommand<int>(index => _ = LoadAsync(index));
        ApplyCommand = new RelayCommand(() => _ = LoadAsync(0));
        RetryCommand = new RelayCommand(() => _ = RetryAsync(), () => State == DevicePageState.Error);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
    }
    public IRelayCommand<int> RequestCommand { get; }
    public IRelayCommand ApplyCommand { get; }
    public IRelayCommand RetryCommand { get; }
    public IRelayCommand ClearSelectionCommand { get; }
    public string Filter { get => _filter; set => SetProperty(ref _filter, value); }
    public string SortKey => _sortKey;
    public bool SortDescending => _descending;
    public int SortSelection { get => _descending ? 1 : 0; set { if (value is 0 or 1 && value != SortSelection) _ = ChangeSortAsync(value == 1); } }
    public int SizeSelection { get => PageSize == 25 ? 0 : PageSize == 100 ? 1 : 2; set { if (value is >= 0 and <= 2 && value != SizeSelection) _ = ChangeSizeAsync(value == 0 ? 25 : value == 1 ? 100 : 10000); } }
    public int PageIndex { get => _pageIndex; private set => SetProperty(ref _pageIndex, value); }
    public int PageSize { get => _pageSize; private set { if (SetProperty(ref _pageSize, value)) { OnPropertyChanged(nameof(SizeSelection)); OnPropertyChanged(nameof(PageCount)); } } }
    public int TotalCount { get => _totalCount; private set { if (SetProperty(ref _totalCount, value)) OnPropertyChanged(nameof(PageCount)); } }
    public int PageCount => TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);
    public IReadOnlyList<DeviceListRow> Rows { get => _rows; private set => SetProperty(ref _rows, value); }
    public DevicePageState State { get => _state; private set { if (SetProperty(ref _state, value)) { OnPropertyChanged(nameof(IsBusy)); RetryCommand.NotifyCanExecuteChanged(); } } }
    public bool IsBusy => State == DevicePageState.Busy;
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public string SelectionLabel => _selectedId is null ? "未选择设备" : "已选择：" + _selectedId + (SelectedRow is null ? "（当前页不可见）" : "");
    public DeviceListRow? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (_applying) return;
            // A transient native null during source replacement must not erase the retained key.
            // This example uses the explicit Clear button to clear a visible selection.
            if (value is null && Rows.Any(row => row.Id == _selectedId)) { OnPropertyChanged(); return; }
            if (value is not null && !Rows.Any(row => ReferenceEquals(row, value))) return;
            _selectedRow = value;
            if (value is not null) _selectedId = value.Id;
            OnPropertyChanged(); OnPropertyChanged(nameof(SelectionLabel));
        }
    }
    public void ClearSelection()
    { _selectedId = null; _selectedRow = null; OnPropertyChanged(nameof(SelectedRow)); OnPropertyChanged(nameof(SelectionLabel)); }
    public async Task LoadAsync(int index, bool fail = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (!_active) return;
        long generation = ++_generation;
        var previous = _request; var current = new CancellationTokenSource(); _request = current; previous?.Cancel();
        _requestedIndex = index;
        var query = new DeviceListQuery(Filter.Trim(), _descending, index, PageSize, fail, _sortKey);
        State = DevicePageState.Busy; Status = "正在查询设备。";
        try
        {
            var page = await _source.QueryAsync(query, current.Token);
            if (generation != _generation || !_active || current.IsCancellationRequested) return;
            int count = page.TotalCount / query.PageSize + (page.TotalCount % query.PageSize == 0 ? 0 : 1);
            if (page.TotalCount < 0 || page.PageIndex < 0 || (count == 0 ? page.PageIndex != 0 || page.Rows.Count != 0 : page.PageIndex >= count) || page.Rows.Count > query.PageSize)
                throw new InvalidOperationException("设备列表查询返回了无效页面。");
            _applying = true;
            try
            {
                Rows = page.Rows; TotalCount = page.TotalCount; PageIndex = page.PageIndex;
                _selectedRow = Rows.FirstOrDefault(row => row.Id == _selectedId);
                OnPropertyChanged(nameof(SelectedRow)); OnPropertyChanged(nameof(SelectionLabel));
            }
            finally { _applying = false; }
            State = Rows.Count == 0 ? DevicePageState.Empty : DevicePageState.Content;
            Status = $"共 {TotalCount} 条；当前 {Rows.Count} 条；第 {(PageCount == 0 ? 0 : PageIndex + 1)} 页。";
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested)
        { if (generation == _generation && _active) { State = DevicePageState.Canceled; Status = "查询已取消。"; } }
        catch (Exception error)
        { if (generation == _generation && _active) { State = DevicePageState.Error; Status = error.Message; } }
        finally { if (ReferenceEquals(_request, current)) _request = null; current.Dispose(); }
    }
    public Task RetryAsync() => LoadAsync(_requestedIndex);
    public Task ChangeSortAsync(bool descending)
    => ChangeColumnSortAsync("Id", descending);
    public Task ChangeColumnSortAsync(string key, bool descending)
    {
        if (key is not ("Id" or "Name" or "Area")) throw new ArgumentOutOfRangeException(nameof(key));
        _sortKey = key; _descending = descending; OnPropertyChanged(nameof(SortKey)); OnPropertyChanged(nameof(SortDescending)); OnPropertyChanged(nameof(SortSelection)); return LoadAsync(0);
    }
    public Task ChangeSizeAsync(int size)
    {
        if (size is not (25 or 100 or 10000)) throw new ArgumentOutOfRangeException(nameof(size));
        PageSize = size; return LoadAsync(0);
    }
    public void Activate(DfuiNavigationContext context)
    { _active = true; if (State is DevicePageState.Empty or DevicePageState.Canceled) _ = LoadAsync(PageIndex); }
    public void Deactivate(DfuiNavigationContext context)
    { _active = false; ++_generation; _request?.Cancel(); if (IsBusy) { State = DevicePageState.Canceled; Status = "离开页面，查询已取消。"; } }
}

/// <summary>Demo-only in-memory catalog; filtering/sorting run away from the UI thread.</summary>
public sealed class DemoDeviceListSource : IDeviceListSource
{
    private readonly DeviceListRow[] _rows = Enumerable.Range(1, 10000).Select(i => new DeviceListRow($"ST-{i:00000}", $"装配设备 {i:00000}", $"产线 {i % 4 + 1}")).ToArray();
    public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token) => Task.Run(async () =>
    {
        await Task.Delay(150, token);
        if (query.Fail) throw new IOException("模拟设备列表查询失败，请重试。");
        var filtered = _rows.Where(row => row.Id.Contains(query.Filter, StringComparison.OrdinalIgnoreCase) || row.Name.Contains(query.Filter, StringComparison.OrdinalIgnoreCase) || row.Area.Contains(query.Filter, StringComparison.OrdinalIgnoreCase));
        Func<DeviceListRow, string> key = query.SortKey switch { "Id" => row => row.Id, "Name" => row => row.Name, "Area" => row => row.Area, _ => throw new ArgumentOutOfRangeException(nameof(query.SortKey)) };
        var sorted = (query.Descending ? filtered.OrderByDescending(key, StringComparer.Ordinal) : filtered.OrderBy(key, StringComparer.Ordinal)).ThenBy(row => row.Id, StringComparer.Ordinal).ToArray();
        int count = sorted.Length / query.PageSize + (sorted.Length % query.PageSize == 0 ? 0 : 1);
        int index = count == 0 ? 0 : Math.Min(query.PageIndex, count - 1);
        return new DeviceListPage(index, sorted.Length, sorted.Skip(index * query.PageSize).Take(query.PageSize).Select(row => row with { }).ToArray());
    }, token);
}
