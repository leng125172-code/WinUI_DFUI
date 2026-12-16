namespace WinUI.DFUI.Communication;

public enum CommunicationCommandCapacityAdmission { Granted, CountLimit, ByteLimit }
public sealed record CommunicationCommandCapacityReservation(CommunicationCommandCapacityAdmission Admission, CommunicationCommandCapacityLease? Lease);
public sealed record CommunicationCommandCapacitySnapshot(int Outstanding, long OutstandingBytes,
    int PeakOutstanding, long PeakOutstandingBytes, long Accepted, long Rejected)
{ public long CountLimitRejections { get; init; } public long ByteLimitRejections { get; init; } }

/// <summary>Host-wide accepted command budgets; includes queued, waiting-for-IO and executing work.</summary>
public sealed class CommunicationCommandCapacityOptions
{
    public CommunicationCommandCapacityOptions(int maximumOutstanding = 1024, long maximumOutstandingBytes = 16_777_216)
    {
        if (maximumOutstanding is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 1_073_741_824) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        MaximumOutstanding = maximumOutstanding; MaximumOutstandingBytes = maximumOutstandingBytes;
    }
    public int MaximumOutstanding { get; }
    public long MaximumOutstandingBytes { get; }
}

/// <summary>
/// Atomic, non-waiting logical-capacity accounting. No queues, IO, cancellation callbacks or
/// transport lifetime are owned here. A lease is held through actual command/callback drain;
/// never use cancellation of an outer wait as evidence that capacity can be returned.
/// </summary>
public sealed class CommunicationCommandCapacity
{
    private readonly object _gate = new();
    private readonly CommunicationCommandCapacityOptions _options;
    private int _outstanding, _peak;
    private long _bytes, _peakBytes, _accepted, _rejected, _countRejections, _byteRejections;

    public CommunicationCommandCapacity(CommunicationCommandCapacityOptions? options = null) => _options = options ?? new();
    public CommunicationCommandCapacitySnapshot GetSnapshot()
    { lock (_gate) return new(_outstanding, _bytes, _peak, _peakBytes, _accepted, _rejected)
        { CountLimitRejections = _countRejections, ByteLimitRejections = _byteRejections }; }

    public CommunicationCommandCapacityReservation TryReserve(int payloadBytes)
    {
        if (payloadBytes < 1) throw new ArgumentOutOfRangeException(nameof(payloadBytes));
        lock (_gate)
        {
            if (_outstanding == _options.MaximumOutstanding)
            { _rejected++; _countRejections++; return new(CommunicationCommandCapacityAdmission.CountLimit, null); }
            if (payloadBytes > _options.MaximumOutstandingBytes - _bytes)
            { _rejected++; _byteRejections++; return new(CommunicationCommandCapacityAdmission.ByteLimit, null); }
            var lease = new CommunicationCommandCapacityLease(this, payloadBytes);
            _outstanding++; _bytes += payloadBytes; _accepted++;
            _peak = Math.Max(_peak, _outstanding); _peakBytes = Math.Max(_peakBytes, _bytes);
            return new(CommunicationCommandCapacityAdmission.Granted, lease);
        }
    }
    internal void Release(int bytes)
    { lock (_gate) { _outstanding--; _bytes -= bytes; } }
}

public sealed class CommunicationCommandCapacityLease : IDisposable
{
    private readonly CommunicationCommandCapacity _owner;
    private readonly int _bytes;
    private int _released;
    internal CommunicationCommandCapacityLease(CommunicationCommandCapacity owner, int bytes) { _owner = owner; _bytes = bytes; }
    public void Dispose() { if (Interlocked.Exchange(ref _released, 1) == 0) _owner.Release(_bytes); }
}
