// ============================================================================
// 文件名称 / File Name   : CommunicationSampleHubOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSampleHub.cs 拆分 / Extracted from CommunicationSampleHub.cs
// 功能说明 / Description : 将 MaximumStreams, MaximumPoints, MaximumPointIdentityBytes, MaximumSubscriptions 等关联数据传给 CommunicationSampleHub，保持同一份上下文。
//                          Groups MaximumStreams, MaximumPoints, MaximumPointIdentityBytes, MaximumSubscriptions in a single CommunicationSampleHubOptions context for CommunicationSampleHub.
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
/// 在 CommunicationSampleHub 中隔离 CommunicationSampleHubOptions 的采样结果扇出。
/// <para>Isolates sample distribution for CommunicationSampleHubOptions within CommunicationSampleHub.</para>
/// </summary>
public sealed class CommunicationSampleHubOptions
{
    /// <summary>
    /// 为 CommunicationSampleHubOptions 绑定本次使用的依赖与初始条件（maximumStreams, maximumPoints, maximumPointIdentityBytes, maximumSubscriptions）。
    /// <para>Initializes CommunicationSampleHubOptions with the supplied maximumStreams, maximumPoints, maximumPointIdentityBytes, maximumSubscriptions context.</para>
    /// </summary>
    /// <param name="maximumStreams">用于初始化 MaximumStreams 的 int 值。省略时为 <c>256</c>。 / int value used to initialize MaximumStreams. Defaults to <c>256</c>.</param>
    /// <param name="maximumPoints">用于初始化 MaximumPoints 的 int 值。省略时为 <c>65_536</c>。 / int value used to initialize MaximumPoints. Defaults to <c>65_536</c>.</param>
    /// <param name="maximumPointIdentityBytes">用于初始化 MaximumPointIdentityBytes 的 long 值。省略时为 <c>4_194_304</c>。 / long value used to initialize MaximumPointIdentityBytes. Defaults to <c>4_194_304</c>.</param>
    /// <param name="maximumSubscriptions">用于初始化 MaximumSubscriptions 的 int 值。省略时为 <c>256</c>。 / int value used to initialize MaximumSubscriptions. Defaults to <c>256</c>.</param>
    /// <param name="maximumReservedBufferBytes">用于初始化 MaximumReservedBufferBytes 的 long 值。省略时为 <c>16_777_216</c>。 / long value used to initialize MaximumReservedBufferBytes. Defaults to <c>16_777_216</c>.</param>
    /// <param name="maximumSubscriptionsPerStream">用于初始化 MaximumSubscriptionsPerStream 的 int 值。省略时为 <c>16</c>。 / int value used to initialize MaximumSubscriptionsPerStream. Defaults to <c>16</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumStreams is &lt; 1 or &gt; 4096</c>, <c>maximumPoints is &lt; 1 or &gt; 1_048_576</c>, <c>maximumPointIdentityBytes is &lt; 1 or &gt; 67_108_864</c>, <c>maximumSubscriptions is &lt; 1 or &gt; 4096</c>, <c>maximumReservedBufferBytes is &lt; 1 or &gt; 1_073_741_824</c>, <c>maximumSubscriptionsPerStream is &lt; 1 or &gt; 256</c>。 / Rejected when a guard holds, including <c>maximumStreams is &lt; 1 or &gt; 4096</c>, <c>maximumPoints is &lt; 1 or &gt; 1_048_576</c>, <c>maximumPointIdentityBytes is &lt; 1 or &gt; 67_108_864</c>, <c>maximumSubscriptions is &lt; 1 or &gt; 4096</c>, <c>maximumReservedBufferBytes is &lt; 1 or &gt; 1_073_741_824</c>, <c>maximumSubscriptionsPerStream is &lt; 1 or &gt; 256</c>.</exception>
    public CommunicationSampleHubOptions(int maximumStreams = 256, int maximumPoints = 65_536, long maximumPointIdentityBytes = 4_194_304,
        int maximumSubscriptions = 256, long maximumReservedBufferBytes = 16_777_216, int maximumSubscriptionsPerStream = 16)
    {
        if (maximumStreams is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumStreams));
        if (maximumPoints is < 1 or > 1_048_576) throw new ArgumentOutOfRangeException(nameof(maximumPoints));
        if (maximumPointIdentityBytes is < 1 or > 67_108_864) throw new ArgumentOutOfRangeException(nameof(maximumPointIdentityBytes));
        if (maximumSubscriptions is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumSubscriptions));
        if (maximumReservedBufferBytes is < 1 or > 1_073_741_824) throw new ArgumentOutOfRangeException(nameof(maximumReservedBufferBytes));
        if (maximumSubscriptionsPerStream is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(maximumSubscriptionsPerStream));
        MaximumStreams = maximumStreams; MaximumPoints = maximumPoints; MaximumPointIdentityBytes = maximumPointIdentityBytes;
        MaximumSubscriptions = maximumSubscriptions; MaximumReservedBufferBytes = maximumReservedBufferBytes; MaximumSubscriptionsPerStream = maximumSubscriptionsPerStream;
    }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Streams 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum streams in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumStreams { get; }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Points 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum points in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumPoints { get; }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Point Identity Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum point identity bytes in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public long MaximumPointIdentityBytes { get; }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Subscriptions 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum subscriptions in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumSubscriptions { get; }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Reserved Buffer Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum reserved buffer bytes in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public long MaximumReservedBufferBytes { get; }
    /// <summary>
    /// 用于 CommunicationSampleHubOptions 的 Maximum Subscriptions Per Stream 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum subscriptions per stream in CommunicationSampleHubOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumSubscriptionsPerStream { get; }
}
