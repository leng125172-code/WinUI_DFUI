// ============================================================================
// 文件名称 / File Name   : CommunicationCommandSubmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandQueue.cs 拆分 / Extracted from CommunicationCommandQueue.cs
// 功能说明 / Description : 将 Admission, Ticket 等关联数据传给 CommunicationCommandQueue，保持同一份上下文。
//                          Groups Admission, Ticket in a single CommunicationCommandSubmission context for CommunicationCommandQueue.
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
/// 将 CommunicationCommandQueue 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationCommandQueue fields together for a single invocation.</para>
/// </summary>
/// <param name="Admission">接纳阶段的判定，已接纳的操作仍可能在执行时失败。 / Admission outcome. Accepted operations may still fail during execution.</param>
/// <param name="Ticket">用于读取操作的最终结果，接纳状态和执行结果应分开检查。 / Handle for observing the final outcome separately from the admission decision.</param>
public sealed record CommunicationCommandSubmission(CommunicationCommandAdmission Admission, CommunicationCommandTicket Ticket);
