using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// Explicit single-owner message receive opt-in. The owner borrows these immutable capacity
/// settings and requires an actual ICommunicationMessageReceiver from its opened session.
/// No receiver is invoked by constructing this configuration.
/// </summary>
public sealed class CommunicationMessageExecution
{
    public CommunicationMessageExecution(CommunicationMessageInboxOptions? inboxOptions = null)
        => InboxOptions = inboxOptions ?? new();

    public CommunicationMessageInboxOptions InboxOptions { get; }
}
