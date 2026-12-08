namespace WinUI.DFUI.Communication.Abstractions;

public sealed class CommunicationSampleBatchLimits
{
    public CommunicationSampleBatchLimits(int maximumSamples = 256, int maximumPayloadBytes = 65_536)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        MaximumSamples = maximumSamples; MaximumPayloadBytes = maximumPayloadBytes;
    }
    public int MaximumSamples { get; }
    public int MaximumPayloadBytes { get; }
}

/// <summary>Immutable, bounded single-session batch with one sample per point. No read IO occurs.</summary>
public sealed class CommunicationSampleBatch
{
    public CommunicationSampleBatch(CommunicationSessionId session, IEnumerable<CommunicationSample> samples, CommunicationSampleBatchLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(samples); limits ??= new();
        var copy = new List<CommunicationSample>(); var points = new HashSet<string>(StringComparer.Ordinal); long bytes = 0;
        foreach (var sample in samples)
        {
            if (copy.Count == limits.MaximumSamples) throw new ArgumentException("Sample count budget exceeded.", nameof(samples));
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session) throw new ArgumentException("A sample batch must belong to one connection.", nameof(samples));
            if (!points.Add(sample.PointId)) throw new ArgumentException("Sample points must be unique within a batch.", nameof(samples));
            bytes += sample.PayloadSizeBytes;
            if (bytes > limits.MaximumPayloadBytes) throw new ArgumentException("Sample payload budget exceeded.", nameof(samples));
            copy.Add(sample);
        }
        if (copy.Count == 0) throw new ArgumentException("A sample batch must not be empty.", nameof(samples));
        Session = session; Samples = Array.AsReadOnly(copy.ToArray()); PayloadSizeBytes = bytes;
    }
    public CommunicationSessionId Session { get; }
    public IReadOnlyList<CommunicationSample> Samples { get; }
    public long PayloadSizeBytes { get; }
}
