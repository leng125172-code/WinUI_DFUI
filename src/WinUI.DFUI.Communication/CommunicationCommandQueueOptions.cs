// ============================================================================
// 文件名称 / File Name   : CommunicationCommandQueueOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 将 MaximumOutstanding, MaximumOutstandingBytes, MaximumRememberedOperations 等关联数据传给 CommunicationCommandQueue，保持同一份上下文。
//                          Groups MaximumOutstanding, MaximumOutstandingBytes, MaximumRememberedOperations in a single CommunicationCommandQueueOptions context for CommunicationCommandQueue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationCommandQueue 的数据边界。
//                          Coordinates data exchanged with CommunicationCommandQueue in Communication.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationCommandQueue 中隔离 CommunicationCommandQueueOptions 的命令执行与状态回报。
/// <para>Isolates command execution and status for CommunicationCommandQueueOptions within CommunicationCommandQueue.</para>
/// </summary>
public sealed class CommunicationCommandQueueOptions
{
    /// <summary>
    /// 为 CommunicationCommandQueueOptions 绑定本次使用的依赖与初始条件（maximumOutstanding, maximumOutstandingBytes, maximumRememberedOperations）。
    /// <para>Initializes CommunicationCommandQueueOptions with the supplied maximumOutstanding, maximumOutstandingBytes, maximumRememberedOperations context.</para>
    /// </summary>
    /// <param name="maximumOutstanding">用于初始化 MaximumOutstanding 的 int 值。省略时为 <c>64</c>。 / int value used to initialize MaximumOutstanding. Defaults to <c>64</c>.</param>
    /// <param name="maximumOutstandingBytes">用于初始化 MaximumOutstandingBytes 的 int 值。省略时为 <c>4_194_304</c>。 / int value used to initialize MaximumOutstandingBytes. Defaults to <c>4_194_304</c>.</param>
    /// <param name="maximumRememberedOperations">用于初始化 MaximumRememberedOperations 的 int 值。省略时为 <c>4096</c>。 / int value used to initialize MaximumRememberedOperations. Defaults to <c>4096</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumOutstanding is &lt; 1 or &gt; 4096</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRememberedOperations is &lt; 1 or &gt; 65_536</c>。 / Rejected when a guard holds, including <c>maximumOutstanding is &lt; 1 or &gt; 4096</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRememberedOperations is &lt; 1 or &gt; 65_536</c>.</exception>
    public CommunicationCommandQueueOptions(int maximumOutstanding = 64, int maximumOutstandingBytes = 4_194_304, int maximumRememberedOperations = 4096)
    {
        if (maximumOutstanding is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        if (maximumRememberedOperations is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumRememberedOperations));
        MaximumOutstanding = maximumOutstanding; MaximumOutstandingBytes = maximumOutstandingBytes; MaximumRememberedOperations = maximumRememberedOperations;
    }
    /// <summary>
    /// 用于 CommunicationCommandQueueOptions 的 Maximum Outstanding 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum outstanding in CommunicationCommandQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumOutstanding { get; }
    /// <summary>
    /// 用于 CommunicationCommandQueueOptions 的 Maximum Outstanding Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum outstanding bytes in CommunicationCommandQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumOutstandingBytes { get; }
    /// <summary>
    /// 用于 CommunicationCommandQueueOptions 的 Maximum Remembered Operations 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum remembered operations in CommunicationCommandQueueOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumRememberedOperations { get; }
}
