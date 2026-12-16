using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

public sealed record SimulatorDeviceSnapshot(string DeviceId, CommunicationSessionId? ActiveSession,
    long OpenCalls, long ReadCalls, long WriteCalls, long SuccessfulReads, long AppliedWrites, long Revision, long StateBytes)
{ public bool IsSimulation => true; }

/// <summary>Host-local managed memory only. Keep one catalog per Host unless sharing is intentional.</summary>
public sealed class SimulatorCatalog
{
    private readonly IReadOnlyDictionary<string, SimulatorDeviceState> _states;
    public SimulatorCatalog(IEnumerable<SimulatorDevice> devices, int maximumDevices = 256, int maximumPoints = 65_536,
        long maximumReservedStateBytes = 16_777_216)
    {
        ArgumentNullException.ThrowIfNull(devices);
        if (maximumDevices is < 1 or > 4096 || maximumPoints is < 1 or > 1_048_576 || maximumReservedStateBytes is < 1 or > 1_073_741_824)
            throw new ArgumentOutOfRangeException(nameof(maximumDevices), "Invalid simulator catalog budget.");
        var copy = new Dictionary<string, SimulatorDevice>(StringComparer.Ordinal); long points = 0, bytes = 0;
        foreach (var device in devices)
        {
            if (copy.Count == maximumDevices) throw new ArgumentException("Simulator device count budget exceeded.", nameof(devices));
            ArgumentNullException.ThrowIfNull(device);
            if (!copy.TryAdd(device.Id, device)) throw new ArgumentException("Duplicate simulator device identity.", nameof(devices));
            points += device.Points.Count; bytes += device.Limits.MaximumPayloadBytes;
            if (points > maximumPoints || bytes > maximumReservedStateBytes) throw new ArgumentException("Simulator point/reserved-state budget exceeded.", nameof(devices));
        }
        Devices = new ReadOnlyDictionary<string, SimulatorDevice>(copy);
        _states = new ReadOnlyDictionary<string, SimulatorDeviceState>(copy.ToDictionary(p => p.Key, p => new SimulatorDeviceState(p.Value), StringComparer.Ordinal));
        ReservedStateBytes = bytes;
    }
    public IReadOnlyDictionary<string, SimulatorDevice> Devices { get; }
    public long ReservedStateBytes { get; }
    internal SimulatorDeviceState State(string id) => _states.TryGetValue(id, out var state) ? state : throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
    public SimulatorDeviceSnapshot GetSnapshot(string deviceId) => State(deviceId).Snapshot();
    /// <summary>Explicit simulated stored-state inspection. Not a real-device or authoritative DFUI readback API.</summary>
    public CommunicationValue GetStoredValue(string deviceId, string pointId) => State(deviceId).StoredValue(pointId);
    public void Disconnect(string deviceId, CommunicationFailureKind kind = CommunicationFailureKind.TransientTransport)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        State(deviceId).Active()?.ReportFailure(kind); // Never invoke a session under its state lock.
    }
}

internal sealed class SimulatorDeviceState
{
    private readonly object _gate = new();
    private readonly Dictionary<string, CommunicationValue> _values;
    private readonly HashSet<string> _overrides = new(StringComparer.Ordinal);
    private readonly long[] _calls = new long[3];
    private SimulatorSession? _active;
    private long _reads, _writes, _revision, _bytes;
    internal SimulatorDeviceState(SimulatorDevice definition)
    {
        Definition = definition; _values = definition.Points.ToDictionary(p => p.Key, p => p.Value.InitialValue, StringComparer.Ordinal);
        _bytes = definition.Points.Sum(p => (long)System.Text.Encoding.UTF8.GetByteCount(definition.Id) + System.Text.Encoding.UTF8.GetByteCount(p.Key) + p.Value.InitialValue.PayloadSizeBytes);
    }
    internal SimulatorDevice Definition { get; }
    internal SimulatorDeviceSnapshot Snapshot()
    { lock (_gate) return new(Definition.Id, _active?.Session, _calls[0], _calls[1], _calls[2], _reads, _writes, _revision, _bytes); }
    internal CommunicationValue StoredValue(string pointId)
    { lock (_gate) return _values.TryGetValue(pointId, out var value) ? value : throw new ArgumentException("Unknown simulated point.", nameof(pointId)); }
    internal SimulatorSession? Active() { lock (_gate) return _active; }
    internal void Claim(SimulatorSession session)
    { lock (_gate) { if (_active is not null) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure); _active = session; } }
    internal void Release(SimulatorSession session) { lock (_gate) { if (ReferenceEquals(_active, session)) _active = null; } }
    internal SimulatorFault? BeginCall(SimulatorOperation operation)
    {
        lock (_gate)
        {
            var index = (int)operation;
            if (_calls[index] == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            _calls[index]++;
            return Definition.Script.TryGetValue((operation, _calls[index]), out var step) ? step : null;
        }
    }
    internal CommunicationSampleBatch Read(CommunicationSessionId session, CommunicationReadPlan plan, long sequence,
        DateTimeOffset receivedAt, CommunicationQuality? quality)
    {
        lock (_gate)
        {
            if (_reads == long.MaxValue) throw new CommunicationTransportException(CommunicationFailureKind.ResourceFailure);
            var samples = new List<CommunicationSample>(plan.Points.Count);
            foreach (var requested in plan.Points.Values)
            {
                if (!Definition.Points.TryGetValue(requested.PointId, out var point) || requested.Address != point.Schema.Address || requested.Kind != point.Schema.Kind)
                    throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
                var q = quality ?? point.Quality;
                var position = (long)(((ulong)(_reads % point.CycleLength) + Definition.Seed % (ulong)point.CycleLength) % (ulong)point.CycleLength);
                var value = q is CommunicationQuality.Bad or CommunicationQuality.Stale ? null :
                    _overrides.Contains(requested.PointId) ? _values[requested.PointId] : point.Generate(position);
                if (value?.PayloadSizeBytes > requested.MaximumValueBytes) throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
                samples.Add(new(session, requested.PointId, sequence, q, value, receivedAt));
            }
            var batch = new CommunicationSampleBatch(session, samples, plan.Limits); _reads++; return batch;
        }
    }
    internal bool ValidateAndFence(CommunicationWriteAttempt attempt, string[] points, SimulatorFault? fault)
    {
        lock (_gate)
        {
            if (!Definition.AllowWrites) return Reject(attempt, CommunicationWriteFailure.PermissionDenied);
            if (attempt.Request.ExpectedRevision is { } revision)
            {
                if (!Definition.SupportsCompareAndSwap) return Reject(attempt, CommunicationWriteFailure.UnsupportedOperation);
                if (revision != _revision) return Reject(attempt, CommunicationWriteFailure.RevisionConflict);
            }
            if (fault?.RejectWrite is { } rejected) return Reject(attempt, rejected);
            long projected = _bytes;
            for (var i = 0; i < points.Length; i++)
            {
                var key = points[i]; var value = attempt.Request.Changes[key];
                if (!Definition.Points.TryGetValue(key, out var point) || !point.Writable) return Reject(attempt, CommunicationWriteFailure.PermissionDenied);
                if (value.Kind != point.Schema.Kind || value.PayloadSizeBytes > point.Schema.MaximumValueBytes) return Reject(attempt, CommunicationWriteFailure.UnsupportedOperation);
                if (i < (fault?.ApplyPoints ?? points.Length)) projected += value.PayloadSizeBytes - _values[key].PayloadSizeBytes;
            }
            if (projected > Definition.Limits.MaximumPayloadBytes || _revision == long.MaxValue || _writes == long.MaxValue)
                return Reject(attempt, CommunicationWriteFailure.QueueFull);
            return attempt.TryBeginSend(attempt.Request.Session, points);
        }
    }
    internal void Apply(CommunicationWriteRequest request, string[] points, int count)
    {
        lock (_gate)
        {
            var applied = Math.Min(count, points.Length);
            for (var i = 0; i < applied; i++)
            {
                var key = points[i]; var value = request.Changes[key]; _bytes += value.PayloadSizeBytes - _values[key].PayloadSizeBytes;
                _values[key] = value; _overrides.Add(key);
            }
            if (applied > 0) { _revision++; _writes++; }
        }
    }
    private static bool Reject(CommunicationWriteAttempt attempt, CommunicationWriteFailure reason) { attempt.RejectUnsent(reason); return false; }
}
