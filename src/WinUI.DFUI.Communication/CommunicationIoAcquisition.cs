// ============================================================================
// 文件名称 / File Name   : CommunicationIoAcquisition.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationIoBudget.cs 拆分 / Extracted from CommunicationIoBudget.cs
// 功能说明 / Description : 将 Admission, Lease 等关联数据传给 CommunicationIoBudget，保持同一份上下文。
//                          Groups Admission, Lease in a single CommunicationIoAcquisition context for CommunicationIoBudget.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationIoBudget 的数据边界。
//                          Coordinates data exchanged with CommunicationIoBudget in Communication.
// 关键约束 / Constraints : 异步及同步回退分别计数，在途操作退出后归还配额。
//                          Account for asynchronous and synchronous fallback work separately and release slots on completion.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 将 CommunicationIoBudget 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related CommunicationIoBudget fields together for a single invocation.</para>
/// </summary>
/// <param name="Admission">接纳阶段的判定，已接纳的操作仍可能在执行时失败。 / Admission outcome. Accepted operations may still fail during execution.</param>
/// <param name="Lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
public sealed record CommunicationIoAcquisition(CommunicationIoAdmission Admission, CommunicationIoLease? Lease);
