using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>Production command gateway backed by one host-local communication supervisor.</summary>
public sealed class DfuiCommunicationSupervisorCommandGateway : IDfuiCommunicationParameterCommandGateway
{
    private readonly CommunicationSupervisor _supervisor;

    public DfuiCommunicationSupervisorCommandGateway(CommunicationSupervisor supervisor)
    {
        ArgumentNullException.ThrowIfNull(supervisor);
        _supervisor = supervisor;
    }

    public async Task<CommunicationCommandResult> SubmitAsync(CommunicationWriteRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        var submission = _supervisor.TryEnqueue(request, cancellationToken);
        // Admission rejection is represented by an already-completed ticket with point-level
        // RejectedBeforeSend evidence. Once admitted, caller cancellation cannot abandon evidence.
        return await submission.Ticket.Completion.ConfigureAwait(false);
    }
}
