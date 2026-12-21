// ============================================================================
// 文件名称 / File Name   : DfuiAuthorizationOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthorizationService.cs 拆分 / Extracted from IDfuiAuthorizationService.cs
// 功能说明 / Description : 处理 AuthorizationService 中的身份验证和会话权限。
//                          Role grants used by the default policy. Permission names are ordinal and case-sensitive.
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
/// <para>Role grants used by the default policy. Permission names are ordinal and case-sensitive.</para>
/// </summary>
public sealed class DfuiAuthorizationOptions
{
    internal Dictionary<string, DfuiRole> MinimumRoles { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// DfuiAuthorizationOptions 处理 Grant 时使用 IsDefined，结果受本次调用上下文约束。
    /// <para>Grants each permission to this role and higher roles. Repeated grants are additive.</para>
    /// </summary>
    /// <param name="minimumRole">传给 IsDefined 的 DfuiRole 输入。 / DfuiRole input to IsDefined.</param>
    /// <param name="permissions">本次操作要求的权限集合，须对当前会话重新核对。不可为空。 / Permissions checked against the session performing this operation. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(minimumRole) || minimumRole == DfuiRole.None</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(minimumRole) || minimumRole == DfuiRole.None</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>permission.AsSpan().Trim().Length != permission.Length</c>。 / Rejected when a guard holds, including <c>permission.AsSpan().Trim().Length != permission.Length</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void Grant(DfuiRole minimumRole, params string[] permissions)
    {
        if (!Enum.IsDefined(minimumRole) || minimumRole == DfuiRole.None)
            throw new ArgumentOutOfRangeException(nameof(minimumRole));
        ArgumentNullException.ThrowIfNull(permissions);
        foreach (var permission in permissions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(permission);
            if (permission.AsSpan().Trim().Length != permission.Length)
                throw new ArgumentException("Permission names cannot have surrounding whitespace.", nameof(permissions));
        }

        foreach (var permission in permissions)
        {
            if (!MinimumRoles.TryGetValue(permission, out var existing) || minimumRole < existing)
                MinimumRoles[permission] = minimumRole;
        }
    }
}
