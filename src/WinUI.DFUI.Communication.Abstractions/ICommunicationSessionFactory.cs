namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// Creates an unstarted session for one owner. Construction and Create must not open a transport.
/// Client/server operations are separate role contracts; a codec alone is not a session owner.
/// Each returned session must independently own its IO resources; factory dependency lifetime is
/// retained by the caller and must outlive the owner's actual completion and successful release.
/// </summary>
public interface ICommunicationSessionFactory
{
    ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session);
}

/// <summary>Draft lifetime contract only; the configuration registry does not execute these methods.</summary>
public interface ICommunicationSessionLifetime : IAsyncDisposable
{
    /// <summary>Opens explicitly and completes when ready or failed. A token does not prove IO stopped.</summary>
    Task OpenAsync(CancellationToken cancellationToken);

    /// <summary>Requests a transport interruption, including during Open/Stop. Must be thread-safe,
    /// return promptly and not wait for Stopped; the owner still observes actual completion.</summary>
    void RequestAbort();

    /// <summary>Stops admission and IO. Cancelling a caller's wait must not fabricate Stopped.</summary>
    Task StopAsync(CancellationToken cancellationToken);

    /// <summary>Completes successfully only after all in-flight calls and owned resources are released.</summary>
    Task Stopped { get; }
}
