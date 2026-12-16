using System.Text;

namespace WinUI.DFUI.Communication;

/// <summary>Immutable startup publisher configuration for one registered device.</summary>
public sealed class CommunicationPublishDefinition
{
    public CommunicationPublishDefinition(string deviceId, CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind ioKind = CommunicationIoKind.SynchronousFallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid publisher device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Publisher identity must contain valid Unicode.", nameof(deviceId)); }
        if (!Enum.IsDefined(ioKind)) throw new ArgumentOutOfRangeException(nameof(ioKind));
        DeviceId = deviceId;
        Options = options ?? new();
        IoKind = ioKind;
    }

    public string DeviceId { get; }
    public CommunicationPublishQueueOptions Options { get; }
    public CommunicationIoKind IoKind { get; }
}
