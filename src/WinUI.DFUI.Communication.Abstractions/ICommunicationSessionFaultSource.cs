namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// Optional first online-fault notification, independent of physical Stopped. This task carries
/// sanitized explicit evidence only; completion never proves IO/callbacks have ended. The session
/// must own and drain/unregister any SDK monitors/events through its normal Stop/Stopped/Dispose
/// contract. Do not fault/cancel the task for normal shutdown or create a detached polling task.
/// </summary>
public interface ICommunicationSessionFaultSource
{
    Task<CommunicationFailureKind> Failure { get; }
}
