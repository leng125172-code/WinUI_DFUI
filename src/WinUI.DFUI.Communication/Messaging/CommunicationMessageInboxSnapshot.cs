// ============================================================================
// 文件名称 / File Name   : CommunicationMessageInboxSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationMessageInbox.cs 拆分 / Extracted from CommunicationMessageInbox.cs
// 功能说明 / Description : 将 Session, Completed, Disposed, Reading 等关联数据传给 CommunicationMessageInbox，保持同一份上下文。
//                          Groups Session, Completed, Disposed, Reading in a single CommunicationMessageInboxSnapshot context for CommunicationMessageInbox.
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
/// <param name="Completed">数据源已结束，读取方应结合剩余数据判断何时退出。 / The source has completed. Check remaining buffered data before ending the read loop.</param>
/// <param name="Disposed">资源清理后的终止标志，后续调用不得复用已释放实例。 / Terminal disposal flag guarding against reuse of released resources.</param>
/// <param name="Reading">本次调用的 Reading 输入，按 bool 约定处理。 / bool input for reading in this operation.</param>
/// <param name="BufferedMessages">已进入收件箱但尚未取走的消息条数。 / Messages waiting for the consumer to drain the inbox.</param>
/// <param name="BufferedBytes">缓冲区已计入容量限制的字节数。 / Buffered bytes charged against the capacity limit.</param>
/// <param name="Routes">本次调用的 Routes 输入，按 int 约定处理。 / int input for routes in this operation.</param>
/// <param name="Accepted">通过接纳检查的累计次数，实际执行结果另计。 / Cumulative admissions counted independently of execution results.</param>
/// <param name="Delivered">已交付给读取方的消息数量。 / Messages handed to the reader.</param>
/// <param name="RejectedOldSequence">因序号未向前推进而拒收的次数。 / Rejections caused by non-advancing sequence numbers.</param>
/// <param name="RejectedCapacity">因剩余容量不足而拒绝的次数。 / Rejections caused by insufficient remaining capacity.</param>
/// <param name="RejectedWrongSession">因消息所属会话与当前会话不符而拒收的次数。 / Rejections caused by a session identity mismatch.</param>
/// <param name="UndeliveredOnDispose">释放收件箱时仍未交付给读取方的消息数。 / Messages still undelivered when the inbox was disposed.</param>
public sealed record CommunicationMessageInboxSnapshot(CommunicationSessionId Session, bool Completed, bool Disposed,
    bool Reading, int BufferedMessages, long BufferedBytes, int Routes, long Accepted, long Delivered,
    long RejectedOldSequence, long RejectedCapacity, long RejectedWrongSession, long UndeliveredOnDispose);
