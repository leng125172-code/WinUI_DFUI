using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public sealed record CommunicationSampleSubscriptionSnapshot(CommunicationSessionId Session, bool Completed, bool Disposed,
    bool Reading, int BufferedSamples, long BufferedBytes, int PeakBufferedSamples, long PeakBufferedBytes,
    long Offered, long Delivered, long Coalesced, long Dropped, DateTimeOffset? OldestBufferedReceivedAt)
{
    public TimeSpan BufferedAgeAt(DateTimeOffset observedAt) => OldestBufferedReceivedAt is { } oldest && observedAt >= oldest ? observedAt - oldest : TimeSpan.Zero;
}
public sealed record CommunicationSampleReadResult(CommunicationSessionId Session, IReadOnlyList<CommunicationSample> Samples,
    bool Completed, CommunicationSampleSubscriptionSnapshot Statistics);

/// <summary>
/// Single-reader bounded telemetry buffer. Latest-per-point merging and drop-oldest are explicit;
/// this is not suitable for command, alarm or audit delivery. Async disposal waits the real reader
/// task before returning the Hub's subscription/buffer reservation. No producer callbacks exist.
/// </summary>
public sealed class CommunicationSampleSubscription : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSampleHub _hub;
    private readonly LinkedList<Buffered> _buffer = [];
    private Dictionary<string, LinkedListNode<Buffered>> _latest = new(StringComparer.Ordinal);
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private CommunicationSessionId _session;
    private Task _read = Task.CompletedTask;
    private bool _completed, _disposed, _reading;
    private long _bytes, _peakBytes, _offered, _delivered, _coalesced, _dropped;
    private int _peakCount;

    internal CommunicationSampleSubscription(CommunicationSampleHub hub, CommunicationSampleStream stream, CommunicationSampleSubscriptionOptions options)
    { _hub = hub; Stream = stream; Options = options; _session = stream.Current; }
    internal CommunicationSampleStream Stream { get; }
    internal CommunicationSampleSubscriptionOptions Options { get; }
    internal Task? Retirement;

    public CommunicationSampleSubscriptionSnapshot GetSnapshot()
    { lock (_gate) return Snapshot(); }
    private CommunicationSampleSubscriptionSnapshot Snapshot() => new(_session, _completed, _disposed, _reading || !_read.IsCompleted,
        _buffer.Count, _bytes, _peakCount, _peakBytes, _offered, _delivered, _coalesced, _dropped,
        _buffer.Count == 0 ? null : _buffer.Min(v => v.Sample.ReceivedAt));

    internal void Offer(CommunicationSample sample)
    {
        lock (_gate)
        {
            if (_completed || _disposed) return;
            _offered++;
            var bytes = sample.PayloadSizeBytes;
            // An oversized new sample must not flush an otherwise useful bounded buffer.
            if (bytes > Options.MaximumPayloadBytes) { _dropped++; return; }
            if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint && _latest.TryGetValue(sample.PointId, out var previous))
            { Remove(previous); _coalesced++; }
            while (_buffer.Count == Options.MaximumSamples || bytes > Options.MaximumPayloadBytes - _bytes)
            { Remove(_buffer.First!); _dropped++; }
            var node = _buffer.AddLast(new Buffered(sample, bytes)); _bytes += bytes;
            if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint) _latest.Add(sample.PointId, node);
            _peakBytes = Math.Max(_peakBytes, _bytes); _peakCount = Math.Max(_peakCount, _buffer.Count);
            _wake.Writer.TryWrite(true);
        }
    }
    private void Remove(LinkedListNode<Buffered> node)
    {
        _bytes -= node.Value.Bytes; _buffer.Remove(node);
        if (Options.Overflow == CommunicationSampleOverflow.LatestPerPoint) _latest.Remove(node.Value.Sample.PointId);
    }

    public Task<CommunicationSampleReadResult> ReadAsync(int maximumSamples = 128, CancellationToken cancellationToken = default)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_reading || !_read.IsCompleted) throw new InvalidOperationException("A subscription supports only one active reader.");
            if (_disposed) return Task.FromResult(new CommunicationSampleReadResult(_session, Array.Empty<CommunicationSample>(), true, Snapshot()));
            _reading = true;
            var read = ReadCoreAsync(maximumSamples, cancellationToken); _read = read; return read;
        }
    }
    private async Task<CommunicationSampleReadResult> ReadCoreAsync(int maximumSamples, CancellationToken token)
    {
        try
        {
            while (true)
            {
                lock (_gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (_disposed || (_completed && _buffer.Count == 0))
                        return new(_session, Array.Empty<CommunicationSample>(), true, Snapshot());
                    if (_buffer.Count != 0)
                    {
                        var count = Math.Min(maximumSamples, _buffer.Count);
                        var result = new CommunicationSample[count];
                        for (var index = 0; index < count; index++)
                        {
                            var first = _buffer.First!;
                            result[index] = first.Value.Sample;
                            Remove(first);
                            _delivered++;
                        }
                        return new(_session, Array.AsReadOnly(result), false, Snapshot());
                    }
                }
                await _wake.Reader.ReadAsync(token).ConfigureAwait(false);
            }
        }
        finally { lock (_gate) _reading = false; }
    }
    internal void Reset(CommunicationSessionId session)
    {
        lock (_gate)
        {
            _dropped += _buffer.Count; _buffer.Clear(); _latest.Clear(); _bytes = 0; _session = session;
            _wake.Writer.TryWrite(true);
        }
    }
    internal void Complete()
    { lock (_gate) { _completed = true; _wake.Writer.TryWrite(true); } }
    internal Task Close()
    {
        lock (_gate)
        {
            _disposed = true; _completed = true; _dropped += _buffer.Count;
            _buffer.Clear(); _latest = new(StringComparer.Ordinal); _bytes = 0; _wake.Writer.TryWrite(true);
            return _read;
        }
    }
    internal void ReleaseReaderReference()
    { lock (_gate) _read = Task.CompletedTask; }
    public ValueTask DisposeAsync() => new(_hub.Remove(this));
    private sealed record Buffered(CommunicationSample Sample, long Bytes);
}
