// ============================================================================
// 文件名称 / File Name   : PagedDevicesViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Paging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Paging 中组织 PagedDevicesViewModel 的界面状态和数据绑定。
//                          Coordinates view state and data binding for PagedDevicesViewModel in Paging.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PagedDevicesViewModel。
//                          Map view data and interaction results to PagedDevicesViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Paging;

/// <summary>
/// 在 Paging 中组织 PagedDevicesViewModel 的界面状态和数据绑定。
/// <para>UI-thread demo coordinator. Latest request wins even if a provider ignores cancellation.</para>
/// </summary>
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
    /// <summary>
    /// 为 PagedDevicesViewModel 绑定本次使用的依赖与初始条件（source）。
    /// <para>Initializes PagedDevicesViewModel with the supplied source context.</para>
    /// </summary>
    /// <param name="source">传给 PagedDevicesViewModel 的 IDevicePageSource 输入。 / IDevicePageSource input to PagedDevicesViewModel.</param>
    public PagedDevicesViewModel(IDevicePageSource source)
    {
        _source = source;
        RequestCommand = new RelayCommand<int>(index => _ = LoadPageAsync(index));
        RetryCommand = new RelayCommand(() => _ = RetryAsync(), () => State == DevicePageState.Error);
    }
    /// <summary>
    /// 将 PagedDevicesViewModel 的 Request 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Request through the command bound to PagedDevicesViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand<int> RequestCommand { get; }
    /// <summary>
    /// 将 PagedDevicesViewModel 的 Retry 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Retry through the command bound to PagedDevicesViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand RetryCommand { get; }
    /// <summary>
    /// 当前分页位置，集合变化后需要重新校验。
    /// <para>Current page position to recheck after collection changes.</para>
    /// </summary>
    public int PageIndex { get => _pageIndex; private set => SetProperty(ref _pageIndex, value); }
    /// <summary>
    /// 单页最多容纳的项目数。
    /// <para>Maximum number of entries per page.</para>
    /// </summary>
    public int PageSize { get => _pageSize; private set { if (SetProperty(ref _pageSize, value)) { OnPropertyChanged(nameof(PageSizeSelection)); OnPropertyChanged(nameof(PageCount)); } } }
    /// <summary>
    /// 供 PagedDevicesViewModel 处理组件调用与数据传递时使用的 PageSizeSelection，按 int 契约传递。
    /// <para>Carries page size selection as int for component calls and data flow in PagedDevicesViewModel.</para>
    /// </summary>
    public int PageSizeSelection { get => PageSize == 5 ? 0 : PageSize == 10 ? 1 : 2; set { if (value is < 0 or > 2) return; int size = value == 0 ? 5 : value == 1 ? 10 : 20; if (size != PageSize) _ = ChangePageSizeAsync(size); } }
    /// <summary>
    /// 供 PagedDevicesViewModel 核对 Total Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed total count in PagedDevicesViewModel. Read again after concurrent updates.</para>
    /// </summary>
    public int TotalCount { get => _totalCount; private set { if (SetProperty(ref _totalCount, value)) OnPropertyChanged(nameof(PageCount)); } }
    /// <summary>
    /// 供 PagedDevicesViewModel 核对 Page Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed page count in PagedDevicesViewModel. Read again after concurrent updates.</para>
    /// </summary>
    public int PageCount => TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);
    /// <summary>
    /// 由当前实例的 <c>_rows; private set =&gt; SetProperty(ref _rows, value); }</c> 计算，读取时以 PagedDevicesViewModel 的状态为准。
    /// <para>Derived from <c>_rows; private set =&gt; SetProperty(ref _rows, value); }</c> in the current PagedDevicesViewModel context.</para>
    /// </summary>
    public IReadOnlyList<DeviceRow> Rows { get => _rows; private set => SetProperty(ref _rows, value); }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public DevicePageState State { get => _state; private set { if (SetProperty(ref _state, value)) { OnPropertyChanged(nameof(IsBusy)); RetryCommand.NotifyCanExecuteChanged(); } } }
    /// <summary>
    /// 标示工作尚在进行，供界面抑制重复操作。
    /// <para>Indicates pending work so the UI can suppress duplicate actions.</para>
    /// </summary>
    public bool IsBusy => State == DevicePageState.Busy;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    /// <summary>
    /// 在 PagedDevicesViewModel 中执行 Load Page，等待 LoadAsync 返回后再继续后续处理。
    /// <para>Coordinates load page in PagedDevicesViewModel, awaiting LoadAsync before continuing.</para>
    /// </summary>
    /// <param name="index">当前集合内的位置，使用前需核对范围。 / Position within the current collection bounds.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 LoadPageAsync 所要求的操作。 / The current state prevents completion of load page async.</exception>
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
    /// <summary>
    /// 在 PagedDevicesViewModel 中调度 Change Page Size，调用方需要观察异步结果及异常。
    /// <para>Coordinates change page size in PagedDevicesViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="size">用于初始化 PageSize 的 int 值。 / int value used to initialize PageSize.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>size is not (5 or 10 or 20)</c>。 / Rejected when a guard holds, including <c>size is not (5 or 10 or 20)</c>.</exception>
    public Task ChangePageSizeAsync(int size)
    {
        if (size is not (5 or 10 or 20)) throw new ArgumentOutOfRangeException(nameof(size));
        PageSize = size; Rows = Array.Empty<DeviceRow>(); TotalCount = 0; PageIndex = 0;
        return LoadPageAsync(0);
    }
    /// <summary>
    /// 在 PagedDevicesViewModel 中调度 Select Data，调用方需要观察异步结果及异常。
    /// <para>Coordinates select data in PagedDevicesViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="empty">传给 SelectDataAsync 的 bool 输入。 / bool input to SelectDataAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task SelectDataAsync(bool empty)
    {
        _empty = empty; Rows = Array.Empty<DeviceRow>(); TotalCount = 0; PageIndex = 0;
        return LoadPageAsync(0);
    }
    /// <summary>
    /// 在 PagedDevicesViewModel 中调度 Retry，调用方需要观察异步结果及异常。
    /// <para>Coordinates retry in PagedDevicesViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task RetryAsync() => LoadPageAsync(_requestedIndex);
    /// <summary>
    /// 在 PagedDevicesViewModel 中调度 Fail Next，调用方需要观察异步结果及异常。
    /// <para>Coordinates fail next in PagedDevicesViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task FailNextAsync() { _failNext = true; return LoadPageAsync(PageIndex); }
    /// <summary>
    /// 在 PagedDevicesViewModel 中执行 Race，等待 ChangePageSizeAsync 返回后再继续后续处理。
    /// <para>Coordinates race in PagedDevicesViewModel, awaiting ChangePageSizeAsync before continuing.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task RaceAsync()
    {
        _empty = false;
        if (PageSize != 5) await ChangePageSizeAsync(5);
        var first = LoadPageAsync(1);
        var latest = LoadPageAsync(2);
        // [AI-Note] 等待所有在途任务退出，避免只观察首个完成项。
        // [AI-Note] Observe all pending tasks rather than just the first completion.
        await Task.WhenAll(first, latest);
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    {
        _active = true;
        if (State is DevicePageState.Empty or DevicePageState.Canceled) _ = LoadPageAsync(PageIndex);
    }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)
    {
        _active = false; ++_generation;
        _request?.Cancel();
        if (IsBusy) { State = DevicePageState.Canceled; Status = "离开页面，加载已取消。"; }
    }
}
