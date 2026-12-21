// ============================================================================
// 文件名称 / File Name   : CommunicationPublishSubmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationPublishQueue.cs 拆分 / Extracted from CommunicationPublishQueue.cs
// 功能说明 / Description : 将 Admission, Ticket 等关联数据传给 CommunicationPublishQueue，保持同一份上下文。
//                          Groups Admission, Ticket in a single CommunicationPublishSubmission context for CommunicationPublishQueue.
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
/// 将 CommunicationPublishQueue 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationPublishQueue fields together for a single invocation.</para>
/// </summary>
/// <param name="Admission">接纳阶段的判定，已接纳的操作仍可能在执行时失败。 / Admission outcome. Accepted operations may still fail during execution.</param>
/// <param name="Ticket">用于读取操作的最终结果，接纳状态和执行结果应分开检查。 / Handle for observing the final outcome separately from the admission decision.</param>
public sealed record CommunicationPublishSubmission(CommunicationPublishAdmission Admission,
    CommunicationPublishTicket Ticket);
