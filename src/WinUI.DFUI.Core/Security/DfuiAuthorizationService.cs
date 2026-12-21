// ============================================================================
// 文件名称 / File Name   : DfuiAuthorizationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthorizationService.cs 拆分 / Extracted from IDfuiAuthorizationService.cs
// 功能说明 / Description : 为 IDfuiAuthorizationService 提供 IsAuthorized 操作，调用范围由 DfuiAuthorizationService 限定。
//                          Provides IsAuthorized operations for IDfuiAuthorizationService through DfuiAuthorizationService.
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

internal sealed class DfuiAuthorizationService(
    IDfuiAuthService auth,
    IDfuiAuthorizationPolicy policy,
    ILogger<DfuiAuthorizationService> logger) : IDfuiAuthorizationService
{
    /// <summary>
    /// DfuiAuthorizationService 处理 Is Authorized 时使用 IsNullOrEmpty，结果受本次调用上下文约束。
    /// <para>Uses IsNullOrEmpty in the DfuiAuthorizationService path for is authorized.</para>
    /// </summary>
    /// <param name="requiredRole">传给 HasRole 的 DfuiRole 输入。省略时为 <c>DfuiRole.None</c>。 / DfuiRole input to HasRole. Defaults to <c>DfuiRole.None</c>.</param>
    /// <param name="requiredPermission">传给 LogError 的 string? 输入。省略时为 <c>null</c>。 / string? input to LogError. Defaults to <c>null</c>.</param>
    /// <returns>满足 IsAuthorized 判定条件时为真。 / True when the is authorized condition holds.</returns>
    public bool IsAuthorized(DfuiRole requiredRole = DfuiRole.None, string? requiredPermission = null)
    {
        if (requiredRole == DfuiRole.None && string.IsNullOrEmpty(requiredPermission))
            return true;
        if (!Enum.IsDefined(requiredRole) || auth.IsLocked || auth.CurrentSession is not { } session)
            return false;
        if (requiredRole != DfuiRole.None && !auth.HasRole(requiredRole))
            return false;
        if (string.IsNullOrEmpty(requiredPermission))
            return true;
        if (requiredPermission.AsSpan().Trim().Length != requiredPermission.Length)
            return false;

        try
        {
            return policy.Allows(session, requiredPermission) && !auth.IsLocked && Equals(auth.CurrentSession, session);
        }
        catch (Exception error)
        {
            logger.LogError(error, "DFUI authorization policy could not evaluate {Permission}", requiredPermission);
            return false;
        }
    }
}
