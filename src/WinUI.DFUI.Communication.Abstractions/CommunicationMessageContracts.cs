using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// One received application message, not a register sample or a claim that a remote consumer
/// processed it. RouteId is an application identity, not a raw topic, endpoint or log label.
/// </summary>
public sealed class CommunicationMessageEnvelope
{
    private readonly byte[] _payload;

    public CommunicationMessageEnvelope(CommunicationSessionId session, string routeId, long sequence,
        byte[] payload, DateTimeOffset receivedAt, DateTimeOffset? sourceTimestamp = null,
        int maximumPayloadBytes = 65_536)
    {
        ArgumentNullException.ThrowIfNull(session);
        _ = CommunicationDeviceDefinition.ValidateIdentity(session.DeviceId, 128, nameof(session));
        RouteId = CommunicationDeviceDefinition.ValidateIdentity(routeId, 256, nameof(routeId));
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        ArgumentNullException.ThrowIfNull(payload);
        if (maximumPayloadBytes < 0 || payload.Length > maximumPayloadBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes), "Message payload exceeds its configured budget.");
        Session = session;
        Sequence = sequence;
        ReceivedAt = receivedAt;
        SourceTimestamp = sourceTimestamp;
        _payload = payload.ToArray();
        PayloadSizeBytes = (long)Encoding.UTF8.GetByteCount(session.DeviceId)
            + Encoding.UTF8.GetByteCount(RouteId) + _payload.Length;
    }

    public CommunicationSessionId Session { get; }
    public string RouteId { get; }
    public long Sequence { get; }
    public DateTimeOffset ReceivedAt { get; }
    public DateTimeOffset? SourceTimestamp { get; }
    public int PayloadLength => _payload.Length;
    /// <summary>Logical device/route UTF-8 bytes plus payload, not protocol framing or CLR size.</summary>
    public long PayloadSizeBytes { get; }
    public byte[] GetPayloadCopy() => _payload.ToArray();
}

/// <summary>
/// One outbound message intent. The caller must authorize and admit it through a bounded owner
/// queue; constructing this object never contacts a broker, server or device. A zero-byte message
/// is valid. MaximumPayloadBytes is a per-route budget, not a universal protocol size limit.
/// </summary>
public sealed class CommunicationPublishRequest
{
    private readonly byte[] _payload;

    public CommunicationPublishRequest(CommunicationSessionId session, Guid operationId, string actorId,
        string routeId, byte[] payload, int maximumPayloadBytes = 65_536)
    {
        ArgumentNullException.ThrowIfNull(session);
        _ = CommunicationDeviceDefinition.ValidateIdentity(session.DeviceId, 128, nameof(session));
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ActorId = CommunicationDeviceDefinition.ValidateIdentity(actorId, 256, nameof(actorId));
        RouteId = CommunicationDeviceDefinition.ValidateIdentity(routeId, 256, nameof(routeId));
        ArgumentNullException.ThrowIfNull(payload);
        if (maximumPayloadBytes < 0 || payload.Length > maximumPayloadBytes)
            throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes), "Publish payload exceeds its configured budget.");
        Session = session;
        OperationId = operationId;
        _payload = payload.ToArray();
        PayloadSizeBytes = (long)Encoding.UTF8.GetByteCount(session.DeviceId)
            + Encoding.UTF8.GetByteCount(ActorId) + Encoding.UTF8.GetByteCount(RouteId) + _payload.Length;
    }

    public CommunicationSessionId Session { get; }
    public Guid OperationId { get; }
    public string ActorId { get; }
    public string RouteId { get; }
    public int PayloadLength => _payload.Length;
    public long PayloadSizeBytes { get; }
    public byte[] GetPayloadCopy() => _payload.ToArray();
}

public enum CommunicationPublishStage
{
    PendingSend,
    RejectedBeforeSend,
    Sent,
    ProtocolAcknowledged,
    Indeterminate,
    TransportAccepted
}

public enum CommunicationPublishFailure
{
    None,
    Cancelled,
    TimedOut,
    QueueFull,
    Stopping,
    PermissionDenied,
    TransportFailure,
    WrongSession,
    DuplicateOperation,
    NotReady,
    UnsupportedOperation,
    BudgetUnavailable,
    IncompleteEvidence,
    CancellationCallbackFailed,
    DeduplicationCapacityReached
}

public sealed record CommunicationPublishProgress(CommunicationPublishStage Stage, CommunicationPublishFailure Failure);

/// <summary>
/// A single-message send fence. Sent means an external effect may have occurred. TransportAccepted
/// records only successful local transport send for protocols or modes without a publish ACK; it
/// does not prove broker receipt. ProtocolAcknowledged requires an actual protocol ACK, and is not
/// downstream delivery or application processing. Cancellation cannot turn Sent into a certain
/// pre-send rejection. The actual IO owner must still wait for its in-flight call to end.
/// </summary>
public sealed class CommunicationPublishAttempt
{
    private readonly object _gate = new();
    private CommunicationPublishProgress _progress = new(CommunicationPublishStage.PendingSend,
        CommunicationPublishFailure.None);

    public CommunicationPublishAttempt(CommunicationPublishRequest request)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
    }

    public CommunicationPublishRequest Request { get; }

    public CommunicationPublishProgress GetSnapshot()
    {
        lock (_gate) return _progress;
    }

    public bool TryBeginSend(CommunicationSessionId ownerSession)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        lock (_gate)
        {
            if (ownerSession != Request.Session || _progress.Stage != CommunicationPublishStage.PendingSend)
                return false;
            _progress = new(CommunicationPublishStage.Sent, CommunicationPublishFailure.None);
            return true;
        }
    }

    public bool TryRejectBeforeSend(CommunicationPublishFailure reason)
    {
        RequireFailure(reason);
        lock (_gate)
        {
            if (_progress.Stage != CommunicationPublishStage.PendingSend) return false;
            _progress = new(CommunicationPublishStage.RejectedBeforeSend, reason);
            return true;
        }
    }

    public bool TryAcknowledgeProtocol(CommunicationSessionId ownerSession)
        => CompleteSent(ownerSession, CommunicationPublishStage.ProtocolAcknowledged, CommunicationPublishFailure.None);

    /// <summary>Completes after a confirmed local send only when the selected protocol mode has no
    /// publish acknowledgement. QoS 1/2 MQTT send success is not such a confirmation.</summary>
    public bool TryAcceptTransport(CommunicationSessionId ownerSession)
        => CompleteSent(ownerSession, CommunicationPublishStage.TransportAccepted, CommunicationPublishFailure.None);

    public bool TryMarkIndeterminate(CommunicationSessionId ownerSession, CommunicationPublishFailure reason)
    {
        RequireFailure(reason);
        return CompleteSent(ownerSession, CommunicationPublishStage.Indeterminate, reason);
    }

    private bool CompleteSent(CommunicationSessionId ownerSession, CommunicationPublishStage stage,
        CommunicationPublishFailure reason)
    {
        ArgumentNullException.ThrowIfNull(ownerSession);
        lock (_gate)
        {
            if (ownerSession != Request.Session || _progress.Stage != CommunicationPublishStage.Sent)
                return false;
            _progress = new(stage, reason);
            return true;
        }
    }

    private static void RequireFailure(CommunicationPublishFailure reason)
    {
        if (reason == CommunicationPublishFailure.None || !Enum.IsDefined(reason))
            throw new ArgumentOutOfRangeException(nameof(reason));
    }
}

/// <summary>
/// Optional message-role publisher on an explicitly opened session. The owner supplies admission,
/// authorization and OperationId deduplication. Return only after original IO really ends.
/// </summary>
public interface ICommunicationMessagePublisher
{
    Task PublishAsync(CommunicationPublishAttempt attempt, CancellationToken cancellationToken);
}

/// <summary>
/// Optional message-role receiver. One owner reads a bounded adapter stream and applies its own
/// session/sequence fence and downstream capacity policy. The adapter must not hide an unbounded
/// callback queue or leave a detached receive task after Stop/Dispose.
/// </summary>
public interface ICommunicationMessageReceiver
{
    IAsyncEnumerable<CommunicationMessageEnvelope> ReceiveAsync(CommunicationSessionId session,
        CancellationToken cancellationToken);
}

/// <summary>
/// Optional receive role for protocols whose acknowledgement must follow bounded Host admission.
/// Invoke tryAdmit once for each new application message, then acknowledge the peer only when it
/// returns true. A false result means the message was not admitted: do not acknowledge it, stop
/// receiving and close the session. Duplicate protocol frames must be resolved by the driver
/// within its own bounded packet state, without offering the payload a second time. The returned
/// task owns all receive callbacks and acknowledgement IO and must not finish while either is active.
/// </summary>
public interface ICommunicationMessageAdmissionReceiver
{
    Task ReceiveWithAdmissionAsync(CommunicationSessionId session,
        Func<CommunicationMessageEnvelope, bool> tryAdmit, CancellationToken cancellationToken);
}

/// <summary>
/// Optional startup gate for a message receiver that must finish a protocol subscription
/// before the Host reports the session as ready. The Host starts the owned receive worker
/// and its bounded inbox first, so messages arriving before the subscription response can
/// still be admitted. This task must represent the actual protocol result, honor cancellation,
/// and leave no work behind after the session stops.
/// </summary>
public interface ICommunicationMessageStartupGate
{
    Task WaitForMessageReadyAsync(CancellationToken cancellationToken);
}
