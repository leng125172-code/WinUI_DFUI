using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Hosting;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Alarms;

public sealed class AlarmGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDfuiAlarmService _service;
    private DfuiAlarmSnapshot? _snapshot;
    private IReadOnlyList<DfuiAlarmOccurrence> _rows = Array.Empty<DfuiAlarmOccurrence>();
    private DfuiAlarmOccurrence? _selected;
    private Guid? _selectedId;
    private string _filter = "";
    private int _stateSelection, _severitySelection;
    private bool _active = true, _applying;
    public AlarmGalleryViewModel(IDfuiAlarmService service)
    { _service = service; ClearSelectionCommand = new RelayCommand(() => { _selectedId = null; _selected = null; OnPropertyChanged(nameof(Selected)); }); Refresh(); }
    public IRelayCommand ClearSelectionCommand { get; }
    public IReadOnlyList<DfuiAlarmOccurrence> Rows => _rows;
    public DfuiAlarmOccurrence? Selected
    {
        get => _selected;
        set
        {
            if (_applying) return;
            if (value is null && _selectedId is { } id && Rows.Any(row => row.Id == id)) { OnPropertyChanged(); return; }
            if (value is not null && !Rows.Any(row => ReferenceEquals(row, value))) return;
            _selectedId = value?.Id; SetProperty(ref _selected, value);
        }
    }
    public string Filter { get => _filter; set { if (SetProperty(ref _filter, value ?? "")) Apply(); } }
    public int StateSelection { get => _stateSelection; set { if (value is >= 0 and <= 4 && SetProperty(ref _stateSelection, value)) Apply(); } }
    public int SeveritySelection { get => _severitySelection; set { if (value is >= 0 and <= 2 && SetProperty(ref _severitySelection, value)) Apply(); } }
    public bool HasRows => Rows.Count > 0;
    public string Status => $"显示 {Rows.Count} 条；活动 {_snapshot?.Entries.Count(row => row.IsActive) ?? 0} 条；未确认 {_snapshot?.Entries.Count(row => !row.IsAcknowledged) ?? 0} 条；容量 {_service.Capacity}；已淘汰 {_snapshot?.EvictedCount ?? 0} 条；拒绝新增 {_snapshot?.RejectedCount ?? 0} 次。";
    public void Refresh()
    {
        if (!_active) return;
        var snapshot = _service.Read(); if (_snapshot?.Revision == snapshot.Revision) return;
        _snapshot = snapshot; Apply();
    }
    private void Apply()
    {
        var minimum = _severitySelection switch { 1 => DfuiAlarmSeverity.Error, 2 => DfuiAlarmSeverity.Critical, _ => DfuiAlarmSeverity.Warning };
        string filter = Filter.Trim();
        _rows = (_snapshot?.Entries ?? []).Where(row => row.Definition.Severity >= minimum && (_stateSelection switch { 1 => row.IsActive, 2 => !row.IsAcknowledged, 3 => !row.IsActive, 4 => row.IsClosed, _ => true }) && (filter.Length == 0 || row.Definition.Key.Contains(filter, StringComparison.OrdinalIgnoreCase) || row.Definition.Title.Contains(filter, StringComparison.OrdinalIgnoreCase) || row.Definition.Source.Contains(filter, StringComparison.OrdinalIgnoreCase))).OrderByDescending(row => row.Definition.Severity).ThenBy(row => row.Sequence).ToArray();
        _applying = true;
        try { OnPropertyChanged(nameof(Rows)); _selected = _rows.FirstOrDefault(row => row.Id == _selectedId); if (_selected is null) _selectedId = null; OnPropertyChanged(nameof(Selected)); }
        finally { _applying = false; }
        OnPropertyChanged(nameof(HasRows)); OnPropertyChanged(nameof(Status));
    }
    public DfuiAlarmAcknowledgeStatus Acknowledge(DfuiAlarmOccurrence occurrence, string actor)
    { var result = _service.Acknowledge(occurrence.Id, actor); Refresh(); return result; }
    public void Activate(DfuiNavigationContext context) { _active = true; Refresh(); }
    public void Deactivate(DfuiNavigationContext context) => _active = false;
}
