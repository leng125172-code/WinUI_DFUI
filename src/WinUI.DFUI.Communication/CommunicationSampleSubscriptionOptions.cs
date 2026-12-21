// ============================================================================
// 文件名称 / File Name   : CommunicationSampleSubscriptionOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 将 MaximumSamples, MaximumPayloadBytes, Overflow 等关联数据传给 CommunicationSampleHub，保持同一份上下文。
//                          Groups MaximumSamples, MaximumPayloadBytes, Overflow in a single CommunicationSampleSubscriptionOptions context for CommunicationSampleHub.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationSampleHub 的数据边界。
//                          Coordinates data exchanged with CommunicationSampleHub in Communication.
// 关键约束 / Constraints : 订阅方的消费速度不能决定采集循环的进度。
//                          Keep acquisition independent of subscriber processing speed.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationSampleHub 中隔离 CommunicationSampleSubscriptionOptions 的采样结果扇出。
/// <para>Isolates sample distribution for CommunicationSampleSubscriptionOptions within CommunicationSampleHub.</para>
/// </summary>
public sealed class CommunicationSampleSubscriptionOptions
{
    /// <summary>
    /// 为 CommunicationSampleSubscriptionOptions 绑定本次使用的依赖与初始条件（maximumSamples, maximumPayloadBytes, overflow）。
    /// <para>Initializes CommunicationSampleSubscriptionOptions with the supplied maximumSamples, maximumPayloadBytes, overflow context.</para>
    /// </summary>
    /// <param name="maximumSamples">用于初始化 MaximumSamples 的 int 值。省略时为 <c>128</c>。 / int value used to initialize MaximumSamples. Defaults to <c>128</c>.</param>
    /// <param name="maximumPayloadBytes">用于初始化 MaximumPayloadBytes 的 int 值。省略时为 <c>65_536</c>。 / int value used to initialize MaximumPayloadBytes. Defaults to <c>65_536</c>.</param>
    /// <param name="overflow">用于初始化 Overflow 的 CommunicationSampleOverflow 值。省略时为 <c>CommunicationSampleOverflow.LatestPerPoint</c>。 / CommunicationSampleOverflow value used to initialize Overflow. Defaults to <c>CommunicationSampleOverflow.LatestPerPoint</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumSamples is &lt; 1 or &gt; 4096</c>, <c>maximumPayloadBytes is &lt; 1 or &gt; 16_777_216</c>, <c>!Enum.IsDefined(overflow)</c>。 / Rejected when a guard holds, including <c>maximumSamples is &lt; 1 or &gt; 4096</c>, <c>maximumPayloadBytes is &lt; 1 or &gt; 16_777_216</c>, <c>!Enum.IsDefined(overflow)</c>.</exception>
    public CommunicationSampleSubscriptionOptions(int maximumSamples = 128, int maximumPayloadBytes = 65_536, CommunicationSampleOverflow overflow = CommunicationSampleOverflow.LatestPerPoint)
    {
        if (maximumSamples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSamples));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        if (!Enum.IsDefined(overflow)) throw new ArgumentOutOfRangeException(nameof(overflow));
        MaximumSamples = maximumSamples; MaximumPayloadBytes = maximumPayloadBytes; Overflow = overflow;
    }
    /// <summary>
    /// 用于 CommunicationSampleSubscriptionOptions 的 Maximum Samples 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum samples in CommunicationSampleSubscriptionOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumSamples { get; }
    /// <summary>
    /// 用于 CommunicationSampleSubscriptionOptions 的 Maximum Payload Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum payload bytes in CommunicationSampleSubscriptionOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumPayloadBytes { get; }
    /// <summary>
    /// 供 CommunicationSampleSubscriptionOptions 处理采样结果扇出时使用的 Overflow，按 CommunicationSampleOverflow 契约传递。
    /// <para>Carries overflow as CommunicationSampleOverflow for sample distribution in CommunicationSampleSubscriptionOptions.</para>
    /// </summary>
    public CommunicationSampleOverflow Overflow { get; }
}
