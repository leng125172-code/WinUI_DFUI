using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Forms;
public sealed record DeviceSettings(string Name, string Code, int IntervalSeconds);
public sealed record FormValidationIssue(string FieldKey, string Message) { public override string ToString() => Message; }
public interface IDeviceSettingsStore
{
    Task<bool> IsCodeAvailableAsync(string code, CancellationToken token);
    Task SaveAsync(DeviceSettings settings, bool simulateFailure, CancellationToken token);
}
public enum FormSaveState { Idle, Validating, Saving, Saved, Error, Canceled }
/// <summary>UI-thread example coordinator. Cancellation rejects late acknowledgements; backend commit semantics belong to the store.</summary>
public sealed class DeviceFormViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDeviceSettingsStore _store;
    private DeviceSettings _baseline = new("装配线 A", "LINE-A", 30);
    private string _name = "装配线 A", _code = "LINE-A", _interval = "30", _status = "修改设备信息后保存。";
    private FormSaveState _state;
    private bool _active = true, _restoring, _simulateFailure;
    private long _generation;
    private CancellationTokenSource? _request;
    public DeviceFormViewModel(IDeviceSettingsStore store)
    {
        _store = store;
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => CanSave);
        CancelCommand = new RelayCommand(Cancel, () => CanCancel);
    }
    public string Name { get => _name; set { if (SetProperty(ref _name, value)) Edited(); } }
    public string Code { get => _code; set { if (SetProperty(ref _code, value)) Edited(); } }
    public string IntervalText { get => _interval; set { if (SetProperty(ref _interval, value)) Edited(); } }
    public bool SimulateSaveFailure { get => _simulateFailure; set => SetProperty(ref _simulateFailure, value); }
    public ObservableCollection<FormValidationIssue> Errors { get; } = [];
    public bool HasErrors => Errors.Count != 0;
    public string NameError => ErrorFor(nameof(Name));
    public string CodeError => ErrorFor(nameof(Code));
    public string IntervalError => ErrorFor(nameof(IntervalText));
    private string ErrorFor(string key) => Errors.FirstOrDefault(error => error.FieldKey == key)?.Message ?? "";
    public FormSaveState State => _state;
    public bool IsBusy => State is FormSaveState.Validating or FormSaveState.Saving;
    public bool CanEdit => _active && !IsBusy;
    public bool CanSave => _active && !IsBusy;
    public bool IsDirty => Name != _baseline.Name || Code != _baseline.Code || IntervalText != _baseline.IntervalSeconds.ToString(CultureInfo.InvariantCulture);
    public bool CanCancel => _active && (IsBusy || IsDirty || HasErrors);
    public string StatusText { get => _status; private set => SetProperty(ref _status, value); }
    public string SavedSummary => $"已保存：{_baseline.Name} / {_baseline.Code} / {_baseline.IntervalSeconds} 秒";
    public IAsyncRelayCommand SaveCommand { get; }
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
    public void Cancel()
    {
        if (!_active) return;
        ++_generation; _request?.Cancel(); Restore(_baseline); SetErrors([]); SetState(FormSaveState.Canceled, "已取消本次编辑，恢复上次保存值。");
    }
    public void Activate(DfuiNavigationContext context) { _active = true; NotifyState(); }
    public void Deactivate(DfuiNavigationContext context)
    {
        _active = false; ++_generation; _request?.Cancel();
        if (IsBusy) SetState(FormSaveState.Canceled, "离页已取消请求，未保存的编辑仍保留。"); else NotifyState();
    }
}
public sealed class DemoDeviceSettingsStore : IDeviceSettingsStore
{
    public async Task<bool> IsCodeAvailableAsync(string code, CancellationToken token)
    { await Task.Delay(code == "SLOW" ? 1200 : 350, code == "SLOW" ? CancellationToken.None : token); return code != "USED"; }
    public async Task SaveAsync(DeviceSettings settings, bool simulateFailure, CancellationToken token)
    { await Task.Delay(650, token); if (simulateFailure) throw new IOException("模拟设备保存失败。"); }
}
