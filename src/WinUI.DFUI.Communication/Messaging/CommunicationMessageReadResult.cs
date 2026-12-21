// ============================================================================
// 文件名称 / File Name   : CommunicationMessageReadResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationMessageInbox.cs 拆分 / Extracted from CommunicationMessageInbox.cs
// 功能说明 / Description : 将 Session, Messages, Completed, Statistics 等关联数据传给 CommunicationMessageInbox，保持同一份上下文。
//                          Groups Session, Messages, Completed, Statistics in a single CommunicationMessageReadResult context for CommunicationMessageInbox.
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
/// 将 CommunicationMessageInbox 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationMessageInbox fields together for a single invocation.</para>
/// </summary>
/// <param name="Session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
/// <param name="Messages">本次处理使用的 Messages 集合，调用期间保持内容稳定。 / Input sequence for messages. Keep it stable during the call.</param>
/// <param name="Completed">数据源已结束，读取方应结合剩余数据判断何时退出。 / The source has completed. Check remaining buffered data before ending the read loop.</param>
/// <param name="Statistics">本次调用的 Statistics 输入，按 CommunicationMessageInboxSnapshot 约定处理。 / CommunicationMessageInboxSnapshot input for statistics in this operation.</param>
public sealed record CommunicationMessageReadResult(CommunicationSessionId Session,
    IReadOnlyList<CommunicationMessageEnvelope> Messages, bool Completed, CommunicationMessageInboxSnapshot Statistics);
