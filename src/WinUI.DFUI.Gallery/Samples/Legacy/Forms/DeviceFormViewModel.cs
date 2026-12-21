// ============================================================================
// 文件名称 / File Name   : DeviceFormViewModel.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Forms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Forms 中组织 DeviceFormViewModel 的表单输入与校验。
//                          Coordinates form input and validation for DeviceFormViewModel in Forms.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceFormViewModel。
//                          Map view data and interaction results to DeviceFormViewModel.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Forms;

/// <summary>
/// 在 Forms 中组织 DeviceFormViewModel 的表单输入与校验。
/// <para>UI-thread example coordinator. Cancellation rejects late acknowledgements; backend commit semantics belong to the store.</para>
/// </summary>
public sealed class DeviceFormViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDeviceSettingsStore _store;
    private DeviceSettings _baseline = new("装配线 A", "LINE-A", 30);
    private string _name = "装配线 A", _code = "LINE-A", _interval = "30", _status = "修改设备信息后保存。";
    private FormSaveState _state;
    private bool _active = true, _restoring, _simulateFailure;
    private long _generation;
    private CancellationTokenSource? _request;
    /// <summary>
    /// 为 DeviceFormViewModel 绑定本次使用的依赖与初始条件（store）。
    /// <para>Initializes DeviceFormViewModel with the supplied store context.</para>
    /// </summary>
    /// <param name="store">传给 DeviceFormViewModel 的 IDeviceSettingsStore 输入。 / IDeviceSettingsStore input to DeviceFormViewModel.</param>
    public DeviceFormViewModel(IDeviceSettingsStore store)
    {
        _store = store;
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => CanSave);
        CancelCommand = new RelayCommand(Cancel, () => CanCancel);
    }
    /// <summary>
    /// 供 DeviceFormViewModel 呈现 Name，不作为持久化标识。
    /// <para>Presentation text for DeviceFormViewModel name. Do not use it as a persisted key.</para>
    /// </summary>
    public string Name { get => _name; set { if (SetProperty(ref _name, value)) Edited(); } }
    /// <summary>
    /// 用于在 DeviceFormViewModel 范围内关联 Code 对应的记录，不能以显示文本替代。
    /// <para>Correlates code records within DeviceFormViewModel independently of display text.</para>
    /// </summary>
    public string Code { get => _code; set { if (SetProperty(ref _code, value)) Edited(); } }
    /// <summary>
    /// 供 DeviceFormViewModel 呈现 Interval Text，不作为持久化标识。
    /// <para>Presentation text for DeviceFormViewModel interval text. Do not use it as a persisted key.</para>
    /// </summary>
    public string IntervalText { get => _interval; set { if (SetProperty(ref _interval, value)) Edited(); } }
    /// <summary>
    /// 供 DeviceFormViewModel 在处理 Simulate Save Failure 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for simulate save failure in DeviceFormViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool SimulateSaveFailure { get => _simulateFailure; set => SetProperty(ref _simulateFailure, value); }
    /// <summary>
    /// 供 DeviceFormViewModel 处理表单输入与校验时使用的 Errors，按 ObservableCollection&lt;FormValidationIssue&gt; 契约传递。
    /// <para>Carries errors as ObservableCollection&lt;FormValidationIssue&gt; for form input and validation in DeviceFormViewModel.</para>
    /// </summary>
    public ObservableCollection<FormValidationIssue> Errors { get; } = [];
    /// <summary>
    /// 供 DeviceFormViewModel 在处理 Has Errors 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has errors in DeviceFormViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasErrors => Errors.Count != 0;
    /// <summary>
    /// 由当前实例的 <c>ErrorFor(nameof(Name))</c> 计算，读取时以 DeviceFormViewModel 的状态为准。
    /// <para>Derived from <c>ErrorFor(nameof(Name))</c> in the current DeviceFormViewModel context.</para>
    /// </summary>
    public string NameError => ErrorFor(nameof(Name));
    /// <summary>
    /// 由当前实例的 <c>ErrorFor(nameof(Code))</c> 计算，读取时以 DeviceFormViewModel 的状态为准。
    /// <para>Derived from <c>ErrorFor(nameof(Code))</c> in the current DeviceFormViewModel context.</para>
    /// </summary>
    public string CodeError => ErrorFor(nameof(Code));
    /// <summary>
    /// 由当前实例的 <c>ErrorFor(nameof(IntervalText))</c> 计算，读取时以 DeviceFormViewModel 的状态为准。
    /// <para>Derived from <c>ErrorFor(nameof(IntervalText))</c> in the current DeviceFormViewModel context.</para>
    /// </summary>
    public string IntervalError => ErrorFor(nameof(IntervalText));
    private string ErrorFor(string key) => Errors.FirstOrDefault(error => error.FieldKey == key)?.Message ?? "";
    /// <summary>
    /// 当前生命周期或显示阶段，使用前核对是否发生转换。
    /// <para>Current lifecycle or display phase. Recheck after transitions.</para>
    /// </summary>
    public FormSaveState State => _state;
    /// <summary>
    /// 标示工作尚在进行，供界面抑制重复操作。
    /// <para>Indicates pending work so the UI can suppress duplicate actions.</para>
    /// </summary>
    public bool IsBusy => State is FormSaveState.Validating or FormSaveState.Saving;
    /// <summary>
    /// 供 DeviceFormViewModel 在处理 Can Edit 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can edit in DeviceFormViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanEdit => _active && !IsBusy;
    /// <summary>
    /// 供 DeviceFormViewModel 在处理 Can Save 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can save in DeviceFormViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanSave => _active && !IsBusy;
    /// <summary>
    /// 供 DeviceFormViewModel 在处理 Is Dirty 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is dirty in DeviceFormViewModel. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsDirty => Name != _baseline.Name || Code != _baseline.Code || IntervalText != _baseline.IntervalSeconds.ToString(CultureInfo.InvariantCulture);
    /// <summary>
    /// 当前操作是否接受取消请求。
    /// <para>Whether the active operation accepts cancellation.</para>
    /// </summary>
    public bool CanCancel => _active && (IsBusy || IsDirty || HasErrors);
    /// <summary>
    /// 状态的可读说明，供颜色之外的辅助识别。
    /// <para>Readable status independent of color.</para>
    /// </summary>
    public string StatusText { get => _status; private set => SetProperty(ref _status, value); }
    /// <summary>
    /// 供 DeviceFormViewModel 呈现 Saved Summary，不作为持久化标识。
    /// <para>Presentation text for DeviceFormViewModel saved summary. Do not use it as a persisted key.</para>
    /// </summary>
    public string SavedSummary => $"已保存：{_baseline.Name} / {_baseline.Code} / {_baseline.IntervalSeconds} 秒";
    /// <summary>
    /// 将 DeviceFormViewModel 的 Save 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Save through the command bound to DeviceFormViewModel. Check availability before invocation.</para>
    /// </summary>
    public IAsyncRelayCommand SaveCommand { get; }
    /// <summary>
    /// 将 DeviceFormViewModel 的 Cancel 操作交给命令处理，执行前核对可用状态。
    /// <para>Routes Cancel through the command bound to DeviceFormViewModel. Check availability before invocation.</para>
    /// </summary>
    public IRelayCommand CancelCommand { get; }
    private void NotifyState()
    {
        foreach (string name in new[] { nameof(State), nameof(IsBusy), nameof(CanEdit), nameof(CanSave), nameof(IsDirty), nameof(CanCancel) }) OnPropertyChanged(name);
        SaveCommand.NotifyCanExecuteChanged(); CancelCommand.NotifyCanExecuteChanged();
    }
    private void SetState(FormSaveState state, string status) { _state = state; StatusText = status; NotifyState(); }
    private void SetErrors(IEnumerable<FormValidationIssue> errors)
    {
        Errors.Clear(); foreach (var error in errors) Errors.Add(error);
        foreach (string name in new[] { nameof(HasErrors), nameof(NameError), nameof(CodeError), nameof(IntervalError) }) OnPropertyChanged(name);
        NotifyState();
    }
    private void Edited()
    {
        if (_restoring) return;
        ++_generation; _request?.Cancel(); SetErrors([]); SetState(FormSaveState.Idle, "内容已修改，请保存或取消。");
    }
    private void Restore(DeviceSettings settings)
    {
        _restoring = true;
        try { Name = settings.Name; Code = settings.Code; IntervalText = settings.IntervalSeconds.ToString(CultureInfo.InvariantCulture); }
        finally { _restoring = false; }
    }
    private bool Current(long generation, CancellationTokenSource request) => _active && generation == _generation && !request.IsCancellationRequested;
    /// <summary>
    /// 在 DeviceFormViewModel 中执行 Save，等待 IsCodeAvailableAsync 返回后再继续后续处理。
    /// <para>Coordinates save in DeviceFormViewModel, awaiting IsCodeAvailableAsync before continuing.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public async Task SaveAsync()
    {
        if (!CanSave) return;
        var errors = new List<FormValidationIssue>(); string name = Name.Trim(), code = Code.Trim();
        if (name.Length is < 1 or > 64) errors.Add(new(nameof(Name), "设备名称须为 1–64 个字符。"));
        if (code.Length is < 1 or > 24 || code.Any(c => !(c is >= 'A' and <= 'Z' or >= '0' and <= '9' or '-'))) errors.Add(new(nameof(Code), "设备编号须为 1–24 位大写字母、数字或连字符。"));
        if (!int.TryParse(IntervalText, NumberStyles.None, CultureInfo.InvariantCulture, out int interval) || interval is < 1 or > 3600) errors.Add(new(nameof(IntervalText), "采集周期须为 1–3600 的整数秒。"));
        SetErrors(errors);
        if (HasErrors) { SetState(FormSaveState.Error, "请修正字段错误后再保存。"); return; }
        var snapshot = new DeviceSettings(name, code, interval); bool fail = SimulateSaveFailure;
        long generation = ++_generation; var previous = _request; var current = new CancellationTokenSource(); _request = current; previous?.Cancel();
        SetState(FormSaveState.Validating, "正在校验设备编号…");
        try
        {
            bool available = await _store.IsCodeAvailableAsync(snapshot.Code, current.Token);
            if (!Current(generation, current)) return;
            if (!available) { SetErrors([new(nameof(Code), "设备编号已被使用，请更换。")]); SetState(FormSaveState.Error, "编号校验未通过。"); return; }
            SetState(FormSaveState.Saving, "正在保存设备信息…");
            await _store.SaveAsync(snapshot, fail, current.Token);
            if (!Current(generation, current)) return;
            _baseline = snapshot; Restore(snapshot); SetErrors([]); OnPropertyChanged(nameof(SavedSummary)); SetState(FormSaveState.Saved, "保存成功。");
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested) { }
        catch (Exception error) { if (Current(generation, current)) { SetErrors([new("", "保存流程失败：" + error.Message)]); SetState(FormSaveState.Error, "保存未完成，可重试或取消。"); } }
        finally { if (ReferenceEquals(_request, current)) _request = null; current.Dispose(); }
    }
    /// <summary>
    /// DeviceFormViewModel 处理 Cancel 时使用 Restore，结果受本次调用上下文约束。
    /// <para>Uses Restore in the DeviceFormViewModel path for cancel.</para>
    /// </summary>
    public void Cancel()
    {
        if (!_active) return;
        ++_generation; _request?.Cancel(); Restore(_baseline); SetErrors([]); SetState(FormSaveState.Canceled, "已取消本次编辑，恢复上次保存值。");
    }
    /// <summary>
    /// 使当前对象参与活动上下文，切换上下文时需对应停用。
    /// <para>Enters the active context. Pair activation with deactivation when switching contexts.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Activate(DfuiNavigationContext context) { _active = true; NotifyState(); }
    /// <summary>
    /// 停止响应当前活动上下文的事件，实例仍可能再次启用。
    /// <para>Stops responding to the active context without assuming permanent disposal.</para>
    /// </summary>
    /// <param name="context">限定本次处理范围的上下文。 / Context delimiting this invocation.</param>
    public void Deactivate(DfuiNavigationContext context)
    {
        _active = false; ++_generation; _request?.Cancel();
        if (IsBusy) SetState(FormSaveState.Canceled, "离页已取消请求，未保存的编辑仍保留。"); else NotifyState();
    }
}
