// ============================================================================
// 文件名称 / File Name   : SimulatorCatalog.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SimulatorCatalog 中的模拟设备与采样。
//                          Handles simulated devices and samples in SimulatorCatalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorCatalog 的数据边界。
//                          Coordinates data exchanged with SimulatorCatalog in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 处理 SimulatorCatalog 中的模拟设备与采样。
/// <para>Host-local managed memory only. Keep one catalog per Host unless sharing is intentional.</para>
/// </summary>
public sealed class SimulatorCatalog
{
    private readonly IReadOnlyDictionary<string, SimulatorDeviceState> _states;
    /// <summary>
    /// 为 SimulatorCatalog 绑定本次使用的依赖与初始条件（devices, maximumDevices, maximumPoints, maximumReservedStateBytes）。
    /// <para>Initializes SimulatorCatalog with the supplied devices, maximumDevices, maximumPoints, maximumReservedStateBytes context.</para>
    /// </summary>
    /// <param name="devices">本次处理使用的 devices 集合，调用期间保持内容稳定。不可为空。 / Input sequence for devices. Keep it stable during the call. Required.</param>
    /// <param name="maximumDevices">传给 SimulatorCatalog 的 int 输入。省略时为 <c>256</c>。 / int input to SimulatorCatalog. Defaults to <c>256</c>.</param>
    /// <param name="maximumPoints">传给 SimulatorCatalog 的 int 输入。省略时为 <c>65_536</c>。 / int input to SimulatorCatalog. Defaults to <c>65_536</c>.</param>
    /// <param name="maximumReservedStateBytes">全部预留状态共享的字节上限，申请前检查。省略时为 <c>16_777_216</c>。 / Shared byte ceiling checked before reserving state. Defaults to <c>16_777_216</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">SimulatorCatalog 的输入不符合范围或格式要求。 / Invalid input range or format for SimulatorCatalog.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>copy.Count == maximumDevices</c>, <c>!copy.TryAdd(device.Id, device)</c>, <c>points &gt; maximumPoints || bytes &gt; maximumReservedStateBytes</c>。 / Rejected when a guard holds, including <c>copy.Count == maximumDevices</c>, <c>!copy.TryAdd(device.Id, device)</c>, <c>points &gt; maximumPoints || bytes &gt; maximumReservedStateBytes</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public SimulatorCatalog(IEnumerable<SimulatorDevice> devices, int maximumDevices = 256, int maximumPoints = 65_536,
        long maximumReservedStateBytes = 16_777_216)
    {
        ArgumentNullException.ThrowIfNull(devices);
        if (maximumDevices is < 1 or > 4096 || maximumPoints is < 1 or > 1_048_576 || maximumReservedStateBytes is < 1 or > 1_073_741_824)
            throw new ArgumentOutOfRangeException(nameof(maximumDevices), "Invalid simulator catalog budget.");
        var copy = new Dictionary<string, SimulatorDevice>(StringComparer.Ordinal); long points = 0, bytes = 0;
        foreach (var device in devices)
        {
            if (copy.Count == maximumDevices) throw new ArgumentException("Simulator device count budget exceeded.", nameof(devices));
            ArgumentNullException.ThrowIfNull(device);
            // [AI-Note] 重复标识会使后续查找产生歧义，不能静默覆盖。
            // [AI-Note] Reject duplicate identities instead of silently replacing an existing entry.
            if (!copy.TryAdd(device.Id, device)) throw new ArgumentException("Duplicate simulator device identity.", nameof(devices));
            points += device.Points.Count; bytes += device.Limits.MaximumPayloadBytes;
            if (points > maximumPoints || bytes > maximumReservedStateBytes) throw new ArgumentException("Simulator point/reserved-state budget exceeded.", nameof(devices));
        }
        Devices = new ReadOnlyDictionary<string, SimulatorDevice>(copy);
        _states = new ReadOnlyDictionary<string, SimulatorDeviceState>(copy.ToDictionary(p => p.Key, p => new SimulatorDeviceState(p.Value), StringComparer.Ordinal));
        ReservedStateBytes = bytes;
    }
    /// <summary>
    /// 供 SimulatorCatalog 处理模拟设备与采样时使用的 Devices，按 IReadOnlyDictionary&lt;string, SimulatorDevice&gt; 契约传递。
    /// <para>Carries devices as IReadOnlyDictionary&lt;string, SimulatorDevice&gt; for simulated devices and samples in SimulatorCatalog.</para>
    /// </summary>
    public IReadOnlyDictionary<string, SimulatorDevice> Devices { get; }
    /// <summary>
    /// 供 SimulatorCatalog 处理模拟设备与采样时使用的 ReservedStateBytes，按 long 契约传递。
    /// <para>Carries reserved state bytes as long for simulated devices and samples in SimulatorCatalog.</para>
    /// </summary>
    public long ReservedStateBytes { get; }
    internal SimulatorDeviceState State(string id) => _states.TryGetValue(id, out var state) ? state : throw new CommunicationTransportException(CommunicationFailureKind.InvalidConfiguration);
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <returns>供调用方继续处理的 SimulatorDeviceSnapshot 结果。 / SimulatorDeviceSnapshot result for the caller of get snapshot.</returns>
    public SimulatorDeviceSnapshot GetSnapshot(string deviceId) => State(deviceId).Snapshot();
    /// <summary>
    /// SimulatorCatalog 处理 Get Stored Value 时使用 State，结果受本次调用上下文约束。
    /// <para>Explicit simulated stored-state inspection. Not a real-device or authoritative DFUI readback API.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="pointId">当前点表内的稳定标识。 / Stable identity within the point map.</param>
    /// <returns>供调用方继续处理的 CommunicationValue 结果。 / CommunicationValue result for the caller of get stored value.</returns>
    public CommunicationValue GetStoredValue(string deviceId, string pointId) => State(deviceId).StoredValue(pointId);
    /// <summary>
    /// SimulatorCatalog 处理 Disconnect 时使用 IsDefined，结果受本次调用上下文约束。
    /// <para>Uses IsDefined in the SimulatorCatalog path for disconnect.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="kind">传给 ReportFailure 的 CommunicationFailureKind 输入。省略时为 <c>CommunicationFailureKind.TransientTransport</c>。 / CommunicationFailureKind input to ReportFailure. Defaults to <c>CommunicationFailureKind.TransientTransport</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    public void Disconnect(string deviceId, CommunicationFailureKind kind = CommunicationFailureKind.TransientTransport)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        State(deviceId).Active()?.ReportFailure(kind); // Never invoke a session under its state lock.
    }
}
