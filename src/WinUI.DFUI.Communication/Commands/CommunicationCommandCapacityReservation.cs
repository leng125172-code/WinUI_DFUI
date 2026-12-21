// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacityReservation.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacity.cs 拆分 / Extracted from CommunicationCommandCapacity.cs
// 功能说明 / Description : 封装额度判定及对应租约，拒绝时没有需要归还的额度。
//                          Pairs an admission decision with its lease. A refusal holds no quota.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按租约归还容量，并分开统计条数和字节不足导致的拒绝。
//                          Release capacity through leases and count slot and byte refusals independently.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 封装额度判定及对应租约，拒绝时没有需要归还的额度。
/// <para>Pairs an admission decision with its lease. A refusal holds no quota.</para>
/// </summary>
/// <param name="Admission">接纳阶段的判定，已接纳的操作仍可能在执行时失败。 / Admission outcome. Accepted operations may still fail during execution.</param>
/// <param name="Lease">持有期间占用对应资源，使用结束后由持有方释放。 / Reservation held until its owner releases the resource.</param>
public sealed record CommunicationCommandCapacityReservation(CommunicationCommandCapacityAdmission Admission, CommunicationCommandCapacityLease? Lease);
