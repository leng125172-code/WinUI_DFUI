// ============================================================================
// 文件名称 / File Name   : DfuiRoleAuthorizationPolicy.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthorizationService.cs 拆分 / Extracted from IDfuiAuthorizationService.cs
// 功能说明 / Description : 为 IDfuiAuthorizationService 提供 Allows 操作，调用范围由 DfuiRoleAuthorizationPolicy 限定。
//                          Provides Allows operations for IDfuiAuthorizationService through DfuiRoleAuthorizationPolicy.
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

internal sealed class DfuiRoleAuthorizationPolicy(IOptions<DfuiAuthorizationOptions> options) : IDfuiAuthorizationPolicy
{
    private readonly FrozenDictionary<string, DfuiRole> _minimumRoles =
        options.Value.MinimumRoles.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// DfuiRoleAuthorizationPolicy 处理 Allows 时使用 IsDefined，结果受本次调用上下文约束。
    /// <para>Uses IsDefined in the DfuiRoleAuthorizationPolicy path for allows.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="permission">传给 TryGetValue 的 string 输入。 / string input to TryGetValue.</param>
    /// <returns>满足 Allows 判定条件时为真。 / True when the allows condition holds.</returns>
    public bool Allows(DfuiUserSession session, string permission) =>
        Enum.IsDefined(session.Role) && _minimumRoles.TryGetValue(permission, out var minimum) && session.Role >= minimum;
}
