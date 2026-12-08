namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>Explicit adapter evidence, never inferred from a vendor exception message.</summary>
public enum CommunicationFailureKind
{
    Unknown, TransientTransport, Timeout, AuthenticationDenied, AuthorizationDenied,
    LicenseDenied, InvalidConfiguration, UnsupportedOperation, ProtocolViolation, ResourceFailure
}

/// <summary>
/// A driver may translate a known failure at its boundary into this sanitized marker. It carries
/// no original message, inner exception, address, credentials or payload. Unknown SDK errors must
/// stay Unknown; marking an error transient does not prove resource release or authorize a retry.
/// </summary>
public sealed class CommunicationTransportException : Exception
{
    public CommunicationTransportException(CommunicationFailureKind kind)
        : base($"Communication transport failed ({kind}).")
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Kind = kind;
    }
    public CommunicationFailureKind Kind { get; }
}
