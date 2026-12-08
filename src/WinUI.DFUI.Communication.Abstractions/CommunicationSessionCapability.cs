namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>Declared session metadata only, not proof of protocol, platform or SDK acceptance.</summary>
public sealed class CommunicationSessionCapability
{
    public CommunicationSessionCapability(string id, string role, string transport)
    {
        Id = CommunicationDeviceDefinition.ValidateIdentity(id, 256, nameof(id));
        Role = CommunicationDeviceDefinition.ValidateIdentity(role, 128, nameof(role));
        Transport = CommunicationDeviceDefinition.ValidateIdentity(transport, 128, nameof(transport));
    }

    public string Id { get; }
    public string Role { get; }
    public string Transport { get; }
}
