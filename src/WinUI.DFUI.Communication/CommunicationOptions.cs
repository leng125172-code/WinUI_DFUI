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
    private CommunicationConfiguration? _snapshot;

    public int MaximumDevices
    {
        get { lock (_gate) return _maximumDevices; }
        set { lock (_gate) { RequireMutable(); _maximumDevices = value; } }
    }

    /// <summary>Explicit activation. This first slice rejects true until the real supervisor exists.</summary>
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
            if (_maximumDevices is < 1 or > 4096) errors.Add("MaximumDevices must be in [1,4096].");
            if (_devices.Count > _maximumDevices) errors.Add("Device configuration exceeds MaximumDevices.");
            if (_enableConnections) errors.Add("Connection activation is unavailable: the session supervisor has not been implemented.");
            var capabilities = new Dictionary<string, CommunicationSessionCapability>(StringComparer.Ordinal);
            foreach (var registration in registrations)
                if (!capabilities.TryAdd(registration.Capability.Id, registration.Capability))
                    errors.Add($"Conflicting session capability '{registration.Capability.Id}'.");
            var devices = new HashSet<string>(StringComparer.Ordinal);
            foreach (var device in _devices)
            {
                if (!devices.Add(device.DeviceId)) errors.Add($"Duplicate device identity '{device.DeviceId}'.");
                if (!capabilities.ContainsKey(device.CapabilityId))
                    errors.Add($"Device '{device.DeviceId}' references unregistered session capability '{device.CapabilityId}'.");
            }
            if (errors.Count != 0) return ValidateOptionsResult.Fail(errors);
            _snapshot = new CommunicationConfiguration(_devices, capabilities.Values);
            return ValidateOptionsResult.Success;
        }
    }

    private void RequireMutable()
    {
        if (_snapshot is not null) throw new InvalidOperationException("Communication startup configuration is frozen; rebuild the Host to change it.");
    }
}
