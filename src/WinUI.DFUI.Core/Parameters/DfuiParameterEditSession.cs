using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XamlBindable = Microsoft.UI.Xaml.Data.BindableAttribute;

namespace WinUI.DFUI.Parameters;

public enum DfuiParameterEditState { Idle, Reading, Saving, Applied, Error, Conflict, Unconfirmed }

[XamlBindable]
public sealed class DfuiParameterIssue
{
    public DfuiParameterIssue(string key, string message) { Key = ParameterGuard.Text(key, 128, true); Message = ParameterGuard.Text(message, 1024); }
    public string Key { get; }
    public string Message { get; }
    public override string ToString() => Message;
}

/// <summary>Text is a draft editor representation; transport values remain typed and validated.</summary>
[XamlBindable]
public sealed class DfuiParameterDraft : ObservableObject
{
    private string _text, _choice, _error = "";
    private bool _flag, _canEdit;
    public DfuiParameterDraft(DfuiParameterDefinition definition, DfuiParameterValue value)
    {
        ArgumentNullException.ThrowIfNull(definition); ArgumentNullException.ThrowIfNull(value);
        if (definition.Validate(value).Length != 0) throw new ArgumentException("Invalid initial parameter value.", nameof(value));
        Definition = definition; _text = value.ToString(); _choice = value.TextValue ?? ""; _flag = value.BooleanValue ?? false; _canEdit = !definition.IsReadOnly;
    }
    public DfuiParameterDefinition Definition { get; }
    public string Text { get => _text; set { CheckWritable(); ArgumentNullException.ThrowIfNull(value); if (value.Length > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _text, value); } }
    public bool BooleanValue { get => _flag; set { CheckWritable(); SetProperty(ref _flag, value); } }
    public string ChoiceKey { get => _choice; set { CheckWritable(); ArgumentNullException.ThrowIfNull(value); if (value.Length > 128) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _choice, value); } }
    public string Error { get => _error; internal set => SetProperty(ref _error, value); }
    public bool CanEdit { get => _canEdit; internal set { if (SetProperty(ref _canEdit, value)) OnPropertyChanged(nameof(IsTextReadOnly)); } }
    public bool IsTextReadOnly => !CanEdit;
    public bool UsesText => Definition.Kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal or DfuiParameterKind.Text;
    public bool UsesBoolean => Definition.Kind == DfuiParameterKind.Boolean;
    public bool UsesChoice => Definition.Kind == DfuiParameterKind.Choice;
    public string Description => string.Join(" · ", new[] { Definition.Unit, Definition.Minimum is {} min ? $"{min}..{Definition.Maximum}; step {Definition.Step}" : "", Definition.IsReadOnly ? "Read-only: " + Definition.ReadOnlyReason : "" }.Where(x => x.Length != 0));
    private void CheckWritable() { if (Definition.IsReadOnly) throw new InvalidOperationException("This parameter is read-only."); }
    public bool TryGetValue(out DfuiParameterValue? value, out string error)
    {
        value = null;
        switch (Definition.Kind)
        {
            case DfuiParameterKind.Integer:
            case DfuiParameterKind.Decimal:
                if (!decimal.TryParse(Text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)) { error = "Enter an invariant decimal number (no exponent, NaN or Infinity)."; return false; }
                value = DfuiParameterValue.Number(n); break;
            case DfuiParameterKind.Boolean: value = DfuiParameterValue.Boolean(BooleanValue); break;
            case DfuiParameterKind.Choice: value = DfuiParameterValue.Choice(ChoiceKey); break;
            case DfuiParameterKind.Text: value = DfuiParameterValue.Text(Text); break;
        }
        error = value is null ? "Unsupported parameter kind." : Definition.Validate(value);
        return error.Length == 0;
    }
}

/// <summary>
/// Owning-UI-context projection. Adapters must not invoke UI callbacks. Call RefreshAccess on the UI dispatcher when authorization changes.
/// At most one device request is in flight; an ignored cancellation never permits a concurrent readback or second write.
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
    private string _status = "Read the device before editing.";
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
    public string DeviceId { get; }
    public DfuiParameterSnapshot? Baseline => _baseline;
    public ReadOnlyObservableCollection<DfuiParameterDraft> Rows { get; }
    public ReadOnlyObservableCollection<DfuiParameterIssue> Errors { get; }
    public DfuiParameterEditState State => _state;
    public string Status => _status;
    public bool IsBusy => _busy;
    public bool HasErrors => _errors.Count != 0;
    public bool NeedsReadback => _needsReadback;
    public bool HasWriteAccess { get { try { return !_disposed && _canWrite(); } catch { return false; } } }
    public bool CanRead => !_disposed && _active && !_busy;
    public bool CanSave => CanRead && !_needsReadback && _baseline is not null && HasWriteAccess && IsDirty;
    public bool IsDirty => _baseline is not null && _rows.Any(row => !row.TryGetValue(out var value, out _) || !value!.Equals(_baseline.Values[row.Definition.Key]));
    public IAsyncRelayCommand ReadCommand { get; }
    public IAsyncRelayCommand DiscardAndReadCommand { get; }
    public IAsyncRelayCommand SaveCommand { get; }
    public IRelayCommand ResetCommand { get; }
    public IRelayCommand CancelCommand { get; }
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
        ClearErrors(); if (!_needsReadback) Set(DfuiParameterEditState.Idle, "Draft changed; device baseline retained."); else Notify();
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
    public async Task ReadAsync(bool discardDraft = false)
    {
        if (!CanRead) return;
        if (IsDirty && !discardDraft) { Set(DfuiParameterEditState.Error, "Draft retained. Explicitly discard it before device readback."); return; }
        var request = Begin(false); long generation = _generation; Set(DfuiParameterEditState.Reading, "Reading device…");
        try
        {
            if (!Current(generation, request)) return;
            var snapshot = await _adapter.ReadAsync(DeviceId, request.Token).ConfigureAwait(true);
            if (!Current(generation, request)) return;
            VerifySnapshot(snapshot); Replace(snapshot); _needsReadback = false; Set(DfuiParameterEditState.Idle, $"Read device revision {snapshot.Revision}.");
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error) { if (Current(generation, request)) Set(DfuiParameterEditState.Error, "Read failed: " + error.Message); }
        finally { Finish(request); }
    }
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
                if (row.Definition.IsReadOnly) { row.Error = "Parameter is read-only."; _errors.Add(new(row.Definition.Key, row.Error)); }
                else changes.Add(row.Definition.Key, value);
            }
        }
        if (_errors.Count != 0) { Set(DfuiParameterEditState.Error, "Correct the draft errors before writing."); return; }
        if (changes.Count == 0) return;
        DfuiParameterWriteRequest payload;
        try { if (!HasWriteAccess) { RefreshAccess(); return; } payload = new(DeviceId, _baseline!.Revision, Guid.NewGuid(), _actor(), changes); }
        catch (Exception error) { Set(DfuiParameterEditState.Error, "Write was not dispatched: " + error.Message); return; }
        if (_disposed || !_active || _generation != draftGeneration) return;
        var request = Begin(true); long generation = _generation; Set(DfuiParameterEditState.Saving, "Waiting for device confirmation…");
        try
        {
            if (!Current(generation, request)) return;
            bool authorized = HasWriteAccess;
            if (!Current(generation, request)) return;
            if (!authorized) { Set(DfuiParameterEditState.Error, "Write was not dispatched: permission changed."); return; }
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
                    Replace(snapshot); _needsReadback = false; Set(DfuiParameterEditState.Applied, $"Device confirmed revision {snapshot.Revision}."); break;
                case DfuiParameterWriteStatus.Rejected:
                    Set(DfuiParameterEditState.Error, "Device rejected changes; draft retained. " + result.Message); break;
                case DfuiParameterWriteStatus.Conflict:
                    _needsReadback = true; Set(DfuiParameterEditState.Conflict, "Device revision conflict; draft retained. Explicit readback is required. " + result.Message); break;
                default:
                    _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, "Device outcome unconfirmed; readback is required. " + result.Message); break;
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception error)
        { if (Current(generation, request)) { _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, "Write outcome unconfirmed: " + error.Message); } }
        finally { Finish(request); }
    }
    public void ResetDraft()
    {
        if (_disposed || !_active || _busy || _baseline is null) return;
        Replace(_baseline); Set(_needsReadback ? DfuiParameterEditState.Unconfirmed : DfuiParameterEditState.Idle,
            _needsReadback ? "Last confirmed values restored; device readback is still required." : "Draft restored to last confirmed values.");
    }
    public void CancelPending()
    {
        if (_disposed || !_busy) return;
        ++_generation;
        if (_writing && _dispatched) { _needsReadback = true; Set(DfuiParameterEditState.Unconfirmed, "Write cancellation requested; device may have applied it. Await settlement, then read back."); }
        else Set(DfuiParameterEditState.Idle, _writing ? "Write canceled before dispatch; device adapter was not called." : "Read cancellation requested; existing draft retained.");
        _request?.Cancel();
    }
    public void SetActive(bool active)
    { if (_disposed) return; if (!active) CancelPending(); _active = active; Notify(); }
    public void Dispose()
    {
        if (_disposed) return; CancelPending(); _disposed = true; _active = false;
        foreach (var row in _rows) row.PropertyChanged -= Edited;
        // The owning asynchronous call observes eventual exceptions and disposes its own token source.
    }
}
