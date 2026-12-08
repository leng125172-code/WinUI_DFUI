using System.Collections.ObjectModel;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>PendingSend is a local intent, not proof of queue admission. ACK is not authoritative readback.</summary>
public enum CommunicationWriteStage { PendingSend, RejectedBeforeSend, Sent, Acknowledged, Indeterminate }

public enum CommunicationWriteFailure
{
    None, Cancelled, TimedOut, QueueFull, Stopping, RevisionConflict, PermissionDenied, TransportFailure,
    WrongSession, DuplicateOperation, DeduplicationCapacityReached, NotReady, UnsupportedOperation
}

public sealed record CommunicationPointWriteProgress(CommunicationWriteStage Stage, CommunicationWriteFailure Failure);

/// <summary>
/// A local per-operation sending fence, not a queue, connection owner or IO cancellation mechanism.
/// The driver owner must enter Sent immediately BEFORE the first possible external effect, and
/// must not send when TryBeginSend returns false. No automatic replay or Applied result exists here.
/// Once the fence is crossed, cancellation before the actual IO call is still conservatively Sent;
/// only the IO owner can establish further evidence, and cannot relabel it RejectedBeforeSend.
/// </summary>
public sealed class CommunicationWriteAttempt
{
    private readonly object _gate = new();
    private readonly Dictionary<string, CommunicationPointWriteProgress> _points;

    public CommunicationWriteAttempt(CommunicationWriteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request;
        _points = request.Changes.Keys.ToDictionary(key => key,
            _ => new CommunicationPointWriteProgress(CommunicationWriteStage.PendingSend, CommunicationWriteFailure.None),
            StringComparer.Ordinal);
    }

    public CommunicationWriteRequest Request { get; }

    /// <summary>An immutable point-by-point snapshot; partial writes retain each point's evidence.</summary>
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> GetSnapshot()
    {
        lock (_gate)
            return new ReadOnlyDictionary<string, CommunicationPointWriteProgress>(
                new Dictionary<string, CommunicationPointWriteProgress>(_points, StringComparer.Ordinal));
    }

    public bool TryBeginSend(CommunicationSessionId ownerSession, IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        // Never enumerate caller code while holding the state lock. Even an infinite enumerable
        // is rejected after the bounded point count rather than allocated without a limit.
        var points = CopyPointIds(pointIds);
        lock (_gate)
        {
            if (ownerSession != Request.Session || points.Any(key => _points[key].Stage != CommunicationWriteStage.PendingSend))
                return false;
            foreach (var key in points)
                _points[key] = new(CommunicationWriteStage.Sent, CommunicationWriteFailure.None);
            return true;
        }
    }

    /// <summary>Rejects only still-pending points. A crossed sending fence can never become unsent.</summary>
    public int RejectUnsent(CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        lock (_gate)
        {
            var count = 0;
            foreach (var key in _points.Keys)
            {
                if (_points[key].Stage != CommunicationWriteStage.PendingSend) continue;
                _points[key] = new(CommunicationWriteStage.RejectedBeforeSend, reason);
                count++;
            }
            return count;
        }
    }

    public bool TryAcknowledge(CommunicationSessionId ownerSession, string pointId)
        => CompleteSent(ownerSession, pointId, CommunicationWriteStage.Acknowledged, CommunicationWriteFailure.None);

    public bool TryRejectBeforeSend(string pointId, CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        ArgumentNullException.ThrowIfNull(pointId);
        lock (_gate)
        {
            if (!_points.TryGetValue(pointId, out var point)) throw new ArgumentException("Unknown write point.", nameof(pointId));
            if (point.Stage != CommunicationWriteStage.PendingSend) return false;
            _points[pointId] = new(CommunicationWriteStage.RejectedBeforeSend, reason);
            return true;
        }
    }

    /// <summary>Records unresolved external effects; this does NOT mean underlying IO has stopped.</summary>
    public bool TryMarkIndeterminate(CommunicationSessionId ownerSession, string pointId, CommunicationWriteFailure reason)
    {
        ValidateFailure(reason);
        return CompleteSent(ownerSession, pointId, CommunicationWriteStage.Indeterminate, reason);
    }

    private bool CompleteSent(CommunicationSessionId session, string pointId,
        CommunicationWriteStage stage, CommunicationWriteFailure reason)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(pointId);
        lock (_gate)
        {
            if (!_points.TryGetValue(pointId, out var point)) throw new ArgumentException("Unknown write point.", nameof(pointId));
            if (session != Request.Session || point.Stage != CommunicationWriteStage.Sent) return false;
            _points[pointId] = new(stage, reason);
            return true;
        }
    }

    private string[] CopyPointIds(IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(pointIds);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in pointIds)
        {
            if (key is null || !Request.Changes.ContainsKey(key) || !keys.Add(key))
                throw new ArgumentException("Sending points must be unique and belong to this request.", nameof(pointIds));
            if (keys.Count > Request.Changes.Count) throw new ArgumentException("Sending point budget exceeded.", nameof(pointIds));
        }
        if (keys.Count == 0) throw new ArgumentException("A send needs at least one point.", nameof(pointIds));
        return keys.ToArray();
    }

    private static void ValidateFailure(CommunicationWriteFailure reason)
    {
        if (!Enum.IsDefined(reason) || reason == CommunicationWriteFailure.None)
            throw new ArgumentOutOfRangeException(nameof(reason));
    }
}
