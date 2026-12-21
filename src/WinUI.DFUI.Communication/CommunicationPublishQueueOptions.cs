// ============================================================================
// 文件名称 / File Name   : CommunicationPublishQueueOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPublishQueue.cs 拆分 / Extracted from CommunicationPublishQueue.cs
// 功能说明 / Description : 将 MaximumOutstanding, MaximumOutstandingBytes, MaximumRememberedOperations 等关联数据传给 CommunicationPublishQueue，保持同一份上下文。
//                          Groups MaximumOutstanding, MaximumOutstandingBytes, MaximumRememberedOperations in a single CommunicationPublishQueueOptions context for CommunicationPublishQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishQueue in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationPublishQueue 中隔离 CommunicationPublishQueueOptions 的消息发布与应答。
/// <para>Isolates publication and acknowledgement for CommunicationPublishQueueOptions within CommunicationPublishQueue.</para>
/// </summary>
public sealed class CommunicationPublishQueueOptions
{
    /// <summary>
    /// 为 CommunicationPublishQueueOptions 绑定本次使用的依赖与初始条件（maximumOutstanding, maximumOutstandingBytes, maximumRememberedOperations）。
    /// <para>Initializes CommunicationPublishQueueOptions with the supplied maximumOutstanding, maximumOutstandingBytes, maximumRememberedOperations context.</para>
    /// </summary>
    /// <param name="maximumOutstanding">用于初始化 MaximumOutstanding 的 int 值。省略时为 <c>64</c>。 / int value used to initialize MaximumOutstanding. Defaults to <c>64</c>.</param>
    /// <param name="maximumOutstandingBytes">用于初始化 MaximumOutstandingBytes 的 int 值。省略时为 <c>4_194_304</c>。 / int value used to initialize MaximumOutstandingBytes. Defaults to <c>4_194_304</c>.</param>
    /// <param name="maximumRememberedOperations">用于初始化 MaximumRememberedOperations 的 int 值。省略时为 <c>4096</c>。 / int value used to initialize MaximumRememberedOperations. Defaults to <c>4096</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumOutstanding is &lt; 1 or &gt; 4096</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRememberedOperations is &lt; 1 or &gt; 65_536</c>。 / Rejected when a guard holds, including <c>maximumOutstanding is &lt; 1 or &gt; 4096</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRememberedOperations is &lt; 1 or &gt; 65_536</c>.</exception>
    public CommunicationPublishQueueOptions(int maximumOutstanding = 64,
        int maximumOutstandingBytes = 4_194_304, int maximumRememberedOperations = 4096)
    {
        if (maximumOutstanding is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        if (maximumRememberedOperations is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumRememberedOperations));
        MaximumOutstanding = maximumOutstanding;
        MaximumOutstandingBytes = maximumOutstandingBytes;
        MaximumRememberedOperations = maximumRememberedOperations;
    }
    /// <summary>
    /// 用于 CommunicationPublishQueueOptions 的 Maximum Outstanding 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum outstanding in CommunicationPublishQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumOutstanding { get; }
    /// <summary>
    /// 用于 CommunicationPublishQueueOptions 的 Maximum Outstanding Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum outstanding bytes in CommunicationPublishQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumOutstandingBytes { get; }
    /// <summary>
    /// 用于 CommunicationPublishQueueOptions 的 Maximum Remembered Operations 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum remembered operations in CommunicationPublishQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumRememberedOperations { get; }
}
