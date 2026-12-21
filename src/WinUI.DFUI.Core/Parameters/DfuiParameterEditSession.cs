// ============================================================================
// 文件名称 / File Name   : DfuiParameterEditSession.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ParameterEditSession 中的参数编辑、校验与提交。
//                          Handles parameter editing, validation and submission in ParameterEditSession.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterEditSession 的数据边界。
//                          Coordinates data exchanged with ParameterEditSession in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XamlBindable = Microsoft.UI.Xaml.Data.BindableAttribute;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 处理 ParameterEditSession 中的参数编辑、校验与提交。
/// <para>Owning-UI-context projection. Adapters must not invoke UI callbacks. Call RefreshAccess on the UI dispatcher when authorization changes. At most one device request is in flight; an ignored cancellation never permits a concurrent readback or second write.</para>
/// </summary>
[XamlBindable]
public sealed class DfuiParameterEditSession : ObservableObject, IDisposable
{
    private readonly IDfuiParameterAdapter _adapter;
    private readonly Func<bool> _canWrite;
    private readonly Func<string> _actor;
    private readonly ObservableCollection<DfuiParameterDraft> _rows = [];
    private readonly ObservableCollection<DfuiParameterIssue> _errors = [];
    private DfuiParameterSnapshot? _baseline;
    private CancellationTokenSource? _request;
    private long _generation;
    private bool _active = true, _busy, _writing, _dispatched, _needsReadback, _disposed;
    private DfuiParameterEditState _state;
    private string _status = ParameterText.Get("Prompt");
    /// <summary>
    /// 为 DfuiParameterEditSession 绑定本次使用的依赖与初始条件（adapter, deviceId, canWrite, actor）。
    /// <para>Initializes DfuiParameterEditSession with the supplied adapter, deviceId, canWrite, actor context.</para>
    /// </summary>
    /// <param name="adapter">负责将参数编辑请求转换为后端读写操作。不可为空。 / Maps parameter editing requests to backend reads and writes. Required.</param>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="canWrite">本次调用使用的 canWrite 委托，由调用方提供。不可为空。 / Caller-provided delegate for can write. Required.</param>
    /// <param name="actor">本次调用使用的 actor 委托，由调用方提供。不可为空。 / Caller-provided delegate for actor. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiParameterEditSession(IDfuiParameterAdapter adapter, string deviceId, Func<bool> canWrite, Func<string> actor)
    {
        ArgumentNullException.ThrowIfNull(adapter); ArgumentNullException.ThrowIfNull(canWrite); ArgumentNullException.ThrowIfNull(actor);
        _adapter = adapter; DeviceId = ParameterGuard.Text(deviceId, 128); _canWrite = canWrite; _actor = actor;
        Rows = new(_rows); Errors = new(_errors);
        ReadCommand = new AsyncRelayCommand(() => ReadAsync(), () => CanRead);
        DiscardAndReadCommand = new AsyncRelayCommand(() => ReadAsync(true), () => CanRead);
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => CanSave);
        ResetCommand = new RelayCommand(ResetDraft, () => !_disposed && _active && !_busy && IsDirty);
        CancelCommand = new RelayCommand(CancelPending, () => !_disposed && _busy);
    }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 由当前实例的 <c>_baseline</c> 计算，读取时以 DfuiParameterEditSession 的状态为准。
    /// <para>Derived from <c>_baseline</c> in the current DfuiParameterEditSession context.</para>
    /// </summary>
    public DfuiParameterSnapshot? Baseline => _baseline;
    /// <summary>
    /// 供 DfuiParameterEditSession 处理参数编辑、校验与提交时使用的 Rows，按 ReadOnlyObservableCollection&lt;DfuiParameterDraft&gt; 契约传递。
    /// <para>Carries rows as ReadOnlyObservableCollection&lt;DfuiParameterDraft&gt; for parameter editing, validation and submission in DfuiParameterEditSession.</para>
    /// </summary>
    public ReadOnlyObservableCollection<DfuiParameterDraft> Rows { get; }
    /// <summary>
    /// 供 DfuiParameterEditSession 处理参数编辑、校验与提交时使用的 Errors，按 ReadOnlyObservableCollection&lt;DfuiParameterIssue&gt; 契约传递。
    /// <para>Carries errors as ReadOnlyObservableCollection&lt;DfuiParameterIssue&gt; for parameter editing, validation and submission in DfuiParameterEditSession.</para>
    /// </summary>
    public ReadOnlyObservableCollection<DfuiParameterIssue> Errors { get; }
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public DfuiParameterEditState State => _state;
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status => _status;
    /// <summary>
    /// 标示工作尚在进行，供界面抑制重复操作。
    /// <para>Indicates pending work so the UI can suppress duplicate actions.</para>
    /// </summary>
    public bool IsBusy => _busy;
    /// <summary>
    /// 供 DfuiParameterEditSession 在处理 Has Errors 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has errors in DfuiParameterEditSession. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasErrors => _errors.Count != 0;
    /// <summary>
    /// 供 DfuiParameterEditSession 在处理 Needs Readback 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for needs readback in DfuiParameterEditSession. Re-evaluate after a state change.</para>
    /// </summary>
    public bool NeedsReadback => _needsReadback;
    /// <summary>
    /// 供 DfuiParameterEditSession 在处理 Has Write Access 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has write access in DfuiParameterEditSession. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasWriteAccess { get { try { return !_disposed && _canWrite(); } catch { return false; } } }
    /// <summary>
    /// 供 DfuiParameterEditSession 在处理 Can Read 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can read in DfuiParameterEditSession. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanRead => !_disposed && _active && !_busy;
    /// <summary>
    /// 供 DfuiParameterEditSession 在处理 Can Save 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can save in DfuiParameterEditSession. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanSave => CanRead && !_needsReadback && _baseline is not null && HasWriteAccess && IsDirty;
    /// <summary>
    /// 控制 Is Dirty 对应的交互分支，模板使用当前有效值。
    /// <para>Selects the is dirty behavior using the effective template value.</para>
    /// </summary>
    public bool IsDirty => _baseline is not null && _rows.Any(row => !row.TryGetValue(out var value, out _) || !value!.Equals(_baseline.Values[row.Definition.Key]));
    /// <summary>
    /// 将 DfuiParameterEditSession 的 Read 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Read through the command bound to DfuiParameterEditSession. Check availability before invocation.</para>
    /// </summary>
    public IAsyncRelayCommand ReadCommand { get; }
    /// <summary>
    /// 将 DfuiParameterEditSession 的 Discard And Read 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Discard And Read through the command bound to DfuiParameterEditSession. Check availability before invocation.</para>
    /// </summary>
    public IAsyncRelayCommand DiscardAndReadCommand { get; }
    /// <summary>
    /// 将 DfuiParameterEditSession 的 Save 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Save through the command bound to DfuiParameterEditSession. Check availability before invocation.</para>
    /// </summary>
    public IAsyncRelayCommand SaveCommand { get; }
    /// <summary>
    /// 将 DfuiParameterEditSession 的 Reset 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Reset through the command bound to DfuiParameterEditSession. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand ResetCommand { get; }
    /// <summary>
    /// 将 DfuiParameterEditSession 的 Cancel 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Cancel through the command bound to DfuiParameterEditSession. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand CancelCommand { get; }
    /// <summary>
    /// DfuiParameterEditSession 处理 Refresh Access 时使用 Notify，结果受本次调用上下文约束。
    /// <para>Uses Notify in the DfuiParameterEditSession path for refresh access.</para>
    /// </summary>
    public void RefreshAccess() => Notify();
    private void Notify()
    {
        if (_disposed) return;
        foreach (var row in _rows) row.CanEdit = _active && !_busy && HasWriteAccess && !row.Definition.IsReadOnly;
        foreach (string property in new[] { nameof(Baseline), nameof(State), nameof(Status), nameof(IsBusy), nameof(HasErrors), nameof(NeedsReadback), nameof(HasWriteAccess), nameof(CanRead), nameof(CanSave), nameof(IsDirty) }) OnPropertyChanged(property);
        ReadCommand.NotifyCanExecuteChanged(); DiscardAndReadCommand.NotifyCanExecuteChanged(); SaveCommand.NotifyCanExecuteChanged(); ResetCommand.NotifyCanExecuteChanged(); CancelCommand.NotifyCanExecuteChanged();
    }
    private void Set(DfuiParameterEditState state, string text) { _state = state; _status = text; Notify(); }
    private void ClearErrors() { _errors.Clear(); foreach (var row in _rows) row.Error = ""; }
    private void Replace(DfuiParameterSnapshot snapshot)
    {
        foreach (var row in _rows) row.PropertyChanged -= Edited;
        _rows.Clear(); _baseline = snapshot;
        foreach (var definition in snapshot.Definitions)
        {
            var row = new DfuiParameterDraft(definition, snapshot.Values[definition.Key]); _rows.Add(row); row.PropertyChanged += Edited;
        }
        ClearErrors();
    }
    private void Edited(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is not (nameof(DfuiParameterDraft.Text) or nameof(DfuiParameterDraft.BooleanValue) or nameof(DfuiParameterDraft.ChoiceKey))) return;
        ++_generation; if (_busy) CancelPending();
        ClearErrors(); if (!_needsReadback) Set(DfuiParameterEditState.Idle, ParameterText.Get("DraftChanged")); else Notify();
    }
    private bool Current(long generation, CancellationTokenSource request) => !_disposed && _active && generation == _generation && !request.IsCancellationRequested;
    private CancellationTokenSource Begin(bool writing)
    { var request = new CancellationTokenSource(); _request = request; _busy = true; _writing = writing; _dispatched = false; ++_generation; return request; }
    private void Finish(CancellationTokenSource request)
    { if (ReferenceEquals(_request, request)) { _request = null; _busy = false; _writing = false; _dispatched = false; } request.Dispose(); Notify(); }
    private void VerifySnapshot(DfuiParameterSnapshot snapshot)
    {
        if (snapshot.DeviceId != DeviceId || (_baseline is not null && snapshot.Revision < _baseline.Revision))
            throw new InvalidDataException("Device identity or source revision moved backwards.");
        if (_baseline is {} old && snapshot.Revision == old.Revision)
        {
            if (snapshot.Values.Count != old.Values.Count || old.Values.Any(p => !snapshot.Values.TryGetValue(p.Key,out var value) || !p.Value.Equals(value)))
                throw new InvalidDataException("Device values changed without a new source revision.");
            foreach (var before in old.Definitions)
            {
                var after = snapshot.Definitions.Single(d => d.Key == before.Key);
                if (before.Kind != after.Kind || before.Unit != after.Unit || before.IsReadOnly != after.IsReadOnly || before.Minimum != after.Minimum || before.Maximum != after.Maximum || before.Step != after.Step || !before.Options.Select(x=>x.Key).SequenceEqual(after.Options.Select(x=>x.Key)))
                    throw new InvalidDataException("Device schema changed without a new source revision.");
            }
        }
    }
    /// <summary>
    /// 在 DfuiParameterEditSession 中执行 Read，等待 ReadAsync 返回后再继续后续处理。
    /// <para>Coordinates read in DfuiParameterEditSession, awaiting ReadAsync before continuing.</para>
    /// </summary>
    /// <param name="discardDraft">传给 ReadAsync 的 bool 输入。省略时为 <c>false</c>。 / bool input to ReadAsync. Defaults to <c>false</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task ReadAsync(bool discardDraft = false)
    {
        if (!CanRead) return;
        if (IsDirty && !discardDraft) { Set(DfuiParameterEditState.Error, ParameterText.Get("RetainDraft")); return; }
        var request = Begin(false); long generation = _generation; Set(DfuiParameterEditState.Reading, ParameterText.Get("Reading"));
        try
        {
            if (!Current(generation, request)) return;
            var snapshot = await _adapter.ReadAsync(DeviceId, request.Token).ConfigureAwait(true);
            if (!Current(generation, request)) return;
            VerifySnapshot(snapshot); Replace(snapshot); _needsReadback = false; Set(DfuiParameterEditState.Idle, ParameterText.Format("ReadRevision", snapshot.Revision));
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error) { if (Current(generation, request)) Set(DfuiParameterEditState.Error, ParameterText.Format("ReadFailed", error.Message)); }
        finally { Finish(request); }
    }
    /// <summary>
    /// 在 DfuiParameterEditSession 中执行 Save，等待 WriteAsync 返回后再继续后续处理。
    /// <para>Coordinates save in DfuiParameterEditSession, awaiting WriteAsync before continuing.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.InvalidDataException">不满足调用要求，触发条件包括 <c>snapshot.Revision &lt;= payload.ExpectedRevision</c>, <c>after is null || before.Kind != after.Kind || before.Unit != after.Unit</c>。 / Rejected when a guard holds, including <c>snapshot.Revision &lt;= payload.ExpectedRevision</c>, <c>after is null || before.Kind != after.Kind || before.Unit != after.Unit</c>.</exception>
    public async Task SaveAsync()
    {
        if (!CanSave) { RefreshAccess(); return; }
        long draftGeneration = _generation;
        ClearErrors(); var changes = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var row in _rows)
        {
            if (!row.TryGetValue(out var value, out var error)) { row.Error = error; _errors.Add(new(row.Definition.Key, row.Definition.Label + ": " + error)); }
            else if (!value!.Equals(_baseline!.Values[row.Definition.Key]))
            {
                if (row.Definition.IsReadOnly) { row.Error = ParameterText.Get("ReadOnlyField"); _errors.Add(new(row.Definition.Key, row.Error)); }
                else changes.Add(row.Definition.Key, value);
            }
        }
        if (_errors.Count != 0) { Set(DfuiParameterEditState.Error, ParameterText.Get("CorrectErrors")); return; }
        if (changes.Count == 0) return;
        DfuiParameterWriteRequest payload;
        try { if (!HasWriteAccess) { RefreshAccess(); return; } payload = new(DeviceId, _baseline!.Revision, Guid.NewGuid(), _actor(), changes); }
        catch (Exception error) { Set(DfuiParameterEditState.Error, ParameterText.Format("NotDispatched", error.Message)); return; }
        if (_disposed || !_active || _generation != draftGeneration) return;
        var request = Begin(true); long generation = _generation; Set(DfuiParameterEditState.Saving, ParameterText.Get("Waiting"));
        try
        {
            if (!Current(generation, request)) return;
            bool authorized = HasWriteAccess;
            if (!Current(generation, request)) return;
            if (!authorized) { Set(DfuiParameterEditState.Error, ParameterText.Get("PermissionChanged")); return; }
            _dispatched = true;
            var result = await _adapter.WriteAsync(payload, request.Token).ConfigureAwait(true);
            if (!Current(generation, request)) return;
            switch (result.Status)
            {
                case DfuiParameterWriteStatus.Applied:
                    var snapshot = result.Snapshot!; VerifySnapshot(snapshot);
                    if (snapshot.Revision <= payload.ExpectedRevision) throw new InvalidDataException("Applied confirmation did not advance the device revision.");
                    foreach (var key in payload.Changes.Keys)
                    {
                        var before = _baseline!.Definitions.Single(d => d.Key == key);
                        var after = snapshot.Definitions.SingleOrDefault(d => d.Key == key);
                        if (after is null || before.Kind != after.Kind || before.Unit != after.Unit) throw new InvalidDataException("Applied confirmation omitted or changed a submitted field.");
                    }
                    Replace(snapshot); _needsReadback = false; Set(DfuiParameterEditState.Applied, ParameterText.Format("Confirmed", snapshot.Revision)); break;
                case DfuiParameterWriteStatus.Rejected:
                    Set(DfuiParameterEditState.Error, ParameterText.Format("Rejected", result.Message)); break;
                case DfuiParameterWriteStatus.Conflict:
                    _needsReadback = true; Set(DfuiParameterEditState.Conflict, ParameterText.Format("Conflict", result.Message)); break;
                default:
                    _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, ParameterText.Format("Unconfirmed", result.Message)); break;
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error)
        { if (Current(generation, request)) { _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, ParameterText.Format("OutcomeUnknown", error.Message)); } }
        finally { Finish(request); }
    }
    /// <summary>
    /// DfuiParameterEditSession 处理 Reset Draft 时使用 Replace，结果受本次调用上下文约束。
    /// <para>Uses Replace in the DfuiParameterEditSession path for reset draft.</para>
    /// </summary>
    public void ResetDraft()
    {
        if (_disposed || !_active || _busy || _baseline is null) return;
        Replace(_baseline); Set(_needsReadback ? DfuiParameterEditState.Unconfirmed : DfuiParameterEditState.Idle,
            _needsReadback ? ParameterText.Get("RestoreNeedsRead") : ParameterText.Get("Restored"));
    }
    /// <summary>
    /// DfuiParameterEditSession 处理 Cancel Pending 时使用 Set，结果受本次调用上下文约束。
    /// <para>Uses Set in the DfuiParameterEditSession path for cancel pending.</para>
    /// </summary>
    public void CancelPending()
    {
        if (_disposed || !_busy) return;
        ++_generation;
        if (_writing && _dispatched) { _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, ParameterText.Get("CancelSent")); }
        else Set(DfuiParameterEditState.Idle, _writing ? ParameterText.Get("CancelBeforeDispatch") : ParameterText.Get("CancelRead"));
        _request?.Cancel();
    }
    /// <summary>
    /// DfuiParameterEditSession 处理 Set Active 时使用 CancelPending，结果受本次调用上下文约束。
    /// <para>Uses CancelPending in the DfuiParameterEditSession path for set active.</para>
    /// </summary>
    /// <param name="active">传给 SetActive 的 bool 输入。 / bool input to SetActive.</param>
    public void SetActive(bool active)
    { if (_disposed) return; if (!active) CancelPending(); _active = active; Notify(); }
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_disposed) return; CancelPending(); _disposed = true; _active = false;
        foreach (var row in _rows) row.PropertyChanged -= Edited;
        // The owning asynchronous call observes eventual exceptions and disposes its own token source.
    }
}
