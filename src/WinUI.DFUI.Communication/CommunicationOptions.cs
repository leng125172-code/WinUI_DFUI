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
    private readonly List<CommunicationPollingDefinition> _polling = [];
    private readonly List<CommunicationMessageDefinition> _messages = [];
    private readonly List<CommunicationPublishDefinition> _publishers = [];
    private readonly List<CommunicationDevicePolicy> _devicePolicies = [];
    private int _maximumDevices = 256;
    private bool _enableConnections;
    private int _maximumConcurrentStarts = 4;
    private CommunicationSessionOwnerOptions _sessionOptions = new();
    private CommunicationIoBudgetOptions _ioBudget = new();
    private CommunicationCommandQueueOptions _commandQueue = new();
    private CommunicationCommandCapacityOptions _commandCapacity = new();
    private CommunicationSampleHubOptions _sampleHub = new();
    private CommunicationReconnectOptions _reconnect = new();
    private bool _enableWrites;
    private bool _enablePolling;
    private bool _enableMessages;
    private bool _enablePublishing;
    private long _maximumMessageReservedBytes = 67_108_864;
    private long _maximumPublishReservedBytes = 67_108_864;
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
    public CommunicationReconnectOptions Reconnect
    {
        get { lock (_gate) return _reconnect; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _reconnect = value; } }
    }
    /// <summary>Default false. Scheduling opt-in only; does not grant field/actor authorization.</summary>
    public bool EnableWrites
    {
        get { lock (_gate) return _enableWrites; }
        set { lock (_gate) { RequireMutable(); _enableWrites = value; } }
    }
    /// <summary>Default false. Only explicitly configured devices poll; requires EnableConnections.</summary>
    public bool EnablePolling
    {
        get { lock (_gate) return _enablePolling; }
        set { lock (_gate) { RequireMutable(); _enablePolling = value; } }
    }
    /// <summary>Default false. Only explicitly configured devices receive messages.</summary>
    public bool EnableMessages
    {
        get { lock (_gate) return _enableMessages; }
        set { lock (_gate) { RequireMutable(); _enableMessages = value; } }
    }
    /// <summary>Default false. Scheduling opt-in only; does not grant actor or field authorization.</summary>
    public bool EnablePublishing
    {
        get { lock (_gate) return _enablePublishing; }
        set { lock (_gate) { RequireMutable(); _enablePublishing = value; } }
    }
    /// <summary>Aggregate upper bound for configured message inboxes, in bytes.</summary>
    public long MaximumMessageReservedBytes
    {
        get { lock (_gate) return _maximumMessageReservedBytes; }
        set { lock (_gate) { RequireMutable(); _maximumMessageReservedBytes = value; } }
    }
    /// <summary>Aggregate upper bound for configured publisher queues, in bytes.</summary>
    public long MaximumPublishReservedBytes
    {
        get { lock (_gate) return _maximumPublishReservedBytes; }
        set { lock (_gate) { RequireMutable(); _maximumPublishReservedBytes = value; } }
    }
    /// <summary>Explicit activation; disabled by default.</summary>
    public bool EnableConnections
    {
        get { lock (_gate) return _enableConnections; }
        set { lock (_gate) { RequireMutable(); _enableConnections = value; } }
    }

    public IReadOnlyList<CommunicationDeviceDefinition> Devices
    { get { lock (_gate) return Array.AsReadOnly(_devices.ToArray()); } }

    public IReadOnlyList<CommunicationPollingDefinition> Polling
    { get { lock (_gate) return Array.AsReadOnly(_polling.ToArray()); } }

    public IReadOnlyList<CommunicationMessageDefinition> Messages
    { get { lock (_gate) return Array.AsReadOnly(_messages.ToArray()); } }

    public IReadOnlyList<CommunicationPublishDefinition> Publishers
    { get { lock (_gate) return Array.AsReadOnly(_publishers.ToArray()); } }

    public IReadOnlyList<CommunicationDevicePolicy> DevicePolicies
    { get { lock (_gate) return Array.AsReadOnly(_devicePolicies.ToArray()); } }

    public void AddDevicePolicy(CommunicationDevicePolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        lock (_gate)
        {
            RequireMutable();
            if (_devicePolicies.Count == 4096) throw new ArgumentException("Device policy hard limit exceeded.", nameof(policy));
            _devicePolicies.Add(policy);
        }
    }

    public void AddPolling(CommunicationPollingDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        lock (_gate)
        {
            RequireMutable();
            if (_polling.Count == 4096) throw new ArgumentException("Polling configuration hard limit exceeded.", nameof(definition));
            _polling.Add(definition);
        }
    }

    public void AddMessageReceiver(CommunicationMessageDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        lock (_gate)
        {
            RequireMutable();
            if (_messages.Count == 4096) throw new ArgumentException("Message configuration hard limit exceeded.", nameof(definition));
            _messages.Add(definition);
        }
    }

    public void AddPublisher(CommunicationPublishDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        lock (_gate)
        {
            RequireMutable();
            if (_publishers.Count == 4096) throw new ArgumentException("Publisher configuration hard limit exceeded.", nameof(definition));
            _publishers.Add(definition);
        }
    }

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
            if (_reconnect.Enabled && !_enableConnections) errors.Add("Enabled Reconnect requires EnableConnections.");
            if (_enablePolling && !_enableConnections) errors.Add("EnablePolling requires EnableConnections.");
            if (_enablePolling && _polling.Count == 0) errors.Add("EnablePolling requires at least one explicit polling plan.");
            if (_enableMessages && !_enableConnections) errors.Add("EnableMessages requires EnableConnections.");
            if (_enableMessages && _messages.Count == 0) errors.Add("EnableMessages requires at least one explicit message receiver.");
            if (_enablePublishing && !_enableConnections) errors.Add("EnablePublishing requires EnableConnections.");
            if (_enablePublishing && _publishers.Count == 0) errors.Add("EnablePublishing requires at least one explicit publisher.");
            if (_maximumMessageReservedBytes is < 1 or > 1_073_741_824) errors.Add("MaximumMessageReservedBytes must be in [1,1073741824].");
            if (_maximumPublishReservedBytes is < 1 or > 1_073_741_824) errors.Add("MaximumPublishReservedBytes must be in [1,1073741824].");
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
            var pollingDevices = new HashSet<string>(StringComparer.Ordinal);
            var messageDevices = new HashSet<string>(StringComparer.Ordinal);
            var publishDevices = new HashSet<string>(StringComparer.Ordinal);
            var policyDevices = new HashSet<string>(StringComparer.Ordinal);
            foreach (var policy in _devicePolicies)
            {
                if (!policyDevices.Add(policy.DeviceId)) errors.Add($"Duplicate device policy '{policy.DeviceId}'.");
                if (!devices.Contains(policy.DeviceId)) errors.Add($"Policy device '{policy.DeviceId}' is not registered.");
            }
            long pollingPoints = 0, identityBytes = 0;
            foreach (var polling in _polling)
            {
                if (!pollingDevices.Add(polling.DeviceId)) errors.Add($"Duplicate polling device identity '{polling.DeviceId}'.");
                if (!devices.Contains(polling.DeviceId)) errors.Add($"Polling device '{polling.DeviceId}' is not registered.");
                if (!_enablePolling) continue;
                var deviceBytes = System.Text.Encoding.UTF8.GetByteCount(polling.DeviceId);
                var pointBytes = polling.Plan.Points.Keys.Sum(p => (long)System.Text.Encoding.UTF8.GetByteCount(p));
                var streamBytes = deviceBytes + pointBytes;
                if (streamBytes > 65_536) errors.Add($"Polling device '{polling.DeviceId}' exceeds the stream identity budget.");
                if (deviceBytes * (long)polling.Plan.Points.Count + pointBytes > polling.Plan.Limits.MaximumPayloadBytes)
                    errors.Add($"Polling device '{polling.DeviceId}' cannot fit sample identities within its batch budget.");
                pollingPoints += polling.Plan.Points.Count; identityBytes += streamBytes;
            }
            if (_enablePolling && (_polling.Count > _sampleHub.MaximumStreams || pollingPoints > _sampleHub.MaximumPoints || identityBytes > _sampleHub.MaximumPointIdentityBytes))
                errors.Add("Configured polling exceeds the shared sample stream/point/identity budget.");
            long messageReservedBytes = 0;
            foreach (var message in _messages)
            {
                if (!messageDevices.Add(message.DeviceId)) errors.Add($"Duplicate message device identity '{message.DeviceId}'.");
                if (!devices.Contains(message.DeviceId)) errors.Add($"Message device '{message.DeviceId}' is not registered.");
                if (_enableMessages) messageReservedBytes += message.InboxOptions.MaximumBufferedBytes;
            }
            if (_enableMessages && messageReservedBytes > _maximumMessageReservedBytes)
                errors.Add("Configured message inboxes exceed MaximumMessageReservedBytes.");
            long publishReservedBytes = 0;
            foreach (var publisher in _publishers)
            {
                if (!publishDevices.Add(publisher.DeviceId)) errors.Add($"Duplicate publisher device identity '{publisher.DeviceId}'.");
                if (!devices.Contains(publisher.DeviceId)) errors.Add($"Publisher device '{publisher.DeviceId}' is not registered.");
                if (_enablePublishing) publishReservedBytes += publisher.Options.MaximumOutstandingBytes;
            }
            if (_enablePublishing && publishReservedBytes > _maximumPublishReservedBytes)
                errors.Add("Configured publisher queues exceed MaximumPublishReservedBytes.");
            if (errors.Count != 0) return ValidateOptionsResult.Fail(errors);
            _snapshot = new CommunicationConfiguration(_devices, capabilities.Values, _enableConnections, _maximumConcurrentStarts, _sessionOptions, _ioBudget, _enableWrites, _commandQueue, _commandCapacity, _sampleHub, _enablePolling, _polling, _enableMessages, _messages, _maximumMessageReservedBytes, _enablePublishing, _publishers, _maximumPublishReservedBytes, _reconnect, _devicePolicies);
            return ValidateOptionsResult.Success;
        }
    }

    private void RequireMutable()
    {
        if (_snapshot is not null) throw new InvalidOperationException("Communication startup configuration is frozen; rebuild the Host to change it.");
    }
}
