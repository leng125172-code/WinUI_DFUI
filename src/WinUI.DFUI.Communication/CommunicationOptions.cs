// ============================================================================
// 文件名称 / File Name   : CommunicationOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationOptions 中的模块服务与调用契约。
//                          Handles module contracts and services in CommunicationOptions.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationOptions 的数据边界。
//                          Coordinates data exchanged with CommunicationOptions in Communication.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Options;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationOptions 中的模块服务与调用契约。
/// <para>Startup-only configuration builder. Each Configure callback adds its own devices; successful validation freezes the instance. Reload and live connection replacement are not implemented.</para>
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

    /// <summary>
    /// 用于 CommunicationOptions 的 Maximum Devices 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum devices in CommunicationOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumDevices
    {
        get { lock (_gate) return _maximumDevices; }
        set { lock (_gate) { RequireMutable(); _maximumDevices = value; } }
    }

    /// <summary>
    /// 用于 CommunicationOptions 的 Maximum Concurrent Starts 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum concurrent starts in CommunicationOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumConcurrentStarts
    {
        get { lock (_gate) return _maximumConcurrentStarts; }
        set { lock (_gate) { RequireMutable(); _maximumConcurrentStarts = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 SessionOptions，按 CommunicationSessionOwnerOptions 契约传递。
    /// <para>Carries session options as CommunicationSessionOwnerOptions for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSessionOwnerOptions SessionOptions
    {
        get { lock (_gate) return _sessionOptions; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _sessionOptions = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 IoBudget，按 CommunicationIoBudgetOptions 契约传递。
    /// <para>Carries io budget as CommunicationIoBudgetOptions for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationIoBudgetOptions IoBudget
    {
        get { lock (_gate) return _ioBudget; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _ioBudget = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 CommandQueue，按 CommunicationCommandQueueOptions 契约传递。
    /// <para>Carries command queue as CommunicationCommandQueueOptions for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationCommandQueueOptions CommandQueue
    {
        get { lock (_gate) return _commandQueue; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _commandQueue = value; } }
    }
    /// <summary>
    /// 用于 CommunicationOptions 的 Command Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds command capacity in CommunicationOptions. Check it before allocating or starting work.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationCommandCapacityOptions CommandCapacity
    {
        get { lock (_gate) return _commandCapacity; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _commandCapacity = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 SampleHub，按 CommunicationSampleHubOptions 契约传递。
    /// <para>Carries sample hub as CommunicationSampleHubOptions for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationSampleHubOptions SampleHub
    {
        get { lock (_gate) return _sampleHub; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _sampleHub = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 Reconnect，按 CommunicationReconnectOptions 契约传递。
    /// <para>Carries reconnect as CommunicationReconnectOptions for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public CommunicationReconnectOptions Reconnect
    {
        get { lock (_gate) return _reconnect; }
        set { ArgumentNullException.ThrowIfNull(value); lock (_gate) { RequireMutable(); _reconnect = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 在处理 Enable Writes 条件时选择分支，状态变化后需重新判断。
    /// <para>Default false. Scheduling opt-in only; does not grant field/actor authorization.</para>
    /// </summary>
    public bool EnableWrites
    {
        get { lock (_gate) return _enableWrites; }
        set { lock (_gate) { RequireMutable(); _enableWrites = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 在处理 Enable Polling 条件时选择分支，状态变化后需重新判断。
    /// <para>Default false. Only explicitly configured devices poll; requires EnableConnections.</para>
    /// </summary>
    public bool EnablePolling
    {
        get { lock (_gate) return _enablePolling; }
        set { lock (_gate) { RequireMutable(); _enablePolling = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 在处理 Enable Messages 条件时选择分支，状态变化后需重新判断。
    /// <para>Default false. Only explicitly configured devices receive messages.</para>
    /// </summary>
    public bool EnableMessages
    {
        get { lock (_gate) return _enableMessages; }
        set { lock (_gate) { RequireMutable(); _enableMessages = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 在处理 Enable Publishing 条件时选择分支，状态变化后需重新判断。
    /// <para>Default false. Scheduling opt-in only; does not grant actor or field authorization.</para>
    /// </summary>
    public bool EnablePublishing
    {
        get { lock (_gate) return _enablePublishing; }
        set { lock (_gate) { RequireMutable(); _enablePublishing = value; } }
    }
    /// <summary>
    /// 用于 CommunicationOptions 的 Maximum Message Reserved Bytes 边界判断，应在分配或执行前核对。
    /// <para>Aggregate upper bound for configured message inboxes, in bytes.</para>
    /// </summary>
    public long MaximumMessageReservedBytes
    {
        get { lock (_gate) return _maximumMessageReservedBytes; }
        set { lock (_gate) { RequireMutable(); _maximumMessageReservedBytes = value; } }
    }
    /// <summary>
    /// 用于 CommunicationOptions 的 Maximum Publish Reserved Bytes 边界判断，应在分配或执行前核对。
    /// <para>Aggregate upper bound for configured publisher queues, in bytes.</para>
    /// </summary>
    public long MaximumPublishReservedBytes
    {
        get { lock (_gate) return _maximumPublishReservedBytes; }
        set { lock (_gate) { RequireMutable(); _maximumPublishReservedBytes = value; } }
    }
    /// <summary>
    /// 供 CommunicationOptions 在处理 Enable Connections 条件时选择分支，状态变化后需重新判断。
    /// <para>Explicit activation; disabled by default.</para>
    /// </summary>
    public bool EnableConnections
    {
        get { lock (_gate) return _enableConnections; }
        set { lock (_gate) { RequireMutable(); _enableConnections = value; } }
    }

    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 Devices，按 IReadOnlyList&lt;CommunicationDeviceDefinition&gt; 契约传递。
    /// <para>Carries devices as IReadOnlyList&lt;CommunicationDeviceDefinition&gt; for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    public IReadOnlyList<CommunicationDeviceDefinition> Devices
    { get { lock (_gate) return Array.AsReadOnly(_devices.ToArray()); } }

    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 Polling，按 IReadOnlyList&lt;CommunicationPollingDefinition&gt; 契约传递。
    /// <para>Carries polling as IReadOnlyList&lt;CommunicationPollingDefinition&gt; for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    public IReadOnlyList<CommunicationPollingDefinition> Polling
    { get { lock (_gate) return Array.AsReadOnly(_polling.ToArray()); } }

    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 Messages，按 IReadOnlyList&lt;CommunicationMessageDefinition&gt; 契约传递。
    /// <para>Carries messages as IReadOnlyList&lt;CommunicationMessageDefinition&gt; for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    public IReadOnlyList<CommunicationMessageDefinition> Messages
    { get { lock (_gate) return Array.AsReadOnly(_messages.ToArray()); } }

    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 Publishers，按 IReadOnlyList&lt;CommunicationPublishDefinition&gt; 契约传递。
    /// <para>Carries publishers as IReadOnlyList&lt;CommunicationPublishDefinition&gt; for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    public IReadOnlyList<CommunicationPublishDefinition> Publishers
    { get { lock (_gate) return Array.AsReadOnly(_publishers.ToArray()); } }

    /// <summary>
    /// 供 CommunicationOptions 处理组件调用与数据传递时使用的 DevicePolicies，按 IReadOnlyList&lt;CommunicationDevicePolicy&gt; 契约传递。
    /// <para>Carries device policies as IReadOnlyList&lt;CommunicationDevicePolicy&gt; for component calls and data flow in CommunicationOptions.</para>
    /// </summary>
    public IReadOnlyList<CommunicationDevicePolicy> DevicePolicies
    { get { lock (_gate) return Array.AsReadOnly(_devicePolicies.ToArray()); } }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationOptions 处理 Add Device Policy 时使用 RequireMutable，结果受本次调用上下文约束。
    /// <para>Uses RequireMutable in the CommunicationOptions path for add device policy.</para>
    /// </summary>
    /// <param name="policy">传给 Add 的 CommunicationDevicePolicy 输入。不可为空。 / CommunicationDevicePolicy input to Add. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>_devicePolicies.Count == 4096</c>。 / Rejected when a guard holds, including <c>_devicePolicies.Count == 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationOptions 处理 Add Polling 时使用 RequireMutable，结果受本次调用上下文约束。
    /// <para>Uses RequireMutable in the CommunicationOptions path for add polling.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>_polling.Count == 4096</c>。 / Rejected when a guard holds, including <c>_polling.Count == 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationOptions 处理 Add Message Receiver 时使用 RequireMutable，结果受本次调用上下文约束。
    /// <para>Uses RequireMutable in the CommunicationOptions path for add message receiver.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>_messages.Count == 4096</c>。 / Rejected when a guard holds, including <c>_messages.Count == 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationOptions 处理 Add Publisher 时使用 RequireMutable，结果受本次调用上下文约束。
    /// <para>Uses RequireMutable in the CommunicationOptions path for add publisher.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>_publishers.Count == 4096</c>。 / Rejected when a guard holds, including <c>_publishers.Count == 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// CommunicationOptions 处理 Add Device 时使用 RequireMutable，结果受本次调用上下文约束。
    /// <para>Uses RequireMutable in the CommunicationOptions path for add device.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>_devices.Count == 4096</c>。 / Rejected when a guard holds, including <c>_devices.Count == 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
