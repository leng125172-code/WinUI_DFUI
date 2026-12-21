// ============================================================================
// 文件名称 / File Name   : SimulatorPoint.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorDefinition.cs 拆分 / Extracted from SimulatorDefinition.cs
// 功能说明 / Description : 为 SimulatorDefinition 提供 ArgumentException, Generate 操作，调用范围由 SimulatorPoint 限定。
//                          Provides ArgumentException, Generate operations for SimulatorDefinition through SimulatorPoint.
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
/// 在 SimulatorDefinition 中隔离 SimulatorPoint 的模拟设备与采样。
/// <para>Deterministic bounded point profile. This is simulated data, never device evidence.</para>
/// </summary>
public sealed class SimulatorPoint
{
    /// <summary>
    /// 为 SimulatorPoint 绑定本次使用的依赖与初始条件（id, initialValue, writable, maximumValueBytes）。
    /// <para>Initializes SimulatorPoint with the supplied id, initialValue, writable, maximumValueBytes context.</para>
    /// </summary>
    /// <param name="id">传给 SimulatorPoint 的 string 输入。 / string input to SimulatorPoint.</param>
    /// <param name="initialValue">用于初始化 InitialValue 的 CommunicationValue 值。不可为空。 / CommunicationValue value used to initialize InitialValue. Required.</param>
    /// <param name="writable">用于初始化 Writable 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize Writable. Defaults to <c>false</c>.</param>
    /// <param name="maximumValueBytes">单个值允许占用的最大字节数。省略时为 <c>1024</c>。 / Maximum byte cost of an individual value. Defaults to <c>1024</c>.</param>
    /// <param name="signal">用于初始化 Signal 的 SimulatorSignal 值。省略时为 <c>SimulatorSignal.Constant</c>。 / SimulatorSignal value used to initialize Signal. Defaults to <c>SimulatorSignal.Constant</c>.</param>
    /// <param name="step">用于初始化 Step 的 long 值。省略时为 <c>1</c>。 / long value used to initialize Step. Defaults to <c>1</c>.</param>
    /// <param name="cycleLength">用于初始化 CycleLength 的 int 值。省略时为 <c>100</c>。 / int value used to initialize CycleLength. Defaults to <c>100</c>.</param>
    /// <param name="quality">用于初始化 Quality 的 CommunicationQuality 值。省略时为 <c>CommunicationQuality.Good</c>。 / CommunicationQuality value used to initialize Quality. Defaults to <c>CommunicationQuality.Good</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(signal)</c>, <c>!Enum.IsDefined(quality)</c>, <c>cycleLength is &lt; 2 or &gt; 1_000_000</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(signal)</c>, <c>!Enum.IsDefined(quality)</c>, <c>cycleLength is &lt; 2 or &gt; 1_000_000</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>initialValue.PayloadSizeBytes &gt; maximumValueBytes</c>。 / Rejected when a guard holds, including <c>initialValue.PayloadSizeBytes &gt; maximumValueBytes</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public SimulatorPoint(string id, CommunicationValue initialValue, bool writable = false, int maximumValueBytes = 1024,
        SimulatorSignal signal = SimulatorSignal.Constant, long step = 1, int cycleLength = 100,
        CommunicationQuality quality = CommunicationQuality.Good)
    {
        ArgumentNullException.ThrowIfNull(initialValue);
        if (!Enum.IsDefined(signal)) throw new ArgumentOutOfRangeException(nameof(signal));
        if (!Enum.IsDefined(quality)) throw new ArgumentOutOfRangeException(nameof(quality));
        if (cycleLength is < 2 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(cycleLength));
        Schema = new(id, "sim/" + id, initialValue.Kind, maximumValueBytes);
        if (initialValue.PayloadSizeBytes > maximumValueBytes) throw new ArgumentException("Initial value exceeds the point byte budget.", nameof(initialValue));
        if (signal == SimulatorSignal.Toggle && initialValue.Kind != CommunicationValueKind.Boolean ||
            signal == SimulatorSignal.Counter && initialValue.Kind is not (CommunicationValueKind.Int64 or CommunicationValueKind.UInt64 or CommunicationValueKind.Float64 or CommunicationValueKind.Decimal))
            throw new ArgumentException("Signal and value kind are incompatible.", nameof(signal));
        InitialValue = initialValue; Writable = writable; Signal = signal; Step = step; CycleLength = cycleLength; Quality = quality;
        try { _ = Generate(cycleLength - 1); }
        catch (OverflowException) { throw new ArgumentException("Signal range exceeds the configured numeric type.", nameof(step)); }
        catch (ArgumentOutOfRangeException) { throw new ArgumentException("Signal range must remain finite.", nameof(step)); }
    }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 Schema，按 CommunicationReadPoint 契约传递。
    /// <para>Carries schema as CommunicationReadPoint for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public CommunicationReadPoint Schema { get; }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 InitialValue，按 CommunicationValue 契约传递。
    /// <para>Carries initial value as CommunicationValue for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public CommunicationValue InitialValue { get; }
    /// <summary>
    /// 点位配置允许写入的标志，实际操作仍须核对会话和调用权限。
    /// <para>Indicates configured write eligibility. Session and caller permissions still apply.</para>
    /// </summary>
    public bool Writable { get; }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 Signal，按 SimulatorSignal 契约传递。
    /// <para>Carries signal as SimulatorSignal for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public SimulatorSignal Signal { get; }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 Step，按 long 契约传递。
    /// <para>Carries step as long for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public long Step { get; }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 CycleLength，按 int 契约传递。
    /// <para>Carries cycle length as int for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public int CycleLength { get; }
    /// <summary>
    /// 供 SimulatorPoint 处理模拟设备与采样时使用的 Quality，按 CommunicationQuality 契约传递。
    /// <para>Carries quality as CommunicationQuality for simulated devices and samples in SimulatorPoint.</para>
    /// </summary>
    public CommunicationQuality Quality { get; }

    internal CommunicationValue Generate(long position)
    {
        if (Signal == SimulatorSignal.Constant) return InitialValue;
        if (Signal == SimulatorSignal.Toggle) return CommunicationValue.FromBoolean((bool)InitialValue.ToObject() ^ (position % 2 != 0));
        var offset = (decimal)Step * position;
        return InitialValue.Kind switch
        {
            CommunicationValueKind.Int64 => CommunicationValue.FromInt64(checked((long)((long)InitialValue.ToObject() + offset))),
            CommunicationValueKind.UInt64 => CommunicationValue.FromUInt64(checked((ulong)((ulong)InitialValue.ToObject() + offset))),
            CommunicationValueKind.Decimal => CommunicationValue.FromDecimal(checked((decimal)InitialValue.ToObject() + offset)),
            CommunicationValueKind.Float64 => CommunicationValue.FromFloat64((double)InitialValue.ToObject() + (double)Step * position),
            _ => throw new InvalidOperationException("Invalid signal kind.")
        };
    }
}
