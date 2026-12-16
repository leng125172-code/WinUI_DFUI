using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationPublishAdmission
{
    Accepted, QueueFull, Stopping, WrongSession, DuplicateOperation,
    DeduplicationCapacityReached, Cancelled, PublishingDisabled, NotReady, NotSupported
}

public sealed class CommunicationPublishQueueOptions
{
    public CommunicationPublishQueueOptions(int maximumOutstanding = 64,
        int maximumOutstandingBytes = 4_194_304, int maximumRememberedOperations = 4096)
    {
        if (maximumOutstanding is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        if (maximumRememberedOperations is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumRememberedOperations));
        MaximumOutstanding = maximumOutstanding;
        MaximumOutstandingBytes = maximumOutstandingBytes;
        MaximumRememberedOperations = maximumRememberedOperations;
    }
    public int MaximumOutstanding { get; }
    public int MaximumOutstandingBytes { get; }
    public int MaximumRememberedOperations { get; }
}

public sealed record CommunicationPublishQueueSnapshot(bool Started, bool Stopping, int Outstanding,
    long OutstandingBytes, int Queued, bool Executing, int RememberedOperations,
    long Accepted, long Rejected, long Completed, long CancellationCallbackFailures);

public sealed class CommunicationPublishTicket
{
    private readonly TaskCompletionSource<CommunicationPublishProgress> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal CommunicationPublishTicket(CommunicationPublishRequest request) => Attempt = new(request);
    public CommunicationPublishAttempt Attempt { get; }
    public Task<CommunicationPublishProgress> Completion => _completion.Task;
    internal void Complete() => _completion.TrySetResult(Attempt.GetSnapshot());
}

public sealed record CommunicationPublishSubmission(CommunicationPublishAdmission Admission,
    CommunicationPublishTicket Ticket);

/// <summary>
/// Explicit one-session bounded message-publish queue. Start creates one worker. A caller retains
/// the publisher and transport until Stop completes: a cancelled or indeterminate send never
/// releases its IO lease before the original PublishAsync and cancellation callbacks return.
/// Protocol acknowledgement is separate from downstream delivery or business processing.
/// </summary>
public sealed class CommunicationPublishQueue : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationMessagePublisher _publisher;
    private readonly CommunicationIoBudget _budget;
    private readonly CommunicationPublishQueueOptions _options;
    private readonly CommunicationIoKind _kind;
    private readonly SemaphoreSlim? _serial;
    private readonly Queue<Entry> _pending = [];
    private readonly HashSet<Guid> _remembered = [];
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
    { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? _worker;
    private Entry? _active;
    private bool _stopping;
    private int _outstanding;
    private long _bytes, _accepted, _rejected, _completed, _callbackFailures;

    public CommunicationPublishQueue(CommunicationSessionId session, ICommunicationMessagePublisher publisher,
        CommunicationIoBudget budget, CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind kind = CommunicationIoKind.Asynchronous)
        : this(session, publisher, budget, options, kind, null) { }

    internal CommunicationPublishQueue(CommunicationSessionId session, ICommunicationMessagePublisher publisher,
        CommunicationIoBudget budget, CommunicationPublishQueueOptions? options,
        CommunicationIoKind kind, SemaphoreSlim? serial)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(publisher);
        ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        _session = session; _publisher = publisher; _budget = budget;
        _options = options ?? new(); _kind = kind; _serial = serial;
    }

    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }

    public CommunicationPublishQueueSnapshot GetSnapshot()
    { lock (_gate) return new(_worker is not null, _stopping, _outstanding, _bytes,
        _pending.Count, _active is not null, _remembered.Count, _accepted, _rejected, _completed, _callbackFailures); }

    public void Start()
    {
        lock (_gate)
        {
            if (_stopping) throw new InvalidOperationException("A stopped publisher cannot restart.");
            _worker ??= Task.Run(RunAsync);
        }
    }

    public CommunicationPublishSubmission TryEnqueue(CommunicationPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            var admission = _stopping ? CommunicationPublishAdmission.Stopping :
                request.Session != _session ? CommunicationPublishAdmission.WrongSession :
                cancellationToken.IsCancellationRequested ? CommunicationPublishAdmission.Cancelled :
                _remembered.Contains(request.OperationId) ? CommunicationPublishAdmission.DuplicateOperation :
                _remembered.Count == _options.MaximumRememberedOperations ? CommunicationPublishAdmission.DeduplicationCapacityReached :
                _outstanding == _options.MaximumOutstanding || request.PayloadSizeBytes > _options.MaximumOutstandingBytes - _bytes
                    ? CommunicationPublishAdmission.QueueFull : CommunicationPublishAdmission.Accepted;
            if (admission != CommunicationPublishAdmission.Accepted)
            { _rejected++; return Reject(request, admission); }
            _pending.EnsureCapacity(_pending.Count + 1);
            OperationHistory.ReserveNext(_remembered, _options.MaximumRememberedOperations);
            var ticket = new CommunicationPublishTicket(request);
            var entry = new Entry(ticket, cancellationToken);
            _remembered.Add(request.OperationId);
            _outstanding++; _bytes += request.PayloadSizeBytes; _accepted++;
            _pending.Enqueue(entry); _wake.Writer.TryWrite(true);
            return new(admission, ticket);
        }
    }

    internal static CommunicationPublishSubmission Reject(CommunicationPublishRequest request,
        CommunicationPublishAdmission admission)
    {
        var ticket = new CommunicationPublishTicket(request);
        ticket.Attempt.TryRejectBeforeSend(admission switch
        {
            CommunicationPublishAdmission.Stopping => CommunicationPublishFailure.Stopping,
            CommunicationPublishAdmission.PublishingDisabled => CommunicationPublishFailure.PermissionDenied,
            CommunicationPublishAdmission.NotReady => CommunicationPublishFailure.NotReady,
            CommunicationPublishAdmission.NotSupported => CommunicationPublishFailure.UnsupportedOperation,
            CommunicationPublishAdmission.WrongSession => CommunicationPublishFailure.WrongSession,
            CommunicationPublishAdmission.DuplicateOperation => CommunicationPublishFailure.DuplicateOperation,
            CommunicationPublishAdmission.DeduplicationCapacityReached => CommunicationPublishFailure.DeduplicationCapacityReached,
            CommunicationPublishAdmission.Cancelled => CommunicationPublishFailure.Cancelled,
            _ => CommunicationPublishFailure.QueueFull
        });
        ticket.Complete();
        return new(admission, ticket);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        Entry[] entries;
        lock (_gate)
        {
            _stopping = true;
            entries = _active is null ? _pending.ToArray() : [.. _pending, _active];
            _worker ??= Task.Run(RunAsync);
            _wake.Writer.TryWrite(true);
        }
        foreach (var entry in entries) entry.Cancel(CommunicationPublishFailure.Stopping);
        return Completion.WaitAsync(cancellationToken);
    }

    public ValueTask DisposeAsync() => new(StopAsync());

    private async Task RunAsync()
    {
        while (true)
        {
            Entry? entry; bool stopping;
            lock (_gate)
            {
                entry = _pending.TryDequeue(out var next) ? next : null;
                _active = entry; stopping = _stopping;
                if (entry is null && stopping) { _completion.TrySetResult(); return; }
            }
            if (entry is null) { await _wake.Reader.ReadAsync().ConfigureAwait(false); continue; }
            if (stopping) entry.Cancel(CommunicationPublishFailure.Stopping);
            await ExecuteAsync(entry).ConfigureAwait(false);
            lock (_gate)
            {
                _active = null; _outstanding--; _bytes -= entry.Ticket.Attempt.Request.PayloadSizeBytes;
                _completed++;
                if (entry.CallbackFailed) _callbackFailures++;
            }
            entry.Ticket.Complete();
        }
    }

    private async Task ExecuteAsync(Entry entry)
    {
        CommunicationIoLease? lease = null;
        var ownsSerial = false;
        try
        {
            if (entry.Reason == CommunicationPublishFailure.None)
            {
                if (_serial is not null)
                { await _serial.WaitAsync(entry.Token).ConfigureAwait(false); ownsSerial = true; }
                var acquisition = await _budget.AcquireAsync(_kind, entry.Token).ConfigureAwait(false);
                lease = acquisition.Lease;
                if (acquisition.Admission != CommunicationIoAdmission.Granted)
                    entry.Ticket.Attempt.TryRejectBeforeSend(acquisition.Admission == CommunicationIoAdmission.Stopping
                        ? CommunicationPublishFailure.Stopping : CommunicationPublishFailure.BudgetUnavailable);
                else if (entry.Reason == CommunicationPublishFailure.None && entry.Ticket.Attempt.TryBeginSend(_session))
                    await _publisher.PublishAsync(entry.Ticket.Attempt, entry.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (entry.Reason != CommunicationPublishFailure.None) { }
        catch { Settle(entry.Ticket.Attempt, CommunicationPublishFailure.TransportFailure); }
        finally
        {
            try
            {
                await entry.CloseAsync().ConfigureAwait(false);
                if (entry.CallbackFailed) Settle(entry.Ticket.Attempt, CommunicationPublishFailure.CancellationCallbackFailed);
                else if (entry.Ticket.Attempt.GetSnapshot().Stage == CommunicationPublishStage.Sent)
                    Settle(entry.Ticket.Attempt, CommunicationPublishFailure.IncompleteEvidence);
            }
            finally { lease?.Dispose(); if (ownsSerial) _serial!.Release(); }
        }
    }

    private void Settle(CommunicationPublishAttempt attempt, CommunicationPublishFailure reason)
    {
        attempt.TryRejectBeforeSend(reason);
        attempt.TryMarkIndeterminate(_session, reason);
    }

    private sealed class Entry
    {
        private readonly object _gate = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly CancellationTokenRegistration _caller;
        private readonly Lazy<Task> _cancel;
        private CommunicationPublishFailure _reason;
        private bool _closed;

        public Entry(CommunicationPublishTicket ticket, CancellationToken caller)
        {
            Ticket = ticket;
            _cancel = new(() => Task.Run(CancelAsync), LazyThreadSafetyMode.ExecutionAndPublication);
            _caller = caller.UnsafeRegister(_ => Cancel(CommunicationPublishFailure.Cancelled), null);
        }
        public CommunicationPublishTicket Ticket { get; }
        public CancellationToken Token => _cancellation.Token;
        public CommunicationPublishFailure Reason { get { lock (_gate) return _reason; } }
        public bool CallbackFailed { get; private set; }
        public void Cancel(CommunicationPublishFailure reason)
        {
            lock (_gate)
            {
                if (_closed || _reason != CommunicationPublishFailure.None) return;
                _reason = reason;
                Ticket.Attempt.TryRejectBeforeSend(reason);
                Ticket.Attempt.TryMarkIndeterminate(Ticket.Attempt.Request.Session, reason);
                _ = _cancel.Value;
            }
        }
        private async Task CancelAsync()
        { try { await _cancellation.CancelAsync().ConfigureAwait(false); } catch { CallbackFailed = true; } }
        public async Task CloseAsync()
        {
            await _caller.DisposeAsync().ConfigureAwait(false);
            Task? cancel;
            lock (_gate) { _closed = true; cancel = _cancel.IsValueCreated ? _cancel.Value : null; }
            if (cancel is not null) await cancel.ConfigureAwait(false);
            _cancellation.Dispose();
        }
    }
}
