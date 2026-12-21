// ============================================================================
// 文件名称 / File Name   : DfuiUserSession.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 将 Account, DisplayName, Role, Shift 等关联数据传给 IDfuiAuthService，保持同一份上下文。
//                          Groups Account, DisplayName, Role, Shift in a single DfuiUserSession context for IDfuiAuthService.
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
/// 将 AuthService 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Authenticated industrial operator session.</para>
/// </summary>
/// <param name="Account">用于身份匹配的账号标识，显示名称不能替代该值。 / Account identity used for matching independently of the display name.</param>
/// <param name="DisplayName">供用户识别账号的显示名称，授权时应使用稳定标识。 / Account label for display. Use the stable identifier for authorization.</param>
/// <param name="Role">本次调用的 Role 输入，按 DfuiRole 约定处理。 / DfuiRole input for role in this operation.</param>
/// <param name="Shift">本次调用的 Shift 输入，按 string 约定处理。 / string input for shift in this operation.</param>
/// <param name="SignedInAt">本次身份验证成功的时间，切换账号后应以新会话为准。 / Sign-in time associated with this session only.</param>
public sealed record DfuiUserSession(
    string Account,
    string DisplayName,
    DfuiRole Role,
    string Shift,
    DateTimeOffset SignedInAt);
