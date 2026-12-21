// ============================================================================
// 文件名称 / File Name   : DfuiReAuthOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 将 MaxFailedAttempts, LockoutDuration, AuditTimeout 等关联数据传给 IDfuiReAuthService，保持同一份上下文。
//                          Groups MaxFailedAttempts, LockoutDuration, AuditTimeout in a single DfuiReAuthOptions context for IDfuiReAuthService.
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
/// 在 ReAuthService 中隔离 DfuiReAuthOptions 的身份验证和会话权限。
/// <para>Host-wide protection for the separate reviewer credential endpoint.</para>
/// </summary>
public sealed class DfuiReAuthOptions
{
    /// <summary>
    /// 供 DfuiReAuthOptions 处理身份验证和会话权限时使用的 MaxFailedAttempts，按 int 契约传递。
    /// <para>Carries max failed attempts as int for identity and session permissions in DfuiReAuthOptions.</para>
    /// </summary>
    public int MaxFailedAttempts { get; set; } = 5;
    /// <summary>
    /// 用于 DfuiReAuthOptions 的 Lockout Duration 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for DfuiReAuthOptions lockout duration. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(1);
    /// <summary>
    /// 用于 DfuiReAuthOptions 的 Audit Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Independent audit deadline; page cancellation must not erase a decision already made.</para>
    /// </summary>
    public TimeSpan AuditTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
