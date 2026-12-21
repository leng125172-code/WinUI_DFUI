// ============================================================================
// 文件名称 / File Name   : DfuiReAuthRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 为 IDfuiReAuthService 提供 Validate, ArgumentException, ValidName 操作，调用范围由 DfuiReAuthRequest 限定。
//                          Provides Validate, ArgumentException, ValidName operations for IDfuiReAuthService through DfuiReAuthRequest.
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
/// 在 ReAuthService 中隔离 DfuiReAuthRequest 的身份验证和会话权限。
/// <para>Captions and policy for one action. Credentials are collected only when the queued surface opens.</para>
/// </summary>
public sealed class DfuiReAuthRequest
{
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; init; } = "";
    /// <summary>
    /// 供 DfuiReAuthRequest 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiReAuthRequest message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; init; } = "";
    /// <summary>
    /// 供 DfuiReAuthRequest 处理身份验证和会话权限时使用的 Action，按 string 契约传递。
    /// <para>Carries action as string for identity and session permissions in DfuiReAuthRequest.</para>
    /// </summary>
    public string Action { get; init; } = "";
    /// <summary>
    /// 供 DfuiReAuthRequest 处理身份验证和会话权限时使用的 Target，按 string 契约传递。
    /// <para>Carries target as string for identity and session permissions in DfuiReAuthRequest.</para>
    /// </summary>
    public string Target { get; init; } = "";
    /// <summary>
    /// 界面操作要求的最低角色，角色改变后重新判定。
    /// <para>Role requirement evaluated when the session changes.</para>
    /// </summary>
    public DfuiRole RequiredRole { get; init; } = DfuiRole.Engineer;
    /// <summary>
    /// 用于核对当前身份的权限键。
    /// <para>Permission key checked against the active identity.</para>
    /// </summary>
    public string? RequiredPermission { get; init; }

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Title) || Title.Length > 256 || Message is null || Message.Length > 4096 ||
            !ValidName(Action) || !ValidName(Target) || !Enum.IsDefined(RequiredRole) ||
            RequiredPermission is not null && !ValidName(RequiredPermission) ||
            RequiredRole == DfuiRole.None && RequiredPermission is null)
            throw new ArgumentException("The reauthentication request is invalid.");
    }

    private static bool ValidName(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 256
        && value.AsSpan().Trim().Length == value.Length && !value.Any(char.IsControl);
}
