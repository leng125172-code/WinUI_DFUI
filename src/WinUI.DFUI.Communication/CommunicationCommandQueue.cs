using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public enum CommunicationCommandAdmission { Accepted, QueueFull, Stopping, WrongSession, DuplicateOperation, DeduplicationCapacityReached, Cancelled, WritesDisabled, NotReady, NotSupported, HostCapacityFull }
public enum CommunicationCommandFailure { None, AdmissionRejected, Cancelled, Stopping, ExecutorFailed, IncompleteEvidence, BudgetUnavailable, CancellationCallbackFailed }
public sealed record CommunicationCommandResult(Guid OperationId, CommunicationSessionId Session,
    CommunicationCommandFailure Failure, IReadOnlyDictionary<string, CommunicationPointWriteProgress> Progress);
public sealed record CommunicationCommandSubmission(CommunicationCommandAdmission Admission, CommunicationCommandTicket Ticket);
public sealed record CommunicationCommandQueueSnapshot(bool Started, bool Stopping, int Outstanding, long OutstandingBytes,
    int Queued, bool Executing, int RememberedOperations, long Accepted, long Rejected, long Completed);

public sealed class CommunicationCommandQueueOptions
{
    public CommunicationCommandQueueOptions(int maximumOutstanding = 64, int maximumOutstandingBytes = 4_194_304, int maximumRememberedOperations = 4096)
    {
        if (maximumOutstanding is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        if (maximumRememberedOperations is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumRememberedOperations));
        MaximumOutstanding = maximumOutstanding; MaximumOutstandingBytes = maximumOutstandingBytes; MaximumRememberedOperations = maximumRememberedOperations;
    }
    public int MaximumOutstanding { get; }
    public int MaximumOutstandingBytes { get; }
    public int MaximumRememberedOperations { get; }
}

public sealed class CommunicationCommandTicket
{
    private readonly TaskCompletionSource<CommunicationCommandResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal CommunicationCommandTicket(CommunicationWriteRequest request) => Attempt = new(request);
    internal CommunicationWriteAttempt Attempt { get; }
    public Task<CommunicationCommandResult> Completion => _completion.Task;
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> GetSnapshot() => Attempt.GetSnapshot();
    internal CommunicationCommandResult Result(CommunicationCommandFailure failure) =>
        new(Attempt.Request.OperationId, Attempt.Request.Session, failure, Attempt.GetSnapshot());
    internal void Complete(CommunicationCommandResult result) => _completion.TrySetResult(result);
}

/// <summary>
/// Explicit single-session scheduling primitive. Construction is cold; Start creates one fixed
/// background worker. The caller retains executor/scope/transport until Completion after Stop.
/// SessionOwner can own this queue. Standalone callers retain executor lifetime themselves.
/// Authorization, audit, readback and reconnect are separate integration work.
/// </summary>
public sealed class CommunicationCommandQueue : IAsyncDisposable
{
    private readonly object _gate = new();
    private readonly CommunicationSessionId _session;
    private readonly ICommunicationWriteExecutor _executor;
    private readonly CommunicationIoBudget _budget;
    private readonly CommunicationCommandQueueOptions _options;
    private readonly CommunicationIoKind _kind;
    private readonly CommunicationCommandCapacity? _capacity;
    private readonly SemaphoreSlim? _serial;
    private readonly Queue<Entry> _pending = [];
    private readonly HashSet<Guid> _remembered = [];
    // Only wake notifications may coalesce; actual commands live in the bounded queue above.
    private readonly Channel<bool> _wake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task? _worker;
    private Entry? _active;
    private bool _stopping;
    private int _outstanding;
    private long _bytes, _accepted, _rejected, _completed;

    public CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options, CommunicationIoKind kind)
        : this(session, executor, budget, options, kind, null) { }

    public CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options = null, CommunicationIoKind kind = CommunicationIoKind.Asynchronous, CommunicationCommandCapacity? capacity = null)
        : this(session, executor, budget, options, kind, capacity, null) { }

    internal CommunicationCommandQueue(CommunicationSessionId session, ICommunicationWriteExecutor executor,
        CommunicationIoBudget budget, CommunicationCommandQueueOptions? options, CommunicationIoKind kind,
        CommunicationCommandCapacity? capacity, SemaphoreSlim? serial)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(executor); ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        _session = session; _executor = executor; _budget = budget; _options = options ?? new(); _kind = kind;
        _capacity = capacity;
        _serial = serial;
    }

    public Task Completion { get { lock (_gate) return _worker ?? _completion.Task; } }
    public CommunicationCommandQueueSnapshot GetSnapshot()
    { lock (_gate) return new(_worker is not null, _stopping, _outstanding, _bytes, _pending.Count, _active is not null, _remembered.Count, _accepted, _rejected, _completed); }

    public void Start()
    {
        lock (_gate)
        {
            if (_stopping) throw new InvalidOperationException("A stopped command queue cannot restart.");
            _worker ??= Task.Run(RunAsync);
        }
    }

    public CommunicationCommandSubmission TryEnqueue(CommunicationWriteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        CommunicationCommandAdmission admission;
        lock (_gate)
        {
            admission = _stopping ? CommunicationCommandAdmission.Stopping :
                request.Session != _session ? CommunicationCommandAdmission.WrongSession :
                cancellationToken.IsCancellationRequested ? CommunicationCommandAdmission.Cancelled :
                _remembered.Contains(request.OperationId) ? CommunicationCommandAdmission.DuplicateOperation :
                _remembered.Count == _options.MaximumRememberedOperations ? CommunicationCommandAdmission.DeduplicationCapacityReached :
                _outstanding == _options.MaximumOutstanding || request.PayloadSizeBytes > _options.MaximumOutstandingBytes - _bytes ? CommunicationCommandAdmission.QueueFull :
                CommunicationCommandAdmission.Accepted;
            if (admission == CommunicationCommandAdmission.Accepted)
            {
                // Allocate local storage before reserving shared capacity; local rejections do
                // not consume Host capacity or dedupe IDs. Only accepted queue entries hold leases.
                _pending.EnsureCapacity(_pending.Count + 1);
                OperationHistory.ReserveNext(_remembered, _options.MaximumRememberedOperations);
                var reservation = _capacity?.TryReserve(request.PayloadSizeBytes);
                if (reservation is not null && reservation.Admission != CommunicationCommandCapacityAdmission.Granted)
                { _rejected++; return Reject(request, CommunicationCommandAdmission.HostCapacityFull); }
                CommunicationCommandTicket ticket; Entry entry;
                try { ticket = new(request); entry = new(ticket, cancellationToken, reservation?.Lease); }
                catch { reservation?.Lease?.Dispose(); throw; }
                _remembered.Add(request.OperationId); _outstanding++; _bytes += request.PayloadSizeBytes; _accepted++;
                _pending.Enqueue(entry);
                _wake.Writer.TryWrite(true); return new(admission, ticket);
            }
            _rejected++;
        }
        return Reject(request, admission);
    }

    internal static CommunicationCommandSubmission Reject(CommunicationWriteRequest request, CommunicationCommandAdmission admission)
        => Reject(new CommunicationCommandTicket(request), admission);

    private static CommunicationCommandSubmission Reject(CommunicationCommandTicket ticket, CommunicationCommandAdmission admission)
    {
        var reason = admission switch
        {
            CommunicationCommandAdmission.Stopping => CommunicationWriteFailure.Stopping,
            CommunicationCommandAdmission.WrongSession => CommunicationWriteFailure.WrongSession,
            CommunicationCommandAdmission.Cancelled => CommunicationWriteFailure.Cancelled,
            CommunicationCommandAdmission.DuplicateOperation => CommunicationWriteFailure.DuplicateOperation,
            CommunicationCommandAdmission.DeduplicationCapacityReached => CommunicationWriteFailure.DeduplicationCapacityReached,
            CommunicationCommandAdmission.WritesDisabled => CommunicationWriteFailure.PermissionDenied,
            CommunicationCommandAdmission.NotReady => CommunicationWriteFailure.NotReady,
            CommunicationCommandAdmission.NotSupported => CommunicationWriteFailure.UnsupportedOperation,
            _ => CommunicationWriteFailure.QueueFull
        };
        ticket.Attempt.RejectUnsent(reason); ticket.Complete(ticket.Result(CommunicationCommandFailure.AdmissionRejected));
        return new(admission, ticket);
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        Entry[] entries;
        lock (_gate)
        {
            _stopping = true;
            entries = _active is null ? _pending.ToArray() : [.. _pending, _active];
            _worker ??= Task.Run(RunAsync); _wake.Writer.TryWrite(true);
        }
        foreach (var entry in entries) entry.Cancel(CommunicationWriteFailure.Stopping);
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
                entry = _pending.TryDequeue(out var next) ? next : null; _active = entry; stopping = _stopping;
                if (entry is null && stopping) { _completion.TrySetResult(); return; }
            }
            if (entry is null) { await _wake.Reader.ReadAsync().ConfigureAwait(false); continue; }
            if (stopping) entry.Cancel(CommunicationWriteFailure.Stopping);
            var result = await ExecuteAsync(entry).ConfigureAwait(false);
            lock (_gate)
            {
                _active = null; _outstanding--; _bytes -= entry.Ticket.Attempt.Request.PayloadSizeBytes; _completed++;
                entry.CapacityLease?.Dispose();
            }
            entry.Ticket.Complete(result);
        }
    }

    private async Task<CommunicationCommandResult> ExecuteAsync(Entry entry)
    {
        var failure = CommunicationCommandFailure.None;
        CommunicationIoLease? lease = null;
        var ownsSerial = false;
        try
        {
            if (entry.Reason == CommunicationWriteFailure.None)
            {
                if (_serial is not null)
                { await _serial.WaitAsync(entry.Token).ConfigureAwait(false); ownsSerial = true; }
                var admission = await _budget.AcquireAsync(_kind, entry.Token).ConfigureAwait(false);
                lease = admission.Lease;
                if (admission.Admission != CommunicationIoAdmission.Granted)
                {
                    failure = CommunicationCommandFailure.BudgetUnavailable;
                    SettleRemaining(entry.Ticket.Attempt, admission.Admission == CommunicationIoAdmission.Stopping ? CommunicationWriteFailure.Stopping : CommunicationWriteFailure.QueueFull);
                }
                else if (entry.Reason == CommunicationWriteFailure.None)
                    await _executor.ExecuteAsync(entry.Ticket.Attempt, entry.Token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (entry.Reason != CommunicationWriteFailure.None) { }
        catch { failure = CommunicationCommandFailure.ExecutorFailed; }
        // Caller cancellation is forwarded with CancelAsync, never inline into SDK callbacks on UI.
        // Keep the permit until both the original executor and its cancellation callbacks return.
        try
        {
            await entry.CloseAsync().ConfigureAwait(false);
            if (entry.CallbackFailed) failure = CommunicationCommandFailure.CancellationCallbackFailed;
            else if (entry.Reason == CommunicationWriteFailure.Stopping) failure = CommunicationCommandFailure.Stopping;
            else if (entry.Reason != CommunicationWriteFailure.None) failure = CommunicationCommandFailure.Cancelled;
            var remaining = entry.Ticket.Attempt.GetSnapshot().Values.Any(p => p.Stage is CommunicationWriteStage.PendingSend or CommunicationWriteStage.Sent);
            if (remaining && failure == CommunicationCommandFailure.None) failure = CommunicationCommandFailure.IncompleteEvidence;
            if (remaining) SettleRemaining(entry.Ticket.Attempt, entry.Reason == CommunicationWriteFailure.None ? CommunicationWriteFailure.TransportFailure : entry.Reason);
            return entry.Ticket.Result(failure);
        }
        finally { lease?.Dispose(); if (ownsSerial) _serial!.Release(); }
    }

    private static void SettleRemaining(CommunicationWriteAttempt attempt, CommunicationWriteFailure reason)
    {
        attempt.RejectUnsent(reason);
        foreach (var point in attempt.GetSnapshot())
            if (point.Value.Stage == CommunicationWriteStage.Sent) attempt.TryMarkIndeterminate(attempt.Request.Session, point.Key, reason);
    }

    private sealed class Entry
    {
        private readonly object _gate = new();
        private readonly CancellationTokenSource _cancellation = new();
        private readonly CancellationTokenRegistration _caller;
        private readonly Lazy<Task> _cancel;
        private CommunicationWriteFailure _reason;
        private bool _closed;
        public Entry(CommunicationCommandTicket ticket, CancellationToken caller, CommunicationCommandCapacityLease? capacityLease)
        {
            Ticket = ticket; CapacityLease = capacityLease;
            _cancel = new(CancelAsync, LazyThreadSafetyMode.ExecutionAndPublication);
            _caller = caller.UnsafeRegister(_ => Cancel(CommunicationWriteFailure.Cancelled), null);
        }
        public CommunicationCommandTicket Ticket { get; }
        public CommunicationCommandCapacityLease? CapacityLease { get; }
        public CancellationToken Token => _cancellation.Token;
        public CommunicationWriteFailure Reason { get { lock (_gate) return _reason; } }
        public bool CallbackFailed { get; private set; }
        public void Cancel(CommunicationWriteFailure reason)
        {
            lock (_gate)
            {
                if (_closed || _reason != CommunicationWriteFailure.None) return;
                _reason = reason; SettleRemaining(Ticket.Attempt, reason); _ = _cancel.Value;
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
