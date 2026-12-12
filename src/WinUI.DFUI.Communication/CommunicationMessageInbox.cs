using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationMessageAdmission
{
    Accepted,
    WrongSession,
    OldSequence,
    RouteCapacityFull,
    BufferFull,
    MessageTooLarge,
    Closed
}

public sealed class CommunicationMessageInboxOptions
{
    public CommunicationMessageInboxOptions(int maximumMessages = 128, int maximumBufferedBytes = 4_194_304,
        int maximumRoutes = 256)
    {
        if (maximumMessages is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumMessages));
        if (maximumBufferedBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumBufferedBytes));
        if (maximumRoutes is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumRoutes));
        MaximumMessages = maximumMessages;
        MaximumBufferedBytes = maximumBufferedBytes;
        MaximumRoutes = maximumRoutes;
    }

    public int MaximumMessages { get; }
    public int MaximumBufferedBytes { get; }
    public int MaximumRoutes { get; }
}

public sealed record CommunicationMessageInboxSnapshot(CommunicationSessionId Session, bool Completed, bool Disposed,
    bool Reading, int BufferedMessages, long BufferedBytes, int Routes, long Accepted, long Delivered,
    long RejectedOldSequence, long RejectedCapacity, long RejectedWrongSession, long UndeliveredOnDispose);

public sealed record CommunicationMessageReadResult(CommunicationSessionId Session,
    IReadOnlyList<CommunicationMessageEnvelope> Messages, bool Completed, CommunicationMessageInboxSnapshot Statistics);

/// <summary>
/// One-session, one-reader, bounded application-message buffer. Capacity exhaustion rejects the
/// new message explicitly; this buffer never coalesces messages or silently drops old ones. The
/// transport must decide whether to apply backpressure, nack, or fail before acknowledging a peer.
/// Complete leaves accepted messages available to the reader. Dispose reports and discards any
/// undelivered messages, wakes and joins its active reader, then releases references.
/// </summary>
public sealed class CommunicationMessageInbox : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly CommunicationMessageInboxOptions _options;
    private readonly Queue<CommunicationMessageEnvelope> _buffer = new();
    private readonly Dictionary<string, long> _lastSequences = new(StringComparer.Ordinal);
    // Wakeups may coalesce; messages remain in the bounded queue above.
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private Task _read = Task.CompletedTask;
    private Task? _disposal;
    private bool _completed, _disposed, _reading;
    private long _bytes, _accepted, _delivered, _oldSequence, _capacity, _wrongSession, _undelivered;

    public CommunicationMessageInbox(CommunicationSessionId session, CommunicationMessageInboxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        _session = session;
        _options = options ?? new();
    }

    public CommunicationSessionId Session => _session;

    public CommunicationMessageInboxSnapshot GetSnapshot()
    { lock (_gate) return Snapshot(); }

    private CommunicationMessageInboxSnapshot Snapshot() => new(_session, _completed, _disposed,
        _reading || !_read.IsCompleted, _buffer.Count, _bytes, _lastSequences.Count, _accepted,
        _delivered, _oldSequence, _capacity, _wrongSession, _undelivered);

    public CommunicationMessageAdmission TryOffer(CommunicationMessageEnvelope message)
    {
        ArgumentNullException.ThrowIfNull(message);
        lock (_gate)
        {
            if (_completed || _disposed) return CommunicationMessageAdmission.Closed;
            if (message.Session != _session)
            { _wrongSession++; return CommunicationMessageAdmission.WrongSession; }
            if (_lastSequences.TryGetValue(message.RouteId, out var last) && message.Sequence <= last)
            { _oldSequence++; return CommunicationMessageAdmission.OldSequence; }
            if (message.PayloadSizeBytes > _options.MaximumBufferedBytes)
            { _capacity++; return CommunicationMessageAdmission.MessageTooLarge; }
            if (!_lastSequences.ContainsKey(message.RouteId) && _lastSequences.Count == _options.MaximumRoutes)
            { _capacity++; return CommunicationMessageAdmission.RouteCapacityFull; }
            if (_buffer.Count == _options.MaximumMessages || message.PayloadSizeBytes > _options.MaximumBufferedBytes - _bytes)
            { _capacity++; return CommunicationMessageAdmission.BufferFull; }
            _lastSequences[message.RouteId] = message.Sequence;
            _buffer.Enqueue(message); _bytes += message.PayloadSizeBytes; _accepted++;
            _wake.Writer.TryWrite(true);
            return CommunicationMessageAdmission.Accepted;
        }
    }

    public Task<CommunicationMessageReadResult> ReadAsync(int maximumMessages = 128,
        CancellationToken cancellationToken = default)
    {
        if (maximumMessages is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumMessages));
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (_disposed) return Task.FromResult(new CommunicationMessageReadResult(_session,
                Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot()));
            if (_reading || !_read.IsCompleted) throw new InvalidOperationException("An inbox supports one active reader.");
            _reading = true;
            var read = ReadCoreAsync(maximumMessages, cancellationToken);
            _read = read;
            return read;
        }
    }

    private async Task<CommunicationMessageReadResult> ReadCoreAsync(int maximumMessages, CancellationToken token)
    {
        try
        {
            while (true)
            {
                lock (_gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (_disposed) return new(_session, Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot());
                    if (_buffer.Count != 0)
                    {
                        var count = Math.Min(maximumMessages, _buffer.Count);
                        var messages = new CommunicationMessageEnvelope[count];
                        for (var index = 0; index < count; index++)
                        {
                            var message = _buffer.Dequeue();
                            messages[index] = message;
                            _bytes -= message.PayloadSizeBytes;
                            _delivered++;
                        }
                        return new(_session, Array.AsReadOnly(messages), false, Snapshot());
                    }
                    if (_completed) return new(_session, Array.Empty<CommunicationMessageEnvelope>(), true, Snapshot());
                }
                await _wake.Reader.ReadAsync(token).ConfigureAwait(false);
            }
        }
        finally { lock (_gate) _reading = false; }
    }

    public void Complete()
    { lock (_gate) { _completed = true; _wake.Writer.TryWrite(true); } }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            if (_disposal is not null) return new(_disposal);
            _disposed = true; _completed = true;
            _undelivered += _buffer.Count; _buffer.Clear(); _bytes = 0;
            _lastSequences.Clear(); _wake.Writer.TryWrite(true);
            return new(_disposal = DisposeCoreAsync(_read));
        }
    }

    private async Task DisposeCoreAsync(Task read)
    {
        try { await read.ConfigureAwait(false); }
        catch { /* The reader owns its cancellation or failure; only its actual completion matters here. */ }
        lock (_gate) _read = Task.CompletedTask;
    }
}
