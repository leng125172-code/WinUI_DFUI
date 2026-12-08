namespace WinUI.DFUI.Communication;

/// <summary>
/// Explicit per-owner write scheduling opt-in. The shared budget is borrowed, not owned; it must
/// outlive all participating owners. Unknown drivers conservatively use the synchronous sub-budget.
/// This is not device/actor authorization, audit acceptance or permission to write a real device.
/// </summary>
public sealed class CommunicationCommandExecution
{
    public CommunicationCommandExecution(CommunicationIoBudget budget, CommunicationCommandQueueOptions? queueOptions,
        CommunicationIoKind kind)
        : this(budget, queueOptions, kind, null) { }

    public CommunicationCommandExecution(CommunicationIoBudget budget, CommunicationCommandQueueOptions? queueOptions = null,
        CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback, CommunicationCommandCapacity? capacity = null)
    {
        ArgumentNullException.ThrowIfNull(budget);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Budget = budget; QueueOptions = queueOptions ?? new(); Kind = kind;
        Capacity = capacity;
    }
    public CommunicationIoBudget Budget { get; }
    public CommunicationCommandQueueOptions QueueOptions { get; }
    public CommunicationIoKind Kind { get; }
    public CommunicationCommandCapacity? Capacity { get; }
}
