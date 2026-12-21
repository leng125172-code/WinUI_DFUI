// ============================================================================
// 文件名称 / File Name   : CommunicationMessageInboxOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationMessageInbox.cs 拆分 / Extracted from CommunicationMessageInbox.cs
// 功能说明 / Description : 将 MaximumMessages, MaximumBufferedBytes, MaximumRoutes 等关联数据传给 CommunicationMessageInbox，保持同一份上下文。
//                          Groups MaximumMessages, MaximumBufferedBytes, MaximumRoutes in a single CommunicationMessageInboxOptions context for CommunicationMessageInbox.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageInbox 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageInbox in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 在 CommunicationMessageInbox 中隔离 CommunicationMessageInboxOptions 的消息接收和投递。
/// <para>Isolates message reception and delivery for CommunicationMessageInboxOptions within CommunicationMessageInbox.</para>
/// </summary>
public sealed class CommunicationMessageInboxOptions
{
    /// <summary>
    /// 为 CommunicationMessageInboxOptions 绑定本次使用的依赖与初始条件（maximumMessages, maximumBufferedBytes, maximumRoutes）。
    /// <para>Initializes CommunicationMessageInboxOptions with the supplied maximumMessages, maximumBufferedBytes, maximumRoutes context.</para>
    /// </summary>
    /// <param name="maximumMessages">用于初始化 MaximumMessages 的 int 值。省略时为 <c>128</c>。 / int value used to initialize MaximumMessages. Defaults to <c>128</c>.</param>
    /// <param name="maximumBufferedBytes">用于初始化 MaximumBufferedBytes 的 int 值。省略时为 <c>4_194_304</c>。 / int value used to initialize MaximumBufferedBytes. Defaults to <c>4_194_304</c>.</param>
    /// <param name="maximumRoutes">用于初始化 MaximumRoutes 的 int 值。省略时为 <c>256</c>。 / int value used to initialize MaximumRoutes. Defaults to <c>256</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumMessages is &lt; 1 or &gt; 4096</c>, <c>maximumBufferedBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRoutes is &lt; 1 or &gt; 4096</c>。 / Rejected when a guard holds, including <c>maximumMessages is &lt; 1 or &gt; 4096</c>, <c>maximumBufferedBytes is &lt; 1 or &gt; 268_435_456</c>, <c>maximumRoutes is &lt; 1 or &gt; 4096</c>.</exception>
    public CommunicationMessageInboxOptions(int maximumMessages = 128, int maximumBufferedBytes = 4_194_304,
        int maximumRoutes = 256)
    {
        if (maximumMessages is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumMessages));
        if (maximumBufferedBytes is < 1 or > 268_435_456) throw new ArgumentOutOfRangeException(nameof(maximumBufferedBytes));
        if (maximumRoutes is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumRoutes));
        MaximumMessages = maximumMessages;
        MaximumBufferedBytes = maximumBufferedBytes;
        MaximumRoutes = maximumRoutes;
    }

    /// <summary>
    /// 用于 CommunicationMessageInboxOptions 的 Maximum Messages 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum messages in CommunicationMessageInboxOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumMessages { get; }
    /// <summary>
    /// 用于 CommunicationMessageInboxOptions 的 Maximum Buffered Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum buffered bytes in CommunicationMessageInboxOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumBufferedBytes { get; }
    /// <summary>
    /// 用于 CommunicationMessageInboxOptions 的 Maximum Routes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum routes in CommunicationMessageInboxOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumRoutes { get; }
}
