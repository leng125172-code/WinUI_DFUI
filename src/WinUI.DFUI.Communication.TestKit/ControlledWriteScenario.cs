using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>A manually released test checkpoint. It does not open a port or use a real device.</summary>
public sealed class CommunicationScenarioGate
{
    private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Reached => _reached.Task;
    public void Release() => _release.TrySetResult();

    internal async Task WaitAsync(CancellationToken cancellationToken)
    {
        _reached.TrySetResult();
        await _release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}

public enum SimulatedPointWriteBehavior
{
    ApplyAndAcknowledge, ApplyThenDisconnect, AcknowledgeWithoutApplying, RejectBeforeSend
}

/// <summary>Test evidence only: simulated values are not authoritative device readback.</summary>
public sealed class SimulatedWriteTrace
{
    internal SimulatedWriteTrace(CommunicationWriteAttempt attempt, int sends,
        Dictionary<string, CommunicationValue> values)
    {
        Request = attempt.Request;
        Progress = attempt.GetSnapshot();
        SimulatedSendCount = sends;
        SimulatedValues = new ReadOnlyDictionary<string, CommunicationValue>(values);
    }

    public CommunicationWriteRequest Request { get; }
    public IReadOnlyDictionary<string, CommunicationPointWriteProgress> Progress { get; }
    public int SimulatedSendCount { get; }
    public IReadOnlyDictionary<string, CommunicationValue> SimulatedValues { get; }
}

/// <summary>
/// A single-use deterministic write test, not a driver, polling simulator or Host runtime.
/// No retries, sockets, serial ports, vendor SDK, readback confirmation or device CAS exist here.
/// </summary>
public sealed class ControlledWriteScenario
{
    private readonly IReadOnlyDictionary<string, SimulatedPointWriteBehavior> _behaviors;
    private readonly CommunicationScenarioGate? _beforeSend;
    private readonly CommunicationScenarioGate? _afterSend;
    private readonly CommunicationScenarioGate? _afterFence;
    private int _started;

    public ControlledWriteScenario(CommunicationWriteRequest request,
        IReadOnlyDictionary<string, SimulatedPointWriteBehavior> behaviors,
        CommunicationScenarioGate? beforeSend = null, CommunicationScenarioGate? afterSend = null,
        CommunicationScenarioGate? afterFence = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(behaviors);
        if (behaviors.Count != request.Changes.Count || behaviors.Keys.Any(key => !request.Changes.ContainsKey(key)))
            throw new ArgumentException("Every requested point needs exactly one simulated behavior.", nameof(behaviors));
        var copy = new Dictionary<string, SimulatedPointWriteBehavior>(StringComparer.Ordinal);
        foreach (var pair in behaviors)
        {
            if (!Enum.IsDefined(pair.Value)) throw new ArgumentOutOfRangeException(nameof(behaviors));
            copy.Add(pair.Key, pair.Value);
        }
        Request = request;
        _behaviors = new ReadOnlyDictionary<string, SimulatedPointWriteBehavior>(copy);
        _beforeSend = beforeSend;
        _afterSend = afterSend;
        _afterFence = afterFence;
    }

    public CommunicationWriteRequest Request { get; }

    public async Task<SimulatedWriteTrace> RunAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _started, 1) != 0)
            throw new InvalidOperationException("A controlled scenario cannot replay a write attempt.");
        var attempt = new CommunicationWriteAttempt(Request);
        var values = new Dictionary<string, CommunicationValue>(StringComparer.Ordinal);
        var sends = 0;
        using var registration = cancellationToken.Register(() => attempt.RejectUnsent(CommunicationWriteFailure.Cancelled));
        try
        {
            if (_beforeSend is not null)
                await _beforeSend.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            attempt.RejectUnsent(CommunicationWriteFailure.Cancelled);
            return new(attempt, sends, values);
        }
        foreach (var key in Request.Changes.Keys.Order(StringComparer.Ordinal))
        {
            var behavior = _behaviors[key];
            if (behavior == SimulatedPointWriteBehavior.RejectBeforeSend)
            {
                attempt.TryRejectBeforeSend(key, CommunicationWriteFailure.PermissionDenied);
                continue;
            }
            if (!attempt.TryBeginSend(Request.Session, [key])) continue;
            // The sending fence and the external effect are not one machine instruction. This
            // checkpoint lets a test cancel between them; it cannot turn the attempt into unsent.
            if (_afterFence is not null)
                await _afterFence.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            sends++;
            if (behavior is SimulatedPointWriteBehavior.ApplyAndAcknowledge or SimulatedPointWriteBehavior.ApplyThenDisconnect)
                values[key] = Request.Changes[key];
            // Deliberately emulate an underlying call that ignores cancellation until it unwinds.
            // Cancelling the outer token must not claim that this operation has already stopped.
            if (_afterSend is not null)
                await _afterSend.WaitAsync(CancellationToken.None).ConfigureAwait(false);
            if (cancellationToken.IsCancellationRequested)
                attempt.TryMarkIndeterminate(Request.Session, key, CommunicationWriteFailure.Cancelled);
            else if (behavior == SimulatedPointWriteBehavior.ApplyThenDisconnect)
            {
                attempt.TryMarkIndeterminate(Request.Session, key, CommunicationWriteFailure.TransportFailure);
                attempt.RejectUnsent(CommunicationWriteFailure.TransportFailure);
            }
            else
                attempt.TryAcknowledge(Request.Session, key);
        }
        return new(attempt, sends, values);
    }
}
