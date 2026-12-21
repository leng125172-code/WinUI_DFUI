// ============================================================================
// 文件名称 / File Name   : SimulatorDevice.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorDefinition.cs 拆分 / Extracted from SimulatorDefinition.cs
// 功能说明 / Description : 将 Id, Points, ReadPlan, Limits 等关联数据传给 SimulatorDefinition，保持同一份上下文。
//                          Groups Id, Points, ReadPlan, Limits in a single SimulatorDevice context for SimulatorDefinition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Simulator 内协调调用方和 SimulatorDefinition 的数据边界。
//                          Coordinates data exchanged with SimulatorDefinition in Simulator.
// 关键约束 / Constraints : 模拟点位和现场数据分开标识。
//                          Keep simulated points distinct from field measurements.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.Simulator;

/// <summary>
/// 在 SimulatorDefinition 中隔离 SimulatorDevice 的模拟设备与采样。
/// <para>Isolates simulated devices and samples for SimulatorDevice within SimulatorDefinition.</para>
/// </summary>
public sealed class SimulatorDevice
{
    internal readonly IReadOnlyDictionary<(SimulatorOperation Operation, long Call), SimulatorFault> Script;
    /// <summary>
    /// 为 SimulatorDevice 绑定本次使用的依赖与初始条件（id, points, faults, allowWrites）。
    /// <para>Initializes SimulatorDevice with the supplied id, points, faults, allowWrites context.</para>
    /// </summary>
    /// <param name="id">用于初始化 Id 的 string 值。 / string value used to initialize Id.</param>
    /// <param name="points">本次处理使用的 points 集合，调用期间保持内容稳定。不可为空。 / Input sequence for points. Keep it stable during the call. Required.</param>
    /// <param name="faults">本次处理使用的 faults 集合，调用期间保持内容稳定。省略时为 <c>null</c>。 / Input sequence for faults. Keep it stable during the call. Defaults to <c>null</c>.</param>
    /// <param name="allowWrites">用于初始化 AllowWrites 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize AllowWrites. Defaults to <c>false</c>.</param>
    /// <param name="supportsCompareAndSwap">用于初始化 SupportsCompareAndSwap 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize SupportsCompareAndSwap. Defaults to <c>false</c>.</param>
    /// <param name="seed">用于初始化 Seed 的 ulong 值。省略时为 <c>0</c>。 / ulong value used to initialize Seed. Defaults to <c>0</c>.</param>
    /// <param name="limits">用于初始化 Limits 的 CommunicationSampleBatchLimits? 值。省略时为 <c>null</c>。 / CommunicationSampleBatchLimits? value used to initialize Limits. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>copy.Count == Limits.MaximumSamples</c>, <c>!copy.TryAdd(point.Schema.PointId, point)</c>, <c>bytes &gt; Limits.MaximumPayloadBytes</c>, <c>script.Count == 128</c>, <c>!script.TryAdd((fault.Operation, fault.Call), fault)</c>。 / Rejected when a guard holds, including <c>copy.Count == Limits.MaximumSamples</c>, <c>!copy.TryAdd(point.Schema.PointId, point)</c>, <c>bytes &gt; Limits.MaximumPayloadBytes</c>, <c>script.Count == 128</c>, <c>!script.TryAdd((fault.Operation, fault.Call), fault)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public SimulatorDevice(string id, IEnumerable<SimulatorPoint> points, IEnumerable<SimulatorFault>? faults = null,
        bool allowWrites = false, bool supportsCompareAndSwap = false, ulong seed = 0,
        CommunicationSampleBatchLimits? limits = null)
    {
        _ = new CommunicationDeviceDefinition(id, id, SimulatorSessionFactory.CapabilityId);
        ArgumentNullException.ThrowIfNull(points); Limits = limits ?? new(); var copy = new Dictionary<string, SimulatorPoint>(StringComparer.Ordinal);
        long bytes = 0;
        foreach (var point in points)
        {
            if (copy.Count == Limits.MaximumSamples) throw new ArgumentException("Simulator point count budget exceeded.", nameof(points));
            ArgumentNullException.ThrowIfNull(point);
            // [AI-Note] 重复标识会使后续查找产生歧义，不能静默覆盖。
            // [AI-Note] Reject duplicate identities instead of silently replacing an existing entry.
            if (!copy.TryAdd(point.Schema.PointId, point)) throw new ArgumentException("Duplicate simulator point.", nameof(points));
            bytes += System.Text.Encoding.UTF8.GetByteCount(id) + System.Text.Encoding.UTF8.GetByteCount(point.Schema.PointId) + point.InitialValue.PayloadSizeBytes;
            if (bytes > Limits.MaximumPayloadBytes) throw new ArgumentException("Simulator initial state byte budget exceeded.", nameof(points));
        }
        ReadPlan = new(copy.Values.Select(p => p.Schema), Limits); // Also rejects empty/schema byte overflow.
        var script = new Dictionary<(SimulatorOperation, long), SimulatorFault>();
        if (faults is not null) foreach (var fault in faults)
        {
            if (script.Count == 128) throw new ArgumentException("Simulator fault count budget exceeded.", nameof(faults));
            ArgumentNullException.ThrowIfNull(fault);
            if (!script.TryAdd((fault.Operation, fault.Call), fault)) throw new ArgumentException("Duplicate simulator fault ordinal.", nameof(faults));
        }
        Id = id; Points = new ReadOnlyDictionary<string, SimulatorPoint>(copy); Script = new ReadOnlyDictionary<(SimulatorOperation, long), SimulatorFault>(script);
        AllowWrites = allowWrites; SupportsCompareAndSwap = supportsCompareAndSwap; Seed = seed;
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 按点位标识匹配读写请求的配置集合。
    /// <para>Configured points used to match read and write requests.</para>
    /// </summary>
    public IReadOnlyDictionary<string, SimulatorPoint> Points { get; }
    /// <summary>
    /// 供 SimulatorDevice 处理模拟设备与采样时使用的 ReadPlan，按 CommunicationReadPlan 契约传递。
    /// <para>Carries read plan as CommunicationReadPlan for simulated devices and samples in SimulatorDevice.</para>
    /// </summary>
    public CommunicationReadPlan ReadPlan { get; }
    /// <summary>
    /// 用于 SimulatorDevice 的 Limits 边界判断，应在分配或执行前核对。
    /// <para>Bounds limits in SimulatorDevice. Check it before allocating or starting work.</para>
    /// </summary>
    public CommunicationSampleBatchLimits Limits { get; }
    /// <summary>
    /// 供 SimulatorDevice 在处理 Allow Writes 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for allow writes in SimulatorDevice. Re-evaluate after a state change.</para>
    /// </summary>
    public bool AllowWrites { get; }
    /// <summary>
    /// 供 SimulatorDevice 在处理 Supports Compare And Swap 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for supports compare and swap in SimulatorDevice. Re-evaluate after a state change.</para>
    /// </summary>
    public bool SupportsCompareAndSwap { get; }
    /// <summary>
    /// 供 SimulatorDevice 处理模拟设备与采样时使用的 Seed，按 ulong 契约传递。
    /// <para>Carries seed as ulong for simulated devices and samples in SimulatorDevice.</para>
    /// </summary>
    public ulong Seed { get; }
}
