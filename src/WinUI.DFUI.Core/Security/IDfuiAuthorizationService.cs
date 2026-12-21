// ============================================================================
// 文件名称 / File Name   : IDfuiAuthorizationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 AuthorizationService 中的身份验证和会话权限。
//                          Handles identity and session permissions in AuthorizationService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 AuthorizationService 的数据边界。
//                          Coordinates data exchanged with AuthorizationService in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Frozen;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace WinUI.DFUI.Security;

/// <summary>
/// 处理 AuthorizationService 中的身份验证和会话权限。
/// <para>Checks the active, unlocked host session before a protected operation.</para>
/// </summary>
public interface IDfuiAuthorizationService
{
    /// <summary>
    /// 为 IDfuiAuthorizationService 约定 Is Authorized 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the is authorized operation for identity and session permissions within IDfuiAuthorizationService.</para>
    /// </summary>
    /// <param name="requiredRole">传给 IsAuthorized 的 DfuiRole 输入。省略时为 <c>DfuiRole.None</c>。 / DfuiRole input to IsAuthorized. Defaults to <c>DfuiRole.None</c>.</param>
    /// <param name="requiredPermission">传给 IsAuthorized 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsAuthorized. Defaults to <c>null</c>.</param>
    /// <returns>满足 IsAuthorized 判定条件时为真。 / True when the is authorized condition holds.</returns>
    bool IsAuthorized(DfuiRole requiredRole = DfuiRole.None, string? requiredPermission = null);
}
