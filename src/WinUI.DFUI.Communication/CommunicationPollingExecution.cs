using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public sealed class CommunicationPollingOptions
{
    public CommunicationPollingOptions(TimeSpan? interval = null, TimeSpan? readTimeout = null)
    {
        Interval = interval ?? TimeSpan.FromMilliseconds(100); ReadTimeout = readTimeout ?? TimeSpan.FromSeconds(10);
        if (Interval < TimeSpan.FromMilliseconds(10) || Interval > TimeSpan.FromHours(1)) throw new ArgumentOutOfRangeException(nameof(interval));
        if (ReadTimeout <= TimeSpan.Zero || ReadTimeout > TimeSpan.FromMinutes(10)) throw new ArgumentOutOfRangeException(nameof(readTimeout));
    }
    /// <summary>Fixed delay after actual read completion; missed ticks are never queued.</summary>
    public TimeSpan Interval { get; }
    public TimeSpan ReadTimeout { get; }
}

/// <summary>
/// Explicit per-owner polling opt-in. Budget and hub are borrowed and must outlive the owner.
/// The owner creates/owns its stream and shares a per-session serial gate with writes. Supervisor
/// builds this from explicit Host polling configuration. It grants no real endpoint authorization
/// and does not force message/server roles to poll.
/// </summary>
public sealed class CommunicationPollingExecution
{
    public CommunicationPollingExecution(CommunicationReadPlan plan, CommunicationIoBudget budget, CommunicationSampleHub hub,
        CommunicationPollingOptions? options = null, CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback)
    {
        ArgumentNullException.ThrowIfNull(plan); ArgumentNullException.ThrowIfNull(budget); ArgumentNullException.ThrowIfNull(hub);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Plan = plan; Budget = budget; Hub = hub; Options = options ?? new(); Kind = kind;
    }
    public CommunicationReadPlan Plan { get; }
    public CommunicationIoBudget Budget { get; }
    public CommunicationSampleHub Hub { get; }
    public CommunicationPollingOptions Options { get; }
    public CommunicationIoKind Kind { get; }
}

public sealed record CommunicationPollingSnapshot(bool Started, bool Stopping, bool Reading,
    long Attempts, long PublishedBatches, long PublishedSamples);
