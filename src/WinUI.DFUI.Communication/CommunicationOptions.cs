using Microsoft.Extensions.Options;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// Startup-only configuration builder. Each Configure callback adds its own devices; successful
/// validation freezes the instance. Reload and live connection replacement are not implemented.
/// </summary>
public sealed class CommunicationOptions
{
    private readonly object _gate = new();
    private readonly List<CommunicationDeviceDefinition> _devices = [];
    private int _maximumDevices = 256;
    private bool _enableConnections;
    private int _maximumConcurrentStarts = 4;
    private CommunicationSessionOwnerOptions _sessionOptions = new();
    private CommunicationIoBudgetOptions _ioBudget = new();
    private CommunicationCommandQueueOptions _commandQueue = new();
    private CommunicationCommandCapacityOptions _commandCapacity = new();
    private CommunicationSampleHubOptions _sampleHub = new();
    private bool _enableWrites;
    private CommunicationConfiguration? _snapshot;

    public int MaximumDevices
    {
        get { lock (_gate) return _maximumDevices; }
        set { lock (_gate) { RequireMutable(); _maximumDevices = value; } }
    }

    public int MaximumConcurrentStarts
    {
        get { lock (_gate) return _maximumConcurrentStarts; }
        set { lock (_gate) { RequireMutable(); _maximumConcurrentStarts = value; } }
    }
    public CommunicationSessionOwnerOptions SessionOptions
    {
        get { lock (_gate) return _sessionOptions; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _sessionOptions = value; } }
    }
    public CommunicationIoBudgetOptions IoBudget
    {
        get { lock (_gate) return _ioBudget; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _ioBudget = value; } }
    }
    public CommunicationCommandQueueOptions CommandQueue
    {
        get { lock (_gate) return _commandQueue; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _commandQueue = value; } }
    }
    public CommunicationCommandCapacityOptions CommandCapacity
    {
        get { lock (_gate) return _commandCapacity; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _commandCapacity = value; } }
    }
    public CommunicationSampleHubOptions SampleHub
    {
        get { lock (_gate) return _sampleHub; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _sampleHub = value; } }
    }
    /// <summary>Default false. Scheduling opt-in only; does not grant field/actor authorization.</summary>
    public bool EnableWrites
    {
        get { lock (_gate) return _enableWrites; }
        set { lock (_gate) { RequireMutable(); _enableWrites = value; } }
    }
    /// <summary>Explicit activation; disabled by default.</summary>
    public bool EnableConnections
    {
        get { lock (_gate) return _enableConnections; }
        set { lock (_gate) { RequireMutable(); _enableConnections = value; } }
    }

    public IReadOnlyList<CommunicationDeviceDefinition> Devices
    { get { lock (_gate) return Array.AsReadOnly(_devices.ToArray()); } }

    public void AddDevice(CommunicationDeviceDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        lock (_gate)
        {
            RequireMutable();
            if (_devices.Count == 4096) throw new ArgumentException("Device configuration hard limit exceeded.", nameof(definition));
            _devices.Add(definition);
        }
    }

    internal CommunicationConfiguration Snapshot
    {
        get { lock (_gate) return _snapshot ?? throw new InvalidOperationException("Communication configuration has not been validated."); }
    }

    internal ValidateOptionsResult Compile(IReadOnlyList<CommunicationSessionRegistration> registrations)
    {
        lock (_gate)
        {
            if (_snapshot is not null) return ValidateOptionsResult.Success;
            var errors = new List<string>();
            if (_enableWrites && !_enableConnections) errors.Add("EnableWrites requires EnableConnections.");
            if (_maximumDevices is < 1 or > 4096) errors.Add("MaximumDevices must be in [1,4096].");
            if (_devices.Count > _maximumDevices) errors.Add("Device configuration exceeds MaximumDevices.");
            if (_maximumConcurrentStarts is < 1 or > 64) errors.Add("MaximumConcurrentStarts must be in [1,64].");
            var capabilities = new Dictionary<string, CommunicationSessionCapability>(StringComparer.Ordinal);
            foreach (var registration in registrations)
                if (!capabilities.TryAdd(registration.Capability.Id, registration.Capability))
                    errors.Add($"Conflicting session capability '{registration.Capability.Id}'.");
            var devices = new HashSet<string>(StringComparer.Ordinal);
            var resources = new HashSet<CommunicationResourceIdentity>();
            foreach (var device in _devices)
            {
                if (!devices.Add(device.DeviceId)) errors.Add($"Duplicate device identity '{device.DeviceId}'.");
                if (!capabilities.ContainsKey(device.CapabilityId))
                    errors.Add($"Device '{device.DeviceId}' references unregistered session capability '{device.CapabilityId}'.");
                if (_enableConnections && device.Resources.Count == 0) errors.Add($"Device '{device.DeviceId}' requires an explicit canonical resource identity.");
                if (_enableConnections)
                    foreach (var resource in device.Resources)
                        if (!resources.Add(resource)) errors.Add($"Device '{device.DeviceId}' conflicts with another device resource.");
            }
            if (errors.Count != 0) return ValidateOptionsResult.Fail(errors);
            _snapshot = new CommunicationConfiguration(_devices, capabilities.Values, _enableConnections, _maximumConcurrentStarts, _sessionOptions, _ioBudget, _enableWrites, _commandQueue, _commandCapacity, _sampleHub);
            return ValidateOptionsResult.Success;
        }
    }

    private void RequireMutable()
    {
        if (_snapshot is not null) throw new InvalidOperationException("Communication startup configuration is frozen; rebuild the Host to change it.");
    }
}
