namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>A connection identity; generations alone are not unique across hosts.</summary>
public sealed record CommunicationSessionId
{
    public CommunicationSessionId(string deviceId, long generation, Guid connectionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId)
            throw new ArgumentException("Device identity must be trimmed and at most 128 characters.", nameof(deviceId));
        if (generation <= 0) throw new ArgumentOutOfRangeException(nameof(generation));
        if (connectionId == Guid.Empty) throw new ArgumentException("A connection identity is required.", nameof(connectionId));
        DeviceId = deviceId;
        Generation = generation;
        ConnectionId = connectionId;
    }

    public string DeviceId { get; }
    public long Generation { get; }
    public Guid ConnectionId { get; }
}

public enum CommunicationQuality { Good, Uncertain, Bad, Stale }
public enum CommunicationValueKind { Boolean, Int64, UInt64, Float64, Decimal, Text, Bytes }

/// <summary>Immutable point data. Variable-size values are budgeted by the runtime.</summary>
public sealed class CommunicationValue
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);
    private readonly object _value;

    private CommunicationValue(CommunicationValueKind kind, object value)
    {
        Kind = kind;
        _value = value;
    }

    public CommunicationValueKind Kind { get; }

    /// <summary>Logical payload budget, not protocol wire size or CLR heap size.</summary>
    public int PayloadSizeBytes => _value switch
    {
        byte[] bytes => bytes.Length,
        string text => StrictUtf8.GetByteCount(text),
        bool => 1,
        decimal => 16,
        _ => 8
    };
    public static CommunicationValue FromBoolean(bool value) => new(CommunicationValueKind.Boolean, value);
    public static CommunicationValue FromInt64(long value) => new(CommunicationValueKind.Int64, value);
    public static CommunicationValue FromUInt64(ulong value) => new(CommunicationValueKind.UInt64, value);
    public static CommunicationValue FromDecimal(decimal value) => new(CommunicationValueKind.Decimal, value);

    public static CommunicationValue FromFloat64(double value)
    {
        if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value), "Non-finite readings need an explicit invalid-quality representation.");
        return new(CommunicationValueKind.Float64, value);
    }

    public static CommunicationValue FromText(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        try { _ = StrictUtf8.GetByteCount(value); }
        catch (System.Text.EncoderFallbackException error)
        { throw new ArgumentException("Text values must contain valid Unicode.", nameof(value), error); }
        return new(CommunicationValueKind.Text, value);
    }

    public static CommunicationValue FromBytes(ReadOnlySpan<byte> value) => new(CommunicationValueKind.Bytes, value.ToArray());

    /// <summary>Returns a primitive value or a defensive copy of binary point data.</summary>
    public object ToObject() => _value is byte[] bytes ? bytes.ToArray() : _value;
}

/// <summary>A typed reading with explicit quality, reception time and connection fence.</summary>
public sealed class CommunicationSample
{
    private static readonly System.Text.UTF8Encoding StrictUtf8 = new(false, true);
    public CommunicationSample(CommunicationSessionId session, string pointId, long sequence,
        CommunicationQuality quality, CommunicationValue? value,
        DateTimeOffset receivedAt, DateTimeOffset? sourceTimestamp = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId);
        if (pointId.Length > 256 || pointId.Trim() != pointId)
            throw new ArgumentException("Point identity must be trimmed and at most 256 characters.", nameof(pointId));
        long identityBytes;
        try { identityBytes = (long)StrictUtf8.GetByteCount(pointId) + StrictUtf8.GetByteCount(session.DeviceId); }
        catch (System.Text.EncoderFallbackException) { throw new ArgumentException("Sample identities must contain valid Unicode.", nameof(pointId)); }
        if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
        if (!Enum.IsDefined(quality)) throw new ArgumentOutOfRangeException(nameof(quality));
        if (quality == CommunicationQuality.Good && value is null)
            throw new ArgumentException("A good reading must contain an actual typed value.", nameof(value));
        Session = session;
        PointId = pointId;
        Sequence = sequence;
        Quality = quality;
        Value = value;
        ReceivedAt = receivedAt;
        SourceTimestamp = sourceTimestamp;
        PayloadSizeBytes = identityBytes + (value?.PayloadSizeBytes ?? 0);
    }

    public CommunicationSessionId Session { get; }
    public string PointId { get; }
    public long Sequence { get; }
    public CommunicationQuality Quality { get; }
    public CommunicationValue? Value { get; }
    public DateTimeOffset ReceivedAt { get; }
    public DateTimeOffset? SourceTimestamp { get; }
    /// <summary>Logical bytes: UTF-8 device + point identities + typed value payload; not CLR/wire size.</summary>
    public long PayloadSizeBytes { get; }

    /// <summary>Uses the receiving clock, not a possibly unsynchronized device clock.</summary>
    public bool IsFreshAt(DateTimeOffset now, TimeSpan maximumAge)
    {
        if (maximumAge <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(maximumAge));
        return Quality == CommunicationQuality.Good && now >= ReceivedAt && now - ReceivedAt <= maximumAge;
    }
}
