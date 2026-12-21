// ============================================================================
// 文件名称 / File Name   : CommunicationPointWriteProgress.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationWriteAttempt.cs 拆分 / Extracted from CommunicationWriteAttempt.cs
// 功能说明 / Description : 保留单个点位的阶段和原因，便于还原部分成功的批次。
//                          Captures one point's stage and reason to preserve partial batch outcomes.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在同一把锁下核对会话归属并推进点位状态。
//                          Checks ownership and advances point states under one lock.
// 关键约束 / Constraints : 进入发送阶段后不能改记为未发送，也不自动重放。
//                          Never relabel a potential send as unsent or replay it automatically.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Collections.ObjectModel;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 保留单个点位的阶段和原因，便于还原部分成功的批次。
/// <para>Captures one point's stage and reason to preserve partial batch outcomes.</para>
/// </summary>
/// <param name="Stage">当前已确认的发送阶段。 / Current evidenced send stage.</param>
/// <param name="Failure">该阶段记录的失败原因。 / Failure reason recorded at that stage.</param>
public sealed record CommunicationPointWriteProgress(CommunicationWriteStage Stage, CommunicationWriteFailure Failure);
