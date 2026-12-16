using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>An immutable, startup-validated catalog. It contains no live sessions or credentials service.</summary>
public sealed class CommunicationConfiguration
{
    internal CommunicationConfiguration(IEnumerable<CommunicationDeviceDefinition> devices,
        IEnumerable<CommunicationSessionCapability> capabilities, bool enableConnections,
        int maximumConcurrentStarts, CommunicationSessionOwnerOptions sessionOptions, CommunicationIoBudgetOptions ioBudget,
        bool enableWrites, CommunicationCommandQueueOptions commandQueue, CommunicationCommandCapacityOptions commandCapacity,
        CommunicationSampleHubOptions sampleHub, bool enablePolling, IEnumerable<CommunicationPollingDefinition> polling,
        bool enableMessages, IEnumerable<CommunicationMessageDefinition> messages, long maximumMessageReservedBytes,
        bool enablePublishing, IEnumerable<CommunicationPublishDefinition> publishers, long maximumPublishReservedBytes,
        CommunicationReconnectOptions reconnect, IEnumerable<CommunicationDevicePolicy> devicePolicies)
    {
        Devices = new ReadOnlyDictionary<string, CommunicationDeviceDefinition>(
            devices.ToDictionary(d => d.DeviceId, StringComparer.Ordinal));
        SessionCapabilities = new ReadOnlyDictionary<string, CommunicationSessionCapability>(
            capabilities.ToDictionary(c => c.Id, StringComparer.Ordinal));
        EnableConnections = enableConnections; MaximumConcurrentStarts = maximumConcurrentStarts; SessionOptions = sessionOptions;
        IoBudget = ioBudget;
        EnableWrites = enableWrites; CommandQueue = commandQueue;
        CommandCapacity = commandCapacity;
        SampleHub = sampleHub;
        EnablePolling = enablePolling;
        Polling = new ReadOnlyDictionary<string, CommunicationPollingDefinition>(polling.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
        EnableMessages = enableMessages;
        Messages = new ReadOnlyDictionary<string, CommunicationMessageDefinition>(messages.ToDictionary(m => m.DeviceId, StringComparer.Ordinal));
        MaximumMessageReservedBytes = maximumMessageReservedBytes;
        EnablePublishing = enablePublishing;
        Publishers = new ReadOnlyDictionary<string, CommunicationPublishDefinition>(publishers.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
        MaximumPublishReservedBytes = maximumPublishReservedBytes;
        Reconnect = reconnect;
        DevicePolicies = new ReadOnlyDictionary<string, CommunicationDevicePolicy>(devicePolicies.ToDictionary(p => p.DeviceId, StringComparer.Ordinal));
    }

    public IReadOnlyDictionary<string, CommunicationDeviceDefinition> Devices { get; }
    public IReadOnlyDictionary<string, CommunicationSessionCapability> SessionCapabilities { get; }
    public bool EnableConnections { get; }
    public int MaximumConcurrentStarts { get; }
    public CommunicationSessionOwnerOptions SessionOptions { get; }
    public CommunicationIoBudgetOptions IoBudget { get; }
    public bool EnableWrites { get; }
    public CommunicationCommandQueueOptions CommandQueue { get; }
    public CommunicationCommandCapacityOptions CommandCapacity { get; }
    public CommunicationSampleHubOptions SampleHub { get; }
    public bool EnablePolling { get; }
    public IReadOnlyDictionary<string, CommunicationPollingDefinition> Polling { get; }
    public bool EnableMessages { get; }
    public IReadOnlyDictionary<string, CommunicationMessageDefinition> Messages { get; }
    public long MaximumMessageReservedBytes { get; }
    public bool EnablePublishing { get; }
    public IReadOnlyDictionary<string, CommunicationPublishDefinition> Publishers { get; }
    public long MaximumPublishReservedBytes { get; }
    public CommunicationReconnectOptions Reconnect { get; }
    public IReadOnlyDictionary<string, CommunicationDevicePolicy> DevicePolicies { get; }
}

internal sealed class CommunicationConfigurationState
{
    private CommunicationConfiguration? _snapshot;
    public void PublishOnce(CommunicationConfiguration snapshot)
        => Interlocked.CompareExchange(ref _snapshot, snapshot, null);
    public CommunicationConfiguration Snapshot => Volatile.Read(ref _snapshot)
        ?? throw new InvalidOperationException("Communication configuration has not been validated.");
}
