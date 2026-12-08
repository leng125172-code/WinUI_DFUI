using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>One explicitly configured polling point; addresses are adapter data, never log labels.</summary>
public sealed class CommunicationReadPoint
{
    private static readonly UTF8Encoding Utf8 = new(false, true);
    public CommunicationReadPoint(string pointId, string address, CommunicationValueKind kind, int maximumValueBytes = 1024)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pointId); ArgumentException.ThrowIfNullOrWhiteSpace(address);
        if (pointId.Length > 256 || pointId.Trim() != pointId) throw new ArgumentException("Invalid point identity.", nameof(pointId));
        if (address.Length > 1024 || address.Trim() != address) throw new ArgumentException("Invalid read address.", nameof(address));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (maximumValueBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumValueBytes));
        try { ConfigurationSizeBytes = (long)Utf8.GetByteCount(pointId) + Utf8.GetByteCount(address); }
        catch (EncoderFallbackException) { throw new ArgumentException("Read identities and addresses must contain valid Unicode."); }
        PointId = pointId; Address = address; Kind = kind; MaximumValueBytes = maximumValueBytes;
    }
    public string PointId { get; }
    public string Address { get; }
    public CommunicationValueKind Kind { get; }
    public int MaximumValueBytes { get; }
    public long ConfigurationSizeBytes { get; }
}

/// <summary>Bounded immutable polling contract, not a universal contract for servers or message channels.</summary>
public sealed class CommunicationReadPlan
{
    public CommunicationReadPlan(IEnumerable<CommunicationReadPoint> points, CommunicationSampleBatchLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(points); Limits = limits ?? new();
        var copy = new Dictionary<string, CommunicationReadPoint>(StringComparer.Ordinal); long bytes = 0;
        foreach (var point in points)
        {
            if (copy.Count == Limits.MaximumSamples) throw new ArgumentException("Read point count budget exceeded.", nameof(points));
            ArgumentNullException.ThrowIfNull(point);
            if (!copy.TryAdd(point.PointId, point)) throw new ArgumentException("Duplicate polling point.", nameof(points));
            bytes += point.ConfigurationSizeBytes;
            if (bytes > 65_536) throw new ArgumentException("Read configuration byte budget exceeded.", nameof(points));
        }
        if (copy.Count == 0) throw new ArgumentException("Polling requires at least one point.", nameof(points));
        Points = new System.Collections.ObjectModel.ReadOnlyDictionary<string, CommunicationReadPoint>(copy);
        ConfigurationSizeBytes = bytes;
    }
    public IReadOnlyDictionary<string, CommunicationReadPoint> Points { get; }
    public CommunicationSampleBatchLimits Limits { get; }
    public long ConfigurationSizeBytes { get; }
}

/// <summary>
/// Optional session-owned polling executor. Return exactly one sample per configured point, including
/// explicit bad-quality/null evidence for failed points, and only after original IO has actually ended.
/// Respect plan count/type/byte bounds before allocating variable-size results. Protocol PDU grouping,
/// addresses and decoding belong to the adapter. No callbacks or detached acquisition tasks.
/// </summary>
public interface ICommunicationReadExecutor
{
    Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken cancellationToken);
}
