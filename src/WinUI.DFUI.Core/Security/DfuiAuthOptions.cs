// ============================================================================
// 文件名称 / File Name   : DfuiAuthOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 处理 AuthService 中的身份验证和会话权限。
//                          Security policy for the terminal's built-in auth service.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 AuthService 的数据边界。
//                          Coordinates data exchanged with AuthService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Security;

/// <summary>
/// 处理 AuthService 中的身份验证和会话权限。
/// <para>Security policy for the terminal's built-in auth service.</para>
/// </summary>
public sealed class DfuiAuthOptions
{
    /// <summary>
    /// 供 DfuiAuthOptions 处理身份验证和会话权限时使用的 MaxFailedAttempts，按 int 契约传递。
    /// <para>Rejected attempts across all login modes before the terminal pauses sign-in. Zero disables this policy.</para>
    /// </summary>
    public int MaxFailedAttempts { get; set; } = 5;
    /// <summary>
    /// 用于 DfuiAuthOptions 的 Lockout Duration 时间计算，调用方应保持计时基准一致。
    /// <para>Time interval for DfuiAuthOptions lockout duration. Use a consistent time base.</para>
    /// </summary>
    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(1);
    /// <summary>
    /// 用于 DfuiAuthOptions 的 Idle Lock Timeout 时间计算，调用方应保持计时基准一致。
    /// <para>Local input inactivity before locking. Use <see cref="Timeout.InfiniteTimeSpan"/> to disable.</para>
    /// </summary>
    public TimeSpan IdleLockTimeout { get; set; } = TimeSpan.FromMinutes(15);
    /// <summary>
    /// 用于 DfuiAuthOptions 的 Session Lifetime 时间计算，调用方应保持计时基准一致。
    /// <para>Maximum time since successful sign-in. Use <see cref="Timeout.InfiniteTimeSpan"/> to disable.</para>
    /// </summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(12);
}
