using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

public sealed record CommunicationSessionFault
{
    public CommunicationSessionFault(CommunicationSessionFailure failure, CommunicationFailureKind kind)
    {
        if (!Enum.IsDefined(failure)) throw new ArgumentOutOfRangeException(nameof(failure));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Failure = failure; Kind = kind;
    }
    public CommunicationSessionFailure Failure { get; }
    public CommunicationFailureKind Kind { get; }

    internal static CommunicationFailureKind Classify(Exception error) => error is CommunicationTransportException marker
        ? marker.Kind : CommunicationFailureKind.Unknown;

    internal static CommunicationFailureKind DefaultKind(CommunicationSessionFailure failure) => failure switch
    {
        CommunicationSessionFailure.FactoryTimedOut or CommunicationSessionFailure.OpenTimedOut or CommunicationSessionFailure.ReadTimedOut => CommunicationFailureKind.Timeout,
        CommunicationSessionFailure.ReadNotSupported or CommunicationSessionFailure.MessageNotSupported or
            CommunicationSessionFailure.PublisherNotSupported => CommunicationFailureKind.UnsupportedOperation,
        CommunicationSessionFailure.ReadEvidenceInvalid => CommunicationFailureKind.ProtocolViolation,
        CommunicationSessionFailure.ReadStreamUnavailable or CommunicationSessionFailure.ReadBudgetUnavailable or
            CommunicationSessionFailure.MessageBufferRejected => CommunicationFailureKind.ResourceFailure,
        _ => CommunicationFailureKind.Unknown
    };
}
