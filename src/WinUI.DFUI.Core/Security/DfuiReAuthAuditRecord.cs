// ============================================================================
// 文件名称 / File Name   : DfuiReAuthAuditRecord.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 将 AttemptId, TimestampUtc, Operator, Reviewer 等关联数据传给 IDfuiReAuthService，保持同一份上下文。
//                          Groups AttemptId, TimestampUtc, Operator, Reviewer in a single DfuiReAuthAuditRecord context for IDfuiReAuthService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthService 的数据边界。
//                          Coordinates data exchanged with ReAuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

/// <summary>
/// 将 ReAuthService 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Credential-free decision audit. ClaimedReviewer is unverified input unless Reviewer is present.</para>
/// </summary>
/// <param name="AttemptId">关联同一次身份核验或复核流程的记录。 / Correlation identifier for one verification attempt.</param>
/// <param name="TimestampUtc">用于跨时区比较事件先后的 UTC 时间。 / UTC event time for ordering records across time zones.</param>
/// <param name="Operator">本次调用的 Operator 输入，按 DfuiUserSession? 约定处理。 / DfuiUserSession? input for operator in this operation.</param>
/// <param name="Reviewer">复核身份须经独立验证，不能根据显示名授予权限。 / Reviewer identity requiring independent verification before authorization.</param>
/// <param name="ClaimedReviewer">复核身份须经独立验证，不能根据显示名授予权限。 / Reviewer identity requiring independent verification before authorization.</param>
/// <param name="Action">本次调用的 Action 输入，按 string 约定处理。 / string input for action in this operation.</param>
/// <param name="Target">本次调用的 Target 输入，按 string 约定处理。 / string input for target in this operation.</param>
/// <param name="Status">本次调用的 Status 输入，按 DfuiReAuthStatus 约定处理。 / DfuiReAuthStatus input for status in this operation.</param>
public sealed record DfuiReAuthAuditRecord(Guid AttemptId, DateTimeOffset TimestampUtc, DfuiUserSession? Operator,
    DfuiUserSession? Reviewer, string ClaimedReviewer, string Action, string Target, DfuiReAuthStatus Status);
