using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Paging;

public enum DevicePageState { Empty, Busy, Content, Error, Canceled }
public sealed record DeviceRow(string Id, string Name)
{ public override string ToString() => $"{Id} · {Name}"; }
public sealed record DevicePage(int PageIndex, int TotalCount, IReadOnlyList<DeviceRow> Rows);
public sealed record DevicePageRequest(int PageIndex, int PageSize, bool Empty, bool Fail);
public interface IDevicePageSource
{
    Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken cancellationToken);
}

/// <summary>UI-thread demo coordinator. Latest request wins even if a provider ignores cancellation.</summary>
public sealed class PagedDevicesViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDevicePageSource _source;
    private CancellationTokenSource? _request;
    private long _generation;
    private bool _active = true, _empty, _failNext;
    private int _pageIndex, _pageSize = 5, _totalCount, _requestedIndex;
    private DevicePageState _state = DevicePageState.Empty;
    private string _status = "等待加载设备。";
    private IReadOnlyList<DeviceRow> _rows = Array.Empty<DeviceRow>();
    public PagedDevicesViewModel(IDevicePageSource source)
    {
        _source = source;
        RequestCommand = new RelayCommand<int>(index => _ = LoadPageAsync(index));
        RetryCommand = new RelayCommand(() => _ = RetryAsync(), () => State == DevicePageState.Error);
    }
    public IRelayCommand<int> RequestCommand { get; }
    public IRelayCommand RetryCommand { get; }
    public int PageIndex { get => _pageIndex; private set => SetProperty(ref _pageIndex, value); }
    public int PageSize { get => _pageSize; private set { if (SetProperty(ref _pageSize, value)) { OnPropertyChanged(nameof(PageSizeSelection)); OnPropertyChanged(nameof(PageCount)); } } }
    public int PageSizeSelection { get => PageSize == 5 ? 0 : PageSize == 10 ? 1 : 2; set { if (value is < 0 or > 2) return; int size = value == 0 ? 5 : value == 1 ? 10 : 20; if (size != PageSize) _ = ChangePageSizeAsync(size); } }
    public int TotalCount { get => _totalCount; private set { if (SetProperty(ref _totalCount, value)) OnPropertyChanged(nameof(PageCount)); } }
    public int PageCount => TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);
    public IReadOnlyList<DeviceRow> Rows { get => _rows; private set => SetProperty(ref _rows, value); }
    public DevicePageState State { get => _state; private set { if (SetProperty(ref _state, value)) { OnPropertyChanged(nameof(IsBusy)); RetryCommand.NotifyCanExecuteChanged(); } } }
    public bool IsBusy => State == DevicePageState.Busy;
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public async Task LoadPageAsync(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (!_active) return;
        long generation = ++_generation;
        var previous = _request;
        var current = new CancellationTokenSource(); _request = current;
        previous?.Cancel();
        _requestedIndex = index;
        var request = new DevicePageRequest(index, PageSize, _empty, _failNext); _failNext = false;
        State = DevicePageState.Busy; Status = "正在读取设备页。";
        try
        {
            DevicePage page = await _source.LoadAsync(request, current.Token);
            if (generation != _generation || !_active || current.IsCancellationRequested) return;
            int count = page.TotalCount / request.PageSize + (page.TotalCount % request.PageSize == 0 ? 0 : 1);
            if (page.TotalCount < 0 || page.PageIndex < 0 || (count == 0 ? page.PageIndex != 0 || page.Rows.Count != 0 : page.PageIndex >= count)
                || page.Rows.Count > request.PageSize) throw new InvalidOperationException("分页数据不符合约定。");
            Rows = page.Rows; TotalCount = page.TotalCount; PageIndex = page.PageIndex;
            State = Rows.Count == 0 ? DevicePageState.Empty : DevicePageState.Content;
            Status = TotalCount == 0 ? "没有设备记录。" : $"已加载第 {PageIndex + 1} 页；每页 {PageSize} 条；共 {TotalCount} 条。";
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested)
        {
            if (generation == _generation && _active) { State = DevicePageState.Canceled; Status = "加载已取消。"; }
        }
        catch (Exception error)
        {
            if (generation == _generation && _active) { State = DevicePageState.Error; Status = error.Message; }
        }
        finally
        {
            if (ReferenceEquals(_request, current)) _request = null;
            current.Dispose();
        }
    }
    public Task ChangePageSizeAsync(int size)
    {
        if (size is not (5 or 10 or 20)) throw new ArgumentOutOfRangeException(nameof(size));
        PageSize = size; Rows = Array.Empty<DeviceRow>(); TotalCount = 0; PageIndex = 0;
        return LoadPageAsync(0);
    }
    public Task SelectDataAsync(bool empty)
    {
        _empty = empty; Rows = Array.Empty<DeviceRow>(); TotalCount = 0; PageIndex = 0;
        return LoadPageAsync(0);
    }
    public Task RetryAsync() => LoadPageAsync(_requestedIndex);
    public Task FailNextAsync() { _failNext = true; return LoadPageAsync(PageIndex); }
    public async Task RaceAsync()
    {
        _empty = false;
        if (PageSize != 5) await ChangePageSizeAsync(5);
        var first = LoadPageAsync(1);
        var latest = LoadPageAsync(2);
        await Task.WhenAll(first, latest);
    }
    public void Activate(DfuiNavigationContext context)
    {
        _active = true;
        if (State is DevicePageState.Empty or DevicePageState.Canceled) _ = LoadPageAsync(PageIndex);
    }
    public void Deactivate(DfuiNavigationContext context)
    {
        _active = false; ++_generation;
        _request?.Cancel();
        if (IsBusy) { State = DevicePageState.Canceled; Status = "离开页面，加载已取消。"; }
    }
}

/// <summary>Demo-only local source. The slow second page deliberately ignores cancellation to exercise latest-wins behavior.</summary>
public sealed class DemoDevicePageSource : IDevicePageSource
{
    public async Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(request.PageIndex == 1 ? 1000 : 250, request.PageIndex == 1 ? CancellationToken.None : cancellationToken);
        if (request.Fail) throw new IOException("模拟设备读取失败，请重试。");
        int total = request.Empty ? 0 : 23;
        int count = total / request.PageSize + (total % request.PageSize == 0 ? 0 : 1);
        int index = count == 0 ? 0 : Math.Min(request.PageIndex, count - 1);
        var rows = Enumerable.Range(index * request.PageSize + 1, Math.Min(request.PageSize, total - index * request.PageSize))
            .Select(i => new DeviceRow($"ST-{i:00}", $"装配工位 {i:00}")).ToArray();
        return new(index, total, rows);
    }
}
