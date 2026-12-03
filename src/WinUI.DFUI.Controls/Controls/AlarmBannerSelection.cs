using WinUI.DFUI.Alarms;

namespace WinUI.DFUI.Controls;

// Kept independent of XAML so selection identity and late device transitions can be tested directly.
internal sealed class AlarmBannerSelection
{
    private long? _revision;
    private DfuiAlarmOccurrence[] _items = [];
    public DfuiAlarmOccurrence? Current => _items.Length == 0 ? null : _items[Index];
    public int Index { get; private set; }
    public int Count => _items.Length;
    public int UnacknowledgedCount { get; private set; }
    public DfuiAlarmSeverity? HighestUnacknowledgedSeverity { get; private set; }

    public bool Update(DfuiAlarmSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (_revision == snapshot.Revision) return false;
        Guid? selected = Current?.Id;
        _items = snapshot.Entries.Where(row => !row.IsClosed)
            .OrderByDescending(row => row.Definition.Severity).ThenBy(row => row.Sequence).ToArray();
        UnacknowledgedCount = _items.Count(row => !row.IsAcknowledged);
        HighestUnacknowledgedSeverity = _items.FirstOrDefault(row => !row.IsAcknowledged)?.Definition.Severity;
        int index = selected.HasValue ? Array.FindIndex(_items, row => row.Id == selected.Value) : -1;
        Index = Math.Max(0, index);
        _revision = snapshot.Revision;
        return true;
    }

    public void Move(bool next)
    {
        if (Count > 1) Index = (Index + (next ? 1 : Count - 1)) % Count;
    }

    public void Reset()
    {
        _revision = null; _items = []; Index = 0; UnacknowledgedCount = 0; HighestUnacknowledgedSeverity = null;
    }
}
