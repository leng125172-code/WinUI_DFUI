using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>An immutable, startup-validated catalog. It contains no live sessions or credentials service.</summary>
public sealed class CommunicationConfiguration
{
    internal CommunicationConfiguration(IEnumerable<CommunicationDeviceDefinition> devices,
        IEnumerable<CommunicationSessionCapability> capabilities)
    {
        Devices = new ReadOnlyDictionary<string, CommunicationDeviceDefinition>(
            devices.ToDictionary(d => d.DeviceId, StringComparer.Ordinal));
        SessionCapabilities = new ReadOnlyDictionary<string, CommunicationSessionCapability>(
            capabilities.ToDictionary(c => c.Id, StringComparer.Ordinal));
    }

    public IReadOnlyDictionary<string, CommunicationDeviceDefinition> Devices { get; }
    public IReadOnlyDictionary<string, CommunicationSessionCapability> SessionCapabilities { get; }
}

internal sealed class CommunicationConfigurationState
{
    private CommunicationConfiguration? _snapshot;
    public void PublishOnce(CommunicationConfiguration snapshot)
        => Interlocked.CompareExchange(ref _snapshot, snapshot, null);
    public CommunicationConfiguration Snapshot => Volatile.Read(ref _snapshot)
        ?? throw new InvalidOperationException("Communication configuration has not been validated.");
}
