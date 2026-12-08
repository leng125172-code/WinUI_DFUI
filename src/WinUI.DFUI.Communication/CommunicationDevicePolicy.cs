using System.Text;

namespace WinUI.DFUI.Communication;

public enum CommunicationDeviceRequirement { Required, Optional }

/// <summary>Immutable startup policy. Omitted devices remain Required; this does not enable IO.</summary>
public sealed class CommunicationDevicePolicy
{
    public CommunicationDevicePolicy(string deviceId, CommunicationDeviceRequirement requirement = CommunicationDeviceRequirement.Required)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);
        if (deviceId.Length > 128 || deviceId.Trim() != deviceId || deviceId.Any(char.IsControl))
            throw new ArgumentException("Invalid device policy identity.", nameof(deviceId));
        try { _ = new UTF8Encoding(false, true).GetByteCount(deviceId); }
        catch (EncoderFallbackException) { throw new ArgumentException("Policy identity must contain valid Unicode.", nameof(deviceId)); }
        if (!Enum.IsDefined(requirement)) throw new ArgumentOutOfRangeException(nameof(requirement));
        DeviceId = deviceId; Requirement = requirement;
    }
    public string DeviceId { get; }
    public CommunicationDeviceRequirement Requirement { get; }
}
