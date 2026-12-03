using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Alarms;

public enum DfuiAlarmSeverity { Warning, Error, Critical }
public enum DfuiAlarmUpdateStatus { Applied, Unchanged, Stale, UnknownKey, CapacityExceeded }
public enum DfuiAlarmAcknowledgeStatus { Acknowledged, AlreadyAcknowledged, NotFound }

[Bindable]
public sealed class DfuiAlarmDefinition
{
    public DfuiAlarmDefinition(string key, string title, string source, DfuiAlarmSeverity severity = DfuiAlarmSeverity.Error)
    {
        ValidateText(key, 128, nameof(key)); ValidateText(title, 256, nameof(title)); ValidateText(source, 128, nameof(source));
        if (severity is < DfuiAlarmSeverity.Warning or > DfuiAlarmSeverity.Critical) throw new ArgumentOutOfRangeException(nameof(severity));
        Key = key; Title = title; Source = source; Severity = severity;
    }
    internal static void ValidateText(string value, int maximum, string parameter)
    { ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter); if (value.Length > maximum) throw new ArgumentOutOfRangeException(parameter); }
    public string Key { get; }
    public string Title { get; }
    public string Source { get; }
    public DfuiAlarmSeverity Severity { get; }
}

[Bindable]
public sealed class DfuiAlarmOccurrence
{
    internal DfuiAlarmOccurrence(Guid id, long sequence, DfuiAlarmDefinition definition, DateTimeOffset raisedAt, bool active, DateTimeOffset? recoveredAt, DateTimeOffset? acknowledgedAt, string? acknowledgedBy)
    { Id = id; Sequence = sequence; Definition = definition; RaisedAt = raisedAt; IsActive = active; RecoveredAt = recoveredAt; AcknowledgedAt = acknowledgedAt; AcknowledgedBy = acknowledgedBy; }
    public Guid Id { get; }
    public long Sequence { get; }
    public DfuiAlarmDefinition Definition { get; }
    public DateTimeOffset RaisedAt { get; }
    public bool IsActive { get; }
    public DateTimeOffset? RecoveredAt { get; }
    public DateTimeOffset? AcknowledgedAt { get; }
    public string? AcknowledgedBy { get; }
    public bool IsAcknowledged => AcknowledgedAt.HasValue;
    public bool IsClosed => !IsActive && IsAcknowledged;
    public string StateText => (IsActive ? "Active" : "Recovered") + " / " + (IsAcknowledged ? "Acknowledged" : "Unacknowledged");
    public string Detail => $"{Definition.Key} · {Definition.Title}\nOccurrence: {Id:D} · #{Sequence}\n{Definition.Source} [{Definition.Severity}]\n{StateText}\nRaised: {RaisedAt:O}\nRecovered: {RecoveredAt:O}\nAcknowledged: {AcknowledgedAt:O} {AcknowledgedBy}";
    public override string ToString() => $"#{Sequence} [{Definition.Severity}] {Definition.Source}/{Definition.Key}: {Definition.Title} · {StateText}";
}

public sealed class DfuiAlarmSnapshot
{
    internal DfuiAlarmSnapshot(long revision, long evicted, long rejected, IReadOnlyList<DfuiAlarmOccurrence> entries)
    { Revision = revision; EvictedCount = evicted; RejectedCount = rejected; Entries = entries; }
    public long Revision { get; }
    public long EvictedCount { get; }
    public long RejectedCount { get; }
    public IReadOnlyList<DfuiAlarmOccurrence> Entries { get; }
}

public sealed class DfuiAlarmOptions
{
    public int Capacity { get; set; } = 1000;
    public IList<DfuiAlarmDefinition> Definitions { get; } = new List<DfuiAlarmDefinition>();
}

public interface IDfuiAlarmService
{
    int Capacity { get; }
    /// <summary>Source revisions must increase per registered key for the host lifetime. A rejected raise can retry the same revision.</summary>
    DfuiAlarmUpdateStatus SetActive(string key, bool active, long sourceRevision);
    DfuiAlarmAcknowledgeStatus Acknowledge(Guid occurrenceId, string actor);
    DfuiAlarmSnapshot Read();
}

internal sealed class DfuiAlarmService : IDfuiAlarmService
{
    private sealed class Signal(DfuiAlarmDefinition definition)
    { public DfuiAlarmDefinition Definition { get; } = definition; public long Revision = -1; public Guid? ActiveId; }
    private readonly object _gate = new();
    private readonly Dictionary<string, Signal> _signals = new(StringComparer.Ordinal);
    private readonly LinkedList<DfuiAlarmOccurrence> _entries = new();
    private readonly Dictionary<Guid, LinkedListNode<DfuiAlarmOccurrence>> _byId = new();
    private readonly TimeProvider _clock;
    private long _sequence, _revision, _evicted, _rejected;
    private DfuiAlarmSnapshot? _snapshot;
    public DfuiAlarmService(IOptions<DfuiAlarmOptions> options, TimeProvider clock)
    {
        var value = options.Value;
        if (value.Capacity is < 1 or > 10000 || value.Definitions.Count > 10000) throw new ArgumentOutOfRangeException(nameof(options));
        Capacity = value.Capacity; _clock = clock;
        foreach (var definition in value.Definitions)
        {
            ArgumentNullException.ThrowIfNull(definition);
            if (_signals.TryGetValue(definition.Key, out var existing))
            {
                if (existing.Definition.Title != definition.Title || existing.Definition.Source != definition.Source || existing.Definition.Severity != definition.Severity)
                    throw new InvalidOperationException("Conflicting alarm definition: " + definition.Key);
            }
            else _signals.Add(definition.Key, new(definition));
        }
    }
    public int Capacity { get; }
    public DfuiAlarmUpdateStatus SetActive(string key, bool active, long sourceRevision)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (sourceRevision < 0) throw new ArgumentOutOfRangeException(nameof(sourceRevision));
        var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (!_signals.TryGetValue(key, out var signal)) return DfuiAlarmUpdateStatus.UnknownKey;
            if (sourceRevision <= signal.Revision) return DfuiAlarmUpdateStatus.Stale;
            if (active && signal.ActiveId is null)
            {
                if (_entries.Count == Capacity)
                {
                    var expired = _entries.First;
                    while (expired is not null && !expired.Value.IsClosed) expired = expired.Next;
                    if (expired is null) { _rejected++; _revision++; return DfuiAlarmUpdateStatus.CapacityExceeded; }
                    _byId.Remove(expired.Value.Id); _entries.Remove(expired); _evicted++;
                }
                var row = new DfuiAlarmOccurrence(Guid.NewGuid(), ++_sequence, signal.Definition, now, true, null, null, null);
                var node = _entries.AddLast(row); _byId.Add(row.Id, node); signal.ActiveId = row.Id; signal.Revision = sourceRevision; _revision++;
                return DfuiAlarmUpdateStatus.Applied;
            }
            signal.Revision = sourceRevision;
            if (!active && signal.ActiveId is { } id)
            {
                var node = _byId[id]; var old = node.Value;
                node.Value = new(old.Id, old.Sequence, old.Definition, old.RaisedAt, false, Moment(old, now), old.AcknowledgedAt, old.AcknowledgedBy);
                signal.ActiveId = null; _revision++; return DfuiAlarmUpdateStatus.Applied;
            }
            return DfuiAlarmUpdateStatus.Unchanged;
        }
    }
    public DfuiAlarmAcknowledgeStatus Acknowledge(Guid occurrenceId, string actor)
    {
        DfuiAlarmDefinition.ValidateText(actor, 128, nameof(actor)); var now = _clock.GetUtcNow();
        lock (_gate)
        {
            if (!_byId.TryGetValue(occurrenceId, out var node)) return DfuiAlarmAcknowledgeStatus.NotFound;
            var old = node.Value; if (old.IsAcknowledged) return DfuiAlarmAcknowledgeStatus.AlreadyAcknowledged;
            node.Value = new(old.Id, old.Sequence, old.Definition, old.RaisedAt, old.IsActive, old.RecoveredAt, Moment(old, now), actor);
            _revision++; return DfuiAlarmAcknowledgeStatus.Acknowledged;
        }
    }
    private static DateTimeOffset Moment(DfuiAlarmOccurrence row, DateTimeOffset now)
    { var last = row.RaisedAt; if (row.RecoveredAt is { } recovered && recovered > last) last = recovered; if (row.AcknowledgedAt is { } ack && ack > last) last = ack; return now < last ? last : now; }
    // Occurrences are immutable; reuse the snapshot until a visible transition commits.
    // Window-local banners can poll without allocating an array on every idle tick.
    public DfuiAlarmSnapshot Read()
    {
        lock (_gate)
        {
            if (_snapshot is null || _snapshot.Revision != _revision)
                _snapshot = new(_revision, _evicted, _rejected, Array.AsReadOnly(_entries.ToArray()));
            return _snapshot;
        }
    }
}

public static class DfuiAlarmRegistration
{
    public static IServiceCollection AddDfuiAlarms(this IServiceCollection services, Action<DfuiAlarmOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services); services.AddOptions<DfuiAlarmOptions>();
        if (configure is not null) services.Configure(configure);
        services.TryAddSingleton(TimeProvider.System); services.TryAddSingleton<IDfuiAlarmService, DfuiAlarmService>(); return services;
    }
}
