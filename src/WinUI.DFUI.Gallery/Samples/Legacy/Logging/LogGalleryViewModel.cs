using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Logging;
namespace WinUI.DFUI.Gallery.Samples.Legacy.Logging;

/// <summary>UI-thread projection. Producers never touch this model; one page timer reconciles immutable bounded snapshots.</summary>
public sealed class LogGalleryViewModel : ObservableObject, IDfuiViewModel
{
    private readonly IDfuiLogBuffer _buffer;
    private DfuiLogSnapshot? _snapshot;
    private IReadOnlyList<DfuiLogEntry> _rows = Array.Empty<DfuiLogEntry>();
    private DfuiLogEntry? _selected;
    private string _filter = "";
    private int _minimum;
    private bool _paused, _active = true, _applying;
    public LogGalleryViewModel(IDfuiLogBuffer buffer) { _buffer = buffer; ClearCommand = new RelayCommand(Clear); ClearSelectionCommand = new RelayCommand(() => { _selected = null; OnPropertyChanged(nameof(Selected)); }); Refresh(); }
    public IRelayCommand ClearCommand { get; }
    public IRelayCommand ClearSelectionCommand { get; }
    public IReadOnlyList<DfuiLogEntry> Rows => _rows;
    public DfuiLogEntry? Selected
    {
        get => _selected;
        set
        {
            if (_applying) return;
            // Source replacement can emit a transient null; explicit clearing has its own command.
            if (value is null && _selected is not null && Rows.Contains(_selected)) { OnPropertyChanged(); return; }
            if (value is not null && !Rows.Contains(value)) return;
            SetProperty(ref _selected, value);
        }
    }
    public string Filter { get => _filter; set { if (SetProperty(ref _filter, value ?? "")) Apply(); } }
    public int MinimumSelection { get => _minimum; set { if (value is >= 0 and <= 3 && SetProperty(ref _minimum, value)) Apply(); } }
    public bool IsPaused { get => _paused; set { if (SetProperty(ref _paused, value)) { if (!value) Refresh(); OnPropertyChanged(nameof(Status)); } } }
    public bool HasRows => Rows.Count > 0;
    public string Status => $"显示 {Rows.Count} 条；容量 {_buffer.Capacity}；已淘汰 {_snapshot?.EvictedCount ?? 0} 条；已截断 {_snapshot?.TruncatedCount ?? 0} 条" + (IsPaused ? "；显示已暂停，后台仍收集。" : "；实时刷新。");
    public void Refresh()
    {
        if (!_active || IsPaused) return;
        var snapshot = _buffer.Read();
        if (_snapshot?.Revision == snapshot.Revision) return;
        _snapshot = snapshot; Apply();
    }
    private void Apply()
    {
        var minimum = _minimum switch { 1 => LogLevel.Warning, 2 => LogLevel.Error, 3 => LogLevel.Critical, _ => LogLevel.Trace };
        string filter = Filter.Trim();
        var selected = _selected;
        _rows = (_snapshot?.Entries ?? []).Where(entry => entry.Level >= minimum && (filter.Length == 0 || entry.Message.Contains(filter, StringComparison.OrdinalIgnoreCase) || entry.Category.Contains(filter, StringComparison.OrdinalIgnoreCase) || (entry.Exception?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))).ToArray();
        _applying = true;
        try { OnPropertyChanged(nameof(Rows)); _selected = selected is not null && _rows.Contains(selected) ? selected : null; OnPropertyChanged(nameof(Selected)); }
        finally { _applying = false; }
        OnPropertyChanged(nameof(HasRows)); OnPropertyChanged(nameof(Status));
    }
    private void Clear() { _snapshot = _buffer.Clear(); Apply(); }
    public void Activate(DfuiNavigationContext context) { _active = true; Refresh(); }
    public void Deactivate(DfuiNavigationContext context) => _active = false;
}
