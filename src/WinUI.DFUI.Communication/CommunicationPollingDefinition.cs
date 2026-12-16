using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>Immutable startup polling configuration for one registered device, not a live connection.</summary>
public sealed class CommunicationPollingDefinition
{
    public CommunicationPollingDefinition(string deviceId, CommunicationReadPlan plan, CommunicationPollingOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId); ArgumentNullException.ThrowIfNull(plan);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid polling device identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Polling identity must contain valid Unicode.", nameof(deviceId)); }
        DeviceId = deviceId; Plan = plan; Options = options ?? new();
    }
    public string DeviceId { get; }
    public CommunicationReadPlan Plan { get; }
    public CommunicationPollingOptions Options { get; }
}
