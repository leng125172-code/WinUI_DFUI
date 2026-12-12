using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>Immutable startup message receiver configuration for one registered device.</summary>
public sealed class CommunicationMessageDefinition
{
    public CommunicationMessageDefinition(string deviceId, CommunicationMessageInboxOptions? inboxOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid message device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Message identity must contain valid Unicode.", nameof(deviceId)); }
        DeviceId = deviceId;
        InboxOptions = inboxOptions ?? new();
    }

    public string DeviceId { get; }
    public CommunicationMessageInboxOptions InboxOptions { get; }
}
