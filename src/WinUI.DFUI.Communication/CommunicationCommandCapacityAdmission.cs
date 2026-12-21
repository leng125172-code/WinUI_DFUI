// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacityAdmission.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacity.cs 拆分 / Extracted from CommunicationCommandCapacity.cs
// 功能说明 / Description : 区分预留成功、条数已满和剩余字节不足，条数优先检查。
//                          Distinguishes success from count and byte limits. Count is checked first.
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
/// 区分预留成功、条数已满和剩余字节不足，条数优先检查。
/// <para>Distinguishes success from count and byte limits. Count is checked first.</para>
/// </summary>
public enum CommunicationCommandCapacityAdmission {
    /// <summary>名额和字节均已预留，使用后需释放租约。 / Both quotas are reserved. Dispose the lease after use.</summary>
    Granted,
    /// <summary>所有名额均已占用，本次没有预留字节。 / No slot is free. This attempt reserved no bytes.</summary>
    CountLimit,
    /// <summary>剩余字节无法容纳该载荷，本次没有占用名额。 / Insufficient bytes for the payload. No slot was taken.</summary>
    ByteLimit }
