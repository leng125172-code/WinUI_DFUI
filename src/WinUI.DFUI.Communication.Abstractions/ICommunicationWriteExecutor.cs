namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// One session owner's write executor, not a published protocol driver. Each possible external
/// effect must first cross attempt.TryBeginSend with that session. Preserve partial evidence;
/// ACK is not Applied/readback. Return only when the original call and its IO have actually ended.
/// Constructors must be cold; the caller retains this executor and dependencies until queue drain.
/// </summary>
public interface ICommunicationWriteExecutor
{
    Task ExecuteAsync(CommunicationWriteAttempt attempt, CancellationToken cancellationToken);
}
