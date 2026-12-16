using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationSampleOverflow { LatestPerPoint, DropOldest }
public enum CommunicationSampleStreamAdmission { Created, DuplicateDevice, CapacityFull, Closed }
public enum CommunicationSampleSubscriptionAdmission { Created, CapacityFull, Closed, NotReady, WrongSession, PollingDisabled, NotSupported }
public enum CommunicationSamplePublishAdmission { Accepted, WrongSession, UnknownPoint, Closed }
public enum CommunicationSampleSessionChange { Replaced, AlreadyCurrent, Rejected, Closed }
public sealed record CommunicationSampleStreamRegistration(CommunicationSampleStreamAdmission Admission, CommunicationSampleStream? Stream);
public sealed record CommunicationSampleSubscriptionRegistration(CommunicationSampleSubscriptionAdmission Admission, CommunicationSampleSubscription? Subscription);
public sealed record CommunicationSamplePublishResult(CommunicationSamplePublishAdmission Admission, int AcceptedSamples, int RejectedSequenceSamples, int Subscribers);
public sealed record CommunicationSampleHubSnapshot(bool Closed, int Streams, int Points, long PointIdentityBytes, int Subscriptions, long ReservedBufferBytes,
    long AcceptedSamples, long RejectedSessionBatches, long RejectedSequenceSamples, long RejectedPointBatches, long UnobservedSamples, long RejectedRegistrations);
public sealed record CommunicationSampleStreamSnapshot(CommunicationSessionId Session, bool Completed, int Points, int Subscriptions);

public sealed class CommunicationSampleHubOptions
{
    public CommunicationSampleHubOptions(int maximumStreams = 256, int maximumPoints = 65_536, long maximumPointIdentityBytes = 4_194_304,
        int maximumSubscriptions = 256, long maximumReservedBufferBytes = 16_777_216, int maximumSubscriptionsPerStream = 16)
    {
        if (maximumStreams is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumStreams));
        if (maximumPoints is < 1 or > 1_048_576) throw new ArgumentOutOfRangeException(nameof(maximumPoints));
        if (maximumPointIdentityBytes is < 1 or > 67_108_864) throw new ArgumentOutOfRangeException(nameof(maximumPointIdentityBytes));
        if (maximumSubscriptions is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSubscriptions));
        if (maximumReservedBufferBytes is < 1 or > 1_073_741_824) throw new ArgumentOutOfRangeException(nameof(maximumReservedBufferBytes));
        if (maximumSubscriptionsPerStream is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(maximumSubscriptionsPerStream));
        MaximumStreams = maximumStreams; MaximumPoints = maximumPoints; MaximumPointIdentityBytes = maximumPointIdentityBytes;
        MaximumSubscriptions = maximumSubscriptions; MaximumReservedBufferBytes = maximumReservedBufferBytes; MaximumSubscriptionsPerStream = maximumSubscriptionsPerStream;
    }
    public int MaximumStreams { get; }
    public int MaximumPoints { get; }
    public long MaximumPointIdentityBytes { get; }
    public int MaximumSubscriptions { get; }
    public long MaximumReservedBufferBytes { get; }
    public int MaximumSubscriptionsPerStream { get; }
}

public sealed class CommunicationSampleSubscriptionOptions
{
    public CommunicationSampleSubscriptionOptions(int maximumSamples = 128, int maximumPayloadBytes = 65_536, CommunicationSampleOverflow overflow = CommunicationSampleOverflow.LatestPerPoint)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        if (!Enum.IsDefined(overflow)) throw new ArgumentOutOfRangeException(nameof(overflow));
        MaximumSamples = maximumSamples; MaximumPayloadBytes = maximumPayloadBytes; Overflow = overflow;
    }
    public int MaximumSamples { get; }
    public int MaximumPayloadBytes { get; }
    public CommunicationSampleOverflow Overflow { get; }
}

/// <summary>
/// Bounded explicit telemetry primitive, not a poller/driver or a command/alarm/audit channel.
/// Registered point identities fence sequence memory. No publisher callbacks or background tasks.
/// Construction/registration is cold. Supervisor may explicitly configure owner-scoped polling;
/// the Hub itself does not own SDK calls or producers.
/// </summary>
public sealed class CommunicationSampleHub : IAsyncDisposable
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly object _gate = new();
    private readonly CommunicationSampleHubOptions _options;
    private readonly Dictionary<string, CommunicationSampleStream> _streams = new(StringComparer.Ordinal);
    private readonly HashSet<CommunicationSampleSubscription> _subscriptions = [];
    private int _points;
    private long _identityBytes, _reservedBytes, _accepted, _wrongSession, _oldSequence, _wrongPoint, _unobserved, _rejectedRegistrations;
    private bool _closed;
    private Task? _disposal;

    public CommunicationSampleHub(CommunicationSampleHubOptions? options = null) => _options = options ?? new();
    public CommunicationSampleHubSnapshot GetSnapshot()
    { lock (_gate) return new(_closed, _streams.Count, _points, _identityBytes, _subscriptions.Count, _reservedBytes,
        _accepted, _wrongSession, _oldSequence, _wrongPoint, _unobserved, _rejectedRegistrations); }

    public CommunicationSampleStreamRegistration TryCreateStream(CommunicationSessionId session, IEnumerable<string> pointIds)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(pointIds);
        var points = new Dictionary<string, long>(StringComparer.Ordinal); long bytes = IdentityBytes(session.DeviceId);
        foreach (var point in pointIds)
        {
            if (points.Count == 4096) throw new ArgumentException("Stream point budget exceeded.", nameof(pointIds));
            bytes += IdentityBytes(point);
            if (bytes > 65_536) throw new ArgumentException("Stream identity byte budget exceeded.", nameof(pointIds));
            if (!points.TryAdd(point, -1)) throw new ArgumentException("Stream points must be unique.", nameof(pointIds));
        }
        if (points.Count == 0) throw new ArgumentException("A stream needs registered points.", nameof(pointIds));
        lock (_gate)
        {
            if (_closed) return new(CommunicationSampleStreamAdmission.Closed, null);
            if (_streams.ContainsKey(session.DeviceId)) return new(CommunicationSampleStreamAdmission.DuplicateDevice, null);
            if (_streams.Count == _options.MaximumStreams || points.Count > _options.MaximumPoints - _points || bytes > _options.MaximumPointIdentityBytes - _identityBytes)
            { _rejectedRegistrations++; return new(CommunicationSampleStreamAdmission.CapacityFull, null); }
            var stream = new CommunicationSampleStream(this, session, points, bytes); _streams.Add(session.DeviceId, stream);
            _points += points.Count; _identityBytes += bytes; return new(CommunicationSampleStreamAdmission.Created, stream);
        }
    }

    internal CommunicationSampleStreamSnapshot Snapshot(CommunicationSampleStream stream)
    { lock (_gate) return new(stream.Current, stream.Completed, stream.Sequences.Count, stream.Reservations); }

    internal CommunicationSampleSubscriptionRegistration Subscribe(CommunicationSampleStream stream, CommunicationSampleSubscriptionOptions options)
    {
        lock (_gate)
        {
            if (_closed || stream.Completed) return new(CommunicationSampleSubscriptionAdmission.Closed, null);
            if (_subscriptions.Count == _options.MaximumSubscriptions || stream.Reservations == _options.MaximumSubscriptionsPerStream || options.MaximumPayloadBytes > _options.MaximumReservedBufferBytes - _reservedBytes)
            { _rejectedRegistrations++; return new(CommunicationSampleSubscriptionAdmission.CapacityFull, null); }
            var subscription = new CommunicationSampleSubscription(this, stream, options);
            _subscriptions.Add(subscription); stream.Subscribers.Add(subscription); stream.Reservations++; _reservedBytes += options.MaximumPayloadBytes;
            return new(CommunicationSampleSubscriptionAdmission.Created, subscription);
        }
    }

    internal CommunicationSamplePublishResult Publish(CommunicationSampleStream stream, CommunicationSampleBatch batch)
    {
        lock (_gate)
        {
            if (_closed || stream.Completed) return new(CommunicationSamplePublishAdmission.Closed, 0, 0, 0);
            if (batch.Session != stream.Current) { _wrongSession++; return new(CommunicationSamplePublishAdmission.WrongSession, 0, 0, stream.Subscribers.Count); }
            if (batch.Samples.Any(s => !stream.Sequences.ContainsKey(s.PointId)))
            { _wrongPoint++; return new(CommunicationSamplePublishAdmission.UnknownPoint, 0, 0, stream.Subscribers.Count); }
            var accepted = 0; var rejected = 0;
            foreach (var sample in batch.Samples)
            {
                if (sample.Sequence <= stream.Sequences[sample.PointId]) { rejected++; continue; }
                stream.Sequences[sample.PointId] = sample.Sequence; accepted++;
                foreach (var subscriber in stream.Subscribers) subscriber.Offer(sample);
            }
            _accepted += accepted; _oldSequence += rejected;
            if (stream.Subscribers.Count == 0) _unobserved += accepted;
            return new(CommunicationSamplePublishAdmission.Accepted, accepted, rejected, stream.Subscribers.Count);
        }
    }

    internal CommunicationSampleSessionChange Replace(CommunicationSampleStream stream, CommunicationSessionId session)
    {
        _ = IdentityBytes(session.DeviceId);
        lock (_gate)
        {
            if (_closed || stream.Completed) return CommunicationSampleSessionChange.Closed;
            if (session == stream.Current) return CommunicationSampleSessionChange.AlreadyCurrent;
            if (session.DeviceId != stream.Current.DeviceId || session.Generation <= stream.Current.Generation || session.ConnectionId == stream.Current.ConnectionId)
                return CommunicationSampleSessionChange.Rejected;
            stream.Current = session;
            foreach (var key in stream.Sequences.Keys) stream.Sequences[key] = -1;
            foreach (var subscriber in stream.Subscribers) subscriber.Reset(session);
            return CommunicationSampleSessionChange.Replaced;
        }
    }

    internal void Complete(CommunicationSampleStream stream)
    {
        lock (_gate)
        {
            stream.Completed = true;
            foreach (var subscriber in stream.Subscribers) subscriber.Complete();
        }
    }

    internal Task Remove(CommunicationSampleSubscription subscription)
    {
        lock (_gate)
        {
            if (subscription.Retirement is not null) return subscription.Retirement;
            subscription.Stream.Subscribers.Remove(subscription);
            var read = subscription.Close();
            return subscription.Retirement = RetireAsync(subscription, read);
        }
    }
    private async Task RetireAsync(CommunicationSampleSubscription subscription, Task read)
    {
        try { await read.ConfigureAwait(false); } catch { /* The reader's actual task ended; cancellation/errors belong to its caller. */ }
        subscription.ReleaseReaderReference(); read = Task.CompletedTask;
        lock (_gate)
        {
            if (!_subscriptions.Remove(subscription)) return;
            _reservedBytes -= subscription.Options.MaximumPayloadBytes; subscription.Stream.Reservations--;
        }
    }

    internal Task Remove(CommunicationSampleStream stream)
    {
        lock (_gate)
        {
            if (stream.Retirement is not null) return stream.Retirement;
            stream.Completed = true;
            var retirements = _subscriptions.Where(s => s.Stream == stream).ToArray().Select(Remove).ToArray();
            return stream.Retirement = RetireStreamAsync(stream, retirements);
        }
    }
    private async Task RetireStreamAsync(CommunicationSampleStream stream, Task[] retirements)
    {
        await Task.WhenAll(retirements).ConfigureAwait(false);
        lock (_gate)
        {
            if (!_streams.TryGetValue(stream.Current.DeviceId, out var current) || current != stream) return;
            _streams.Remove(stream.Current.DeviceId); _points -= stream.Sequences.Count; _identityBytes -= stream.IdentityBytes;
            stream.Sequences = new(StringComparer.Ordinal);
        }
    }
    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _closed = true;
            return new(_disposal ??= Task.WhenAll(_streams.Values.ToArray().Select(Remove)));
        }
    }
    private static int IdentityBytes(string identity)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identity);
        if (identity.Length > 256 || identity.Trim() != identity || identity.Any(char.IsControl)) throw new ArgumentException("Invalid sample identity.", nameof(identity));
        try { return StrictUtf8.GetByteCount(identity); }
        catch (EncoderFallbackException) { throw new ArgumentException("Sample identities must contain valid Unicode.", nameof(identity)); }
    }
}

public sealed class CommunicationSampleStream : IAsyncDisposable
{
    private readonly CommunicationSampleHub _hub;
    internal CommunicationSampleStream(CommunicationSampleHub hub, CommunicationSessionId session, Dictionary<string, long> points, long identityBytes)
    { _hub = hub; Current = session; Sequences = points; IdentityBytes = identityBytes; }
    internal CommunicationSessionId Current;
    internal Dictionary<string, long> Sequences;
    internal readonly long IdentityBytes;
    internal readonly HashSet<CommunicationSampleSubscription> Subscribers = [];
    internal bool Completed;
    internal int Reservations;
    internal Task? Retirement;
    public CommunicationSampleStreamSnapshot GetSnapshot() => _hub.Snapshot(this);
    public CommunicationSampleSubscriptionRegistration TrySubscribe(CommunicationSampleSubscriptionOptions? options = null) => _hub.Subscribe(this, options ?? new());
    public CommunicationSamplePublishResult Publish(CommunicationSampleBatch batch) { ArgumentNullException.ThrowIfNull(batch); return _hub.Publish(this, batch); }
    public CommunicationSampleSessionChange TryReplaceSession(CommunicationSessionId session) { ArgumentNullException.ThrowIfNull(session); return _hub.Replace(this, session); }
    public void Complete() => _hub.Complete(this);
    public ValueTask DisposeAsync() => new(_hub.Remove(this));
}
