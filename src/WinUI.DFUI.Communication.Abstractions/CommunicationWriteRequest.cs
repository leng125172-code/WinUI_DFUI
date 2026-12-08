using System.Collections.ObjectModel;
using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>Per-request logical budgets; a runtime must also bound queue and in-flight totals.</summary>
public sealed class CommunicationWriteLimits
{
    public CommunicationWriteLimits(int maximumPoints = 256, int maximumPayloadBytes = 65_536)
    {
        if (maximumPoints is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumPoints));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        MaximumPoints = maximumPoints;
        MaximumPayloadBytes = maximumPayloadBytes;
    }

    public int MaximumPoints { get; }
    public int MaximumPayloadBytes { get; }
}

/// <summary>
/// An immutable write intent for one established connection. ExpectedRevision is an application
/// precondition, not a claim that the device implements compare-and-swap. This does not enqueue IO.
/// </summary>
public sealed class CommunicationWriteRequest
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public CommunicationWriteRequest(CommunicationSessionId session, Guid operationId, string actor,
        long? expectedRevision, IEnumerable<KeyValuePair<string, CommunicationValue>> changes,
        CommunicationWriteLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ValidateIdentity(actor, 256, nameof(actor));
        if (expectedRevision is < 0) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        ArgumentNullException.ThrowIfNull(changes);
        limits ??= new CommunicationWriteLimits();
        // Fixed numeric/Guid metadata is bounded separately. Budget all variable identity strings.
        long size = StrictByteCount(session.DeviceId) + StrictByteCount(actor);
        var copy = new Dictionary<string, CommunicationValue>(StringComparer.Ordinal);
        if (size > limits.MaximumPayloadBytes) throw new ArgumentException("Write payload budget exceeded.", nameof(changes));
        foreach (var pair in changes)
        {
            if (copy.Count == limits.MaximumPoints)
                throw new ArgumentException("Write point budget exceeded.", nameof(changes));
            ValidateIdentity(pair.Key, 256, nameof(changes));
            ArgumentNullException.ThrowIfNull(pair.Value);
            // Text uses strict UTF-8 here: invalid Unicode is not silently replaced on device writes.
            var valueSize = pair.Value.Kind == CommunicationValueKind.Text
                ? StrictByteCount((string)pair.Value.ToObject()) : pair.Value.PayloadSizeBytes;
            size += (long)StrictByteCount(pair.Key) + valueSize;
            if (size > limits.MaximumPayloadBytes)
                throw new ArgumentException("Write payload budget exceeded.", nameof(changes));
            if (!copy.TryAdd(pair.Key, pair.Value))
                throw new ArgumentException("Duplicate write point identity.", nameof(changes));
        }
        if (copy.Count == 0) throw new ArgumentException("A write must contain at least one point.", nameof(changes));
        Session = session;
        OperationId = operationId;
        Actor = actor;
        ExpectedRevision = expectedRevision;
        Changes = new ReadOnlyDictionary<string, CommunicationValue>(copy);
        PayloadSizeBytes = checked((int)size);
    }

    public CommunicationSessionId Session { get; }
    public Guid OperationId { get; }
    public string Actor { get; }
    public long? ExpectedRevision { get; }
    public IReadOnlyDictionary<string, CommunicationValue> Changes { get; }
    public int PayloadSizeBytes { get; }

    private static void ValidateIdentity(string value, int maximumLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        if (value.Length > maximumLength || value.Trim() != value)
            throw new ArgumentException("Identity must be trimmed and within its length budget.", name);
    }

    private static int StrictByteCount(string value)
    {
        try { return StrictUtf8.GetByteCount(value); }
        catch (EncoderFallbackException error)
        { throw new ArgumentException("Write text and identities must contain valid Unicode.", error); }
    }
}
