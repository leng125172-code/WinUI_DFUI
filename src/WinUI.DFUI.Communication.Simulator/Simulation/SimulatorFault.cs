// ============================================================================
// 文件名称 / File Name   : SimulatorFault.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Simulator
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SimulatorDefinition.cs 拆分 / Extracted from SimulatorDefinition.cs
// 功能说明 / Description : 为 SimulatorDefinition 提供 ArgumentException 操作，调用范围由 SimulatorFault 限定。
//                          Provides ArgumentException operations for SimulatorDefinition through SimulatorFault.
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
/// 在 SimulatorDefinition 中隔离 SimulatorFault 的模拟设备与采样。
/// <para>One global device-call ordinal, across connection generations. No random timing.</para>
/// </summary>
public sealed class SimulatorFault
{
    /// <summary>
    /// 为 SimulatorFault 绑定本次使用的依赖与初始条件（operation, call, delay, cancellation）。
    /// <para>Initializes SimulatorFault with the supplied operation, call, delay, cancellation context.</para>
    /// </summary>
    /// <param name="operation">用于初始化 Operation 的 SimulatorOperation 值。 / SimulatorOperation value used to initialize Operation.</param>
    /// <param name="call">用于初始化 Call 的 long 值。 / long value used to initialize Call.</param>
    /// <param name="delay">本次处理的 delay 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for delay, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="cancellation">用于初始化 Cancellation 的 SimulatorDelayCancellation 值。省略时为 <c>SimulatorDelayCancellation.Cooperative</c>。 / SimulatorDelayCancellation value used to initialize Cancellation. Defaults to <c>SimulatorDelayCancellation.Cooperative</c>.</param>
    /// <param name="failureBefore">用于初始化 FailureBefore 的 CommunicationFailureKind? 值。省略时为 <c>null</c>。 / CommunicationFailureKind? value used to initialize FailureBefore. Defaults to <c>null</c>.</param>
    /// <param name="readQuality">用于初始化 ReadQuality 的 CommunicationQuality? 值。省略时为 <c>null</c>。 / CommunicationQuality? value used to initialize ReadQuality. Defaults to <c>null</c>.</param>
    /// <param name="applyPoints">用于初始化 ApplyPoints 的 int? 值。省略时为 <c>null</c>。 / int? value used to initialize ApplyPoints. Defaults to <c>null</c>.</param>
    /// <param name="acknowledgePoints">用于初始化 AcknowledgePoints 的 int? 值。省略时为 <c>null</c>。 / int? value used to initialize AcknowledgePoints. Defaults to <c>null</c>.</param>
    /// <param name="disconnectAfterWrite">用于初始化 DisconnectAfterWrite 的 CommunicationFailureKind? 值。省略时为 <c>null</c>。 / CommunicationFailureKind? value used to initialize DisconnectAfterWrite. Defaults to <c>null</c>.</param>
    /// <param name="rejectWrite">用于初始化 RejectWrite 的 CommunicationWriteFailure? 值。省略时为 <c>null</c>。 / CommunicationWriteFailure? value used to initialize RejectWrite. Defaults to <c>null</c>.</param>
    /// <param name="writeDelayPosition">用于初始化 WriteDelayPosition 的 SimulatorWriteDelayPosition 值。省略时为 <c>SimulatorWriteDelayPosition.BeforeSend</c>。 / SimulatorWriteDelayPosition value used to initialize WriteDelayPosition. Defaults to <c>SimulatorWriteDelayPosition.BeforeSend</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(operation)</c>, <c>call &lt; 1</c>, <c>Delay &lt; TimeSpan.Zero || Delay &gt; TimeSpan.FromMinutes(1)</c>, <c>!Enum.IsDefined(cancellation)</c>, <c>readQuality.HasValue &amp;&amp; !Enum.IsDefined(readQuality.Value)</c>, <c>rejectWrite.HasValue &amp;&amp; (!Enum.IsDefined(rejectWrite.Value) || rejectWrite == CommunicationWriteFailure.None)</c>, <c>!Enum.IsDefined(writeDelayPosition)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(operation)</c>, <c>call &lt; 1</c>, <c>Delay &lt; TimeSpan.Zero || Delay &gt; TimeSpan.FromMinutes(1)</c>, <c>!Enum.IsDefined(cancellation)</c>, <c>readQuality.HasValue &amp;&amp; !Enum.IsDefined(readQuality.Value)</c>, <c>rejectWrite.HasValue &amp;&amp; (!Enum.IsDefined(rejectWrite.Value) || rejectWrite == CommunicationWriteFailure.None)</c>, <c>!Enum.IsDefined(writeDelayPosition)</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>applyPoints is &lt; 0 or &gt; 4096 || acknowledgePoints is &lt; 0 or &gt; 4096</c>, <c>disconnectAfterWrite.HasValue &amp;&amp; acknowledgePoints.HasValue</c>。 / Rejected when a guard holds, including <c>applyPoints is &lt; 0 or &gt; 4096 || acknowledgePoints is &lt; 0 or &gt; 4096</c>, <c>disconnectAfterWrite.HasValue &amp;&amp; acknowledgePoints.HasValue</c>.</exception>
    public SimulatorFault(SimulatorOperation operation, long call, TimeSpan? delay = null,
        SimulatorDelayCancellation cancellation = SimulatorDelayCancellation.Cooperative,
        CommunicationFailureKind? failureBefore = null, CommunicationQuality? readQuality = null,
        int? applyPoints = null, int? acknowledgePoints = null, CommunicationFailureKind? disconnectAfterWrite = null,
        CommunicationWriteFailure? rejectWrite = null, SimulatorWriteDelayPosition writeDelayPosition = SimulatorWriteDelayPosition.BeforeSend)
    {
        if (!Enum.IsDefined(operation)) throw new ArgumentOutOfRangeException(nameof(operation));
        if (call < 1) throw new ArgumentOutOfRangeException(nameof(call));
        Delay = delay ?? TimeSpan.Zero;
        if (Delay < TimeSpan.Zero || Delay > TimeSpan.FromMinutes(1)) throw new ArgumentOutOfRangeException(nameof(delay));
        if (!Enum.IsDefined(cancellation)) throw new ArgumentOutOfRangeException(nameof(cancellation));
        if (failureBefore.HasValue && !Enum.IsDefined(failureBefore.Value) || disconnectAfterWrite.HasValue && !Enum.IsDefined(disconnectAfterWrite.Value))
            throw new ArgumentException("Invalid simulated failure kind.");
        if (readQuality.HasValue && !Enum.IsDefined(readQuality.Value)) throw new ArgumentOutOfRangeException(nameof(readQuality));
        if (applyPoints is < 0 or > 4096 || acknowledgePoints is < 0 or > 4096) throw new ArgumentException("Write prefix must be in [0,4096].");
        if (rejectWrite.HasValue && (!Enum.IsDefined(rejectWrite.Value) || rejectWrite == CommunicationWriteFailure.None)) throw new ArgumentOutOfRangeException(nameof(rejectWrite));
        if (!Enum.IsDefined(writeDelayPosition)) throw new ArgumentOutOfRangeException(nameof(writeDelayPosition));
        if (disconnectAfterWrite.HasValue && acknowledgePoints.HasValue)
            throw new ArgumentException("Disconnect-after-apply occurs before any ACK; do not also configure an ACK prefix.");
        if ((failureBefore.HasValue || rejectWrite.HasValue) &&
            (readQuality.HasValue || applyPoints.HasValue || acknowledgePoints.HasValue || disconnectAfterWrite.HasValue ||
             writeDelayPosition != SimulatorWriteDelayPosition.BeforeSend) || failureBefore.HasValue && rejectWrite.HasValue)
            throw new ArgumentException("Pre-send failure/rejection cannot also configure unreachable result or post-send effects.");
        if (operation != SimulatorOperation.Read && readQuality.HasValue || operation != SimulatorOperation.Write &&
            (applyPoints.HasValue || acknowledgePoints.HasValue || disconnectAfterWrite.HasValue || rejectWrite.HasValue || writeDelayPosition != SimulatorWriteDelayPosition.BeforeSend))
            throw new ArgumentException("Fault settings do not belong to this operation.");
        Operation = operation; Call = call; Cancellation = cancellation; FailureBefore = failureBefore; ReadQuality = readQuality;
        ApplyPoints = applyPoints; AcknowledgePoints = acknowledgePoints; DisconnectAfterWrite = disconnectAfterWrite;
        RejectWrite = rejectWrite; WriteDelayPosition = writeDelayPosition;
    }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 Operation，按 SimulatorOperation 契约传递。
    /// <para>Carries operation as SimulatorOperation for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public SimulatorOperation Operation { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 Call，按 long 契约传递。
    /// <para>Carries call as long for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public long Call { get; }
    /// <summary>
    /// 用于 SimulatorFault 的 Delay 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for SimulatorFault delay. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan Delay { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 Cancellation，按 SimulatorDelayCancellation 契约传递。
    /// <para>Carries cancellation as SimulatorDelayCancellation for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public SimulatorDelayCancellation Cancellation { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 FailureBefore，按 CommunicationFailureKind? 契约传递。
    /// <para>Carries failure before as CommunicationFailureKind? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public CommunicationFailureKind? FailureBefore { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 ReadQuality，按 CommunicationQuality? 契约传递。
    /// <para>Carries read quality as CommunicationQuality? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public CommunicationQuality? ReadQuality { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 ApplyPoints，按 int? 契约传递。
    /// <para>Carries apply points as int? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public int? ApplyPoints { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 AcknowledgePoints，按 int? 契约传递。
    /// <para>Carries acknowledge points as int? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public int? AcknowledgePoints { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 DisconnectAfterWrite，按 CommunicationFailureKind? 契约传递。
    /// <para>Carries disconnect after write as CommunicationFailureKind? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public CommunicationFailureKind? DisconnectAfterWrite { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 RejectWrite，按 CommunicationWriteFailure? 契约传递。
    /// <para>Carries reject write as CommunicationWriteFailure? for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public CommunicationWriteFailure? RejectWrite { get; }
    /// <summary>
    /// 供 SimulatorFault 处理模拟设备与采样时使用的 WriteDelayPosition，按 SimulatorWriteDelayPosition 契约传递。
    /// <para>Carries write delay position as SimulatorWriteDelayPosition for simulated devices and samples in SimulatorFault.</para>
    /// </summary>
    public SimulatorWriteDelayPosition WriteDelayPosition { get; }
}
