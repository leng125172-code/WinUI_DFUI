// ============================================================================
// 文件名称 / File Name   : CommunicationPublishProgress.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationMessageContracts.cs 拆分 / Extracted from CommunicationMessageContracts.cs
// 功能说明 / Description : 保留同一时刻的发布阶段和失败原因。
//                          Captures the publication stage and failure reason at the same instant.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 按连接和操作标识跟踪消息准入及应答。
//                          Tracks admission and acknowledgements by connection and operation identity.
// 关键约束 / Constraints : 只有宿主接纳新消息后才能确认，协议应答不证明下游已处理。
//                          Acknowledge new messages only after host admission. Protocol replies do not prove downstream processing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 保留同一时刻的发布阶段和失败原因。
/// <para>Captures the publication stage and failure reason at the same instant.</para>
/// </summary>
/// <param name="Stage">当前可证实的阶段。 / Current evidenced stage.</param>
/// <param name="Failure">与该阶段对应的结果原因。 / Reason associated with that stage.</param>
public sealed record CommunicationPublishProgress(CommunicationPublishStage Stage, CommunicationPublishFailure Failure);
