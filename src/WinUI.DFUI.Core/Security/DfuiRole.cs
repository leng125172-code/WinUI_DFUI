// ============================================================================
// 文件名称 / File Name   : DfuiRole.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 区分 IDfuiAuthService 中的 None, Operator, Engineer, Administrator 等取值，供调用方选择处理分支。
//                          Distinguishes None, Operator, Engineer, Administrator in IDfuiAuthService for callers handling each case.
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
/// 限定 AuthService 可识别的 DfuiRole 分支，调用方须处理不支持的取值。
/// <para>Industrial workbench privilege levels ordered from lowest to highest.</para>
/// </summary>
public enum DfuiRole
{
    /// <summary>未指定额外状态或原因。 / No additional state or reason is specified.</summary>
    None = 0,
    /// <summary>操作员角色，按分配的权限执行操作。 / Operator role with assigned permissions.</summary>
    Operator = 1,
    /// <summary>工程师角色，按分配的权限执行操作。 / Engineer role with assigned permissions.</summary>
    Engineer = 2,
    /// <summary>管理员角色，具体权限仍由授权策略决定。 / Administrator role subject to authorization policy.</summary>
    Administrator = 3
}
