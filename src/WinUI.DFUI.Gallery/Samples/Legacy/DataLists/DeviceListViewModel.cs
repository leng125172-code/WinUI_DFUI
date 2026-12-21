// ============================================================================
// 文件名称 / File Name   : DeviceListViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.DataLists
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 DataLists 中组织 DeviceListViewModel 的列表数据与选择。
//                          Coordinates list data and selection for DeviceListViewModel in DataLists.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceListViewModel。
//                          Map view data and interaction results to DeviceListViewModel.
// 关键约束 / Constraints : 刷新集合后重新核对选中项，避免沿用失效下标。
//                          Recheck selection after collection changes instead of reusing stale indices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.DataLists;

/// <summary>
/// 在 DataLists 中组织 DeviceListViewModel 的列表数据与选择。
/// <para>UI-thread example: query state and stable selection belong to the application, not the list control.</para>
/// </summary>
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
    /// <summary>
    /// 为 DeviceListViewModel 绑定本次使用的依赖与初始条件（source）。
    /// <para>Initializes DeviceListViewModel with the supplied source context.</para>
    /// </summary>
    /// <param name="source">传给 DeviceListViewModel 的 IDeviceListSource 输入。 / IDeviceListSource input to DeviceListViewModel.</param>
    public DeviceListViewModel(IDeviceListSource source)
    {
        _source = source;
        RequestCommand = new RelayCommand<int>(index => _ = LoadAsync(index));
        ApplyCommand = new RelayCommand(() => _ = LoadAsync(0));
        RetryCommand = new RelayCommand(() => _ = RetryAsync(), () => State == DevicePageState.Error);
        ClearSelectionCommand = new RelayCommand(ClearSelection);
    }
    /// <summary>
    /// 将 DeviceListViewModel 的 Request 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Request through the command bound to DeviceListViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand<int> RequestCommand { get; }
    /// <summary>
    /// 将 DeviceListViewModel 的 Apply 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Apply through the command bound to DeviceListViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ApplyCommand { get; }
    /// <summary>
    /// 将 DeviceListViewModel 的 Retry 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Retry through the command bound to DeviceListViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand RetryCommand { get; }
    /// <summary>
    /// 将 DeviceListViewModel 的 Clear Selection 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Clear Selection through the command bound to DeviceListViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ClearSelectionCommand { get; }
    /// <summary>
    /// 由当前实例的 <c>_filter; set =&gt; SetProperty(ref _filter, value); }</c> 计算，读取时以 DeviceListViewModel 的状态为准。
    /// <para>Derived from <c>_filter; set =&gt; SetProperty(ref _filter, value); }</c> in the current DeviceListViewModel context.</para>
    /// </summary>
    public string Filter { get => _filter; set => SetProperty(ref _filter, value); }
    /// <summary>
    /// 用于在 DeviceListViewModel 范围内关联 Sort Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates sort key records within DeviceListViewModel independently of display text.</para>
    /// </summary>
    public string SortKey => _sortKey;
    /// <summary>
    /// 供 DeviceListViewModel 在处理 Sort Descending 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for sort descending in DeviceListViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool SortDescending => _descending;
    /// <summary>
    /// 供 DeviceListViewModel 处理列表数据与选择时使用的 SortSelection，按 int 契约传递。
    /// <para>Carries sort selection as int for list data and selection in DeviceListViewModel.</para>
    /// </summary>
    public int SortSelection { get => _descending ? 1 : 0; set { if (value is 0 or 1 && value != SortSelection) _ = ChangeSortAsync(value == 1); } }
    /// <summary>
    /// 供 DeviceListViewModel 处理列表数据与选择时使用的 SizeSelection，按 int 契约传递。
    /// <para>Carries size selection as int for list data and selection in DeviceListViewModel.</para>
    /// </summary>
    public int SizeSelection { get => PageSize == 25 ? 0 : PageSize == 100 ? 1 : 2; set { if (value is >= 0 and <= 2 && value != SizeSelection) _ = ChangeSizeAsync(value == 0 ? 25 : value == 1 ? 100 : 10000); } }
    /// <summary>
    /// 当前分页位置，集合变化后需要重新校验。
    /// <para>Current page position to recheck after collection changes.</para>
    /// </summary>
    public int PageIndex { get => _pageIndex; private set => SetProperty(ref _pageIndex, value); }
    /// <summary>
    /// 单页最多容纳的项目数。
    /// <para>Maximum number of entries per page.</para>
    /// </summary>
    public int PageSize { get => _pageSize; private set { if (SetProperty(ref _pageSize, value)) { OnPropertyChanged(nameof(SizeSelection)); OnPropertyChanged(nameof(PageCount)); } } }
    /// <summary>
    /// 供 DeviceListViewModel 核对 Total Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed total count in DeviceListViewModel. Read again after concurrent updates.</para>
    /// </summary>
    public int TotalCount { get => _totalCount; private set { if (SetProperty(ref _totalCount, value)) OnPropertyChanged(nameof(PageCount)); } }
    /// <summary>
    /// 供 DeviceListViewModel 核对 Page Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed page count in DeviceListViewModel. Read again after concurrent updates.</para>
    /// </summary>
    public int PageCount => TotalCount / PageSize + (TotalCount % PageSize == 0 ? 0 : 1);
    /// <summary>
    /// 由当前实例的 <c>_rows; private set =&gt; SetProperty(ref _rows, value); }</c> 计算，读取时以 DeviceListViewModel 的状态为准。
    /// <para>Derived from <c>_rows; private set =&gt; SetProperty(ref _rows, value); }</c> in the current DeviceListViewModel context.</para>
    /// </summary>
    public IReadOnlyList<DeviceListRow> Rows { get => _rows; private set => SetProperty(ref _rows, value); }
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
    /// 供 DeviceListViewModel 呈现 Selection Label，不作为持久化标识。
    /// <para>Presentation text for DeviceListViewModel selection label. Do not use it as a persisted key.</para>
    /// </summary>
    public string SelectionLabel => _selectedId is null ? "未选择设备" : "已选择：" + _selectedId + (SelectedRow is null ? "（当前页不可见）" : "");
    /// <summary>
    /// 供 DeviceListViewModel 处理列表数据与选择时使用的 SelectedRow，按 DeviceListRow? 契约传递。
    /// <para>Carries selected row as DeviceListRow? for list data and selection in DeviceListViewModel.</para>
    /// </summary>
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
    /// <summary>
    /// DeviceListViewModel 处理 Clear Selection 时使用 OnPropertyChanged，结果受本次调用上下文约束。
    /// <para>Uses OnPropertyChanged in the DeviceListViewModel path for clear selection.</para>
    /// </summary>
    public void ClearSelection()
    { _selectedId = null; _selectedRow = null; OnPropertyChanged(nameof(SelectedRow)); OnPropertyChanged(nameof(SelectionLabel)); }
    /// <summary>
    /// 在 DeviceListViewModel 中执行 Load，等待 QueryAsync 返回后再继续后续处理。
    /// <para>Coordinates load in DeviceListViewModel, awaiting QueryAsync before continuing.</para>
    /// </summary>
    /// <param name="index">当前集合内的位置，使用前需核对范围。 / Position within the current collection bounds.</param>
    /// <param name="fail">传给 LoadAsync 的 bool 输入。省略时为 <c>false</c>。 / bool input to LoadAsync. Defaults to <c>false</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 LoadAsync 所要求的操作。 / The current state prevents completion of load async.</exception>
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
    /// <summary>
    /// 在 DeviceListViewModel 中调度 Retry，调用方需要观察异步结果及异常。
    /// <para>Coordinates retry in DeviceListViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task RetryAsync() => LoadAsync(_requestedIndex);
    /// <summary>
    /// 在 DeviceListViewModel 中调度 Change Sort，调用方需要观察异步结果及异常。
    /// <para>Coordinates change sort in DeviceListViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="descending">传给 ChangeColumnSortAsync 的 bool 输入。 / bool input to ChangeColumnSortAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task ChangeSortAsync(bool descending)
    => ChangeColumnSortAsync("Id", descending);
    /// <summary>
    /// 在 DeviceListViewModel 中调度 Change Column Sort，调用方需要观察异步结果及异常。
    /// <para>Coordinates change column sort in DeviceListViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 ChangeColumnSortAsync 的 string 输入。 / string input to ChangeColumnSortAsync.</param>
    /// <param name="descending">传给 ChangeColumnSortAsync 的 bool 输入。 / bool input to ChangeColumnSortAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">ChangeColumnSortAsync 的输入不符合范围或格式要求。 / Invalid input range or format for ChangeColumnSortAsync.</exception>
    public Task ChangeColumnSortAsync(string key, bool descending)
    {
        if (key is not ("Id" or "Name" or "Area")) throw new ArgumentOutOfRangeException(nameof(key));
        _sortKey = key; _descending = descending; OnPropertyChanged(nameof(SortKey)); OnPropertyChanged(nameof(SortDescending)); OnPropertyChanged(nameof(SortSelection)); return LoadAsync(0);
    }
    /// <summary>
    /// 在 DeviceListViewModel 中调度 Change Size，调用方需要观察异步结果及异常。
    /// <para>Coordinates change size in DeviceListViewModel. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="size">用于初始化 PageSize 的 int 值。 / int value used to initialize PageSize.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>size is not (25 or 100 or 10000)</c>。 / Rejected when a guard holds, including <c>size is not (25 or 100 or 10000)</c>.</exception>
    public Task ChangeSizeAsync(int size)
    {
        if (size is not (25 or 100 or 10000)) throw new ArgumentOutOfRangeException(nameof(size));
        PageSize = size; return LoadAsync(0);
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context)
    { _active = true; if (State is DevicePageState.Empty or DevicePageState.Canceled) _ = LoadAsync(PageIndex); }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)
    { _active = false; ++_generation; _request?.Cancel(); if (IsBusy) { State = DevicePageState.Canceled; Status = "离开页面，查询已取消。"; } }
}
