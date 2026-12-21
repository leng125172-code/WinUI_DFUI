// ============================================================================
// 文件名称 / File Name   : CommunicationMessageExecution.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationMessageExecution 中的消息接收和投递。
//                          Handles message reception and delivery in CommunicationMessageExecution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationMessageExecution 的数据边界。
//                          Coordinates data exchanged with CommunicationMessageExecution in Communication.
// 关键约束 / Constraints : 队列接纳与对端处理是不同阶段。
//                          Separate local admission from remote processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationMessageExecution 中的消息接收和投递。
/// <para>Explicit single-owner message receive opt-in. The owner borrows these immutable capacity settings and requires an actual ICommunicationMessageReceiver from its opened session. No receiver is invoked by constructing this configuration.</para>
/// </summary>
public sealed class CommunicationMessageExecution
{
    /// <summary>
    /// 为 CommunicationMessageExecution 绑定本次使用的依赖与初始条件（inboxOptions）。
    /// <para>Initializes CommunicationMessageExecution with the supplied inboxOptions context.</para>
    /// </summary>
    /// <param name="inboxOptions">用于初始化 InboxOptions 的 CommunicationMessageInboxOptions? 值。省略时为 <c>null</c>。 / CommunicationMessageInboxOptions? value used to initialize InboxOptions. Defaults to <c>null</c>.</param>
    public CommunicationMessageExecution(CommunicationMessageInboxOptions? inboxOptions = null)
        => InboxOptions = inboxOptions ?? new();

    /// <summary>
    /// 供 CommunicationMessageExecution 处理消息接收和投递时使用的 InboxOptions，按 CommunicationMessageInboxOptions 契约传递。
    /// <para>Carries inbox options as CommunicationMessageInboxOptions for message reception and delivery in CommunicationMessageExecution.</para>
    /// </summary>
    public CommunicationMessageInboxOptions InboxOptions { get; }
}
