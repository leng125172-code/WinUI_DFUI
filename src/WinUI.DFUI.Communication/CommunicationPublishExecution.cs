namespace WinUI.DFUI.Communication;

/// <summary>Owned publisher scheduling configuration; construction performs no driver IO.</summary>
public sealed class CommunicationPublishExecution
{
    public CommunicationPublishExecution(CommunicationIoBudget budget,
        CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback)
    {
        Budget = budget ?? throw new ArgumentNullException(nameof(budget));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Options = options ?? new(); Kind = kind;
    }

    public CommunicationIoBudget Budget { get; }
    public CommunicationPublishQueueOptions Options { get; }
    public CommunicationIoKind Kind { get; }
}
