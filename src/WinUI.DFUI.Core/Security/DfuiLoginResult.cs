// ============================================================================
// 文件名称 / File Name   : DfuiLoginResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiAuthService.cs 拆分 / Extracted from IDfuiAuthService.cs
// 功能说明 / Description : 为 IDfuiAuthService 提供 Success, Failure 操作，调用范围由 DfuiLoginResult 限定。
//                          Provides Success, Failure operations for IDfuiAuthService through DfuiLoginResult.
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
/// <para>Result of an authentication attempt.</para>
/// </summary>
/// <param name="Succeeded">本次调用的 Succeeded 输入，按 bool 约定处理。 / bool input for succeeded in this operation.</param>
/// <param name="Session">限定本次操作所属的连接或会话。省略时为 <c>null</c>。 / Session or connection owning the operation. Defaults to <c>null</c>.</param>
/// <param name="ErrorMessage">本次调用的 ErrorMessage 输入，按 string? 约定处理。省略时为 <c>null</c>。 / string? input for error message in this operation. Defaults to <c>null</c>.</param>
public sealed record DfuiLoginResult(bool Succeeded, DfuiUserSession? Session = null, string? ErrorMessage = null)
{
    /// <summary>
    /// 为 DfuiLoginResult 约定 Success 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the success operation for identity and session permissions within DfuiLoginResult.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <returns>供调用方继续处理的 DfuiLoginResult 结果。 / DfuiLoginResult result for the caller of success.</returns>
    public static DfuiLoginResult Success(DfuiUserSession session) => new(true, session);
    /// <summary>
    /// 为 DfuiLoginResult 约定 Failure 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the failure operation for identity and session permissions within DfuiLoginResult.</para>
    /// </summary>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    /// <returns>供调用方继续处理的 DfuiLoginResult 结果。 / DfuiLoginResult result for the caller of failure.</returns>
    public static DfuiLoginResult Failure(string message) => new(false, null, message);
}
