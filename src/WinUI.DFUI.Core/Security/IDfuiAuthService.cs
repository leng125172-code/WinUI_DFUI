// ============================================================================
// 文件名称 / File Name   : IDfuiAuthService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 AuthService 中的身份验证和会话权限。
//                          Handles identity and session permissions in AuthService.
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
/// <para>Manages operator authentication, role checks, and workbench lock state inside <see cref="Microsoft.Extensions.Hosting.IHost"/>.</para>
/// </summary>
public interface IDfuiAuthService
{
    /// <summary>
    /// 供 IDfuiAuthService 处理身份验证和会话权限时使用的 CurrentSession，按 DfuiUserSession? 契约传递。
    /// <para>Carries current session as DfuiUserSession? for identity and session permissions in IDfuiAuthService.</para>
    /// </summary>
    DfuiUserSession? CurrentSession { get; }
    /// <summary>
    /// 当前身份是否已通过认证，具体操作仍须授权。
    /// <para>Whether identity has been verified independently of authorization.</para>
    /// </summary>
    bool IsAuthenticated { get; }
    /// <summary>
    /// 当前交互受到锁定限制，恢复前须重新确认状态。
    /// <para>Interaction remains locked pending state verification.</para>
    /// </summary>
    bool IsLocked { get; }
    /// <summary>
    /// 为 IDfuiAuthService 约定 Has Role 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the has role operation for identity and session permissions within IDfuiAuthService.</para>
    /// </summary>
    /// <param name="requiredRole">传给 HasRole 的 DfuiRole 输入。 / DfuiRole input to HasRole.</param>
    /// <returns>满足 HasRole 判定条件时为真。 / True when the has role condition holds.</returns>
    bool HasRole(DfuiRole requiredRole);
    /// <summary>
    /// 在 IDfuiAuthService 的 Session Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>In the built-in implementation, reports the current session on the attached UI dispatcher, or on the calling thread without one.</para>
    /// </summary>
    event EventHandler<DfuiUserSession?>? SessionChanged;
    /// <inheritdoc />
    /// <remarks>
    /// 在 IDfuiAuthService 的 Lock State Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiAuthService subscribers of Lock State Changed. Detach handlers when their owner exits.</para>
    /// </remarks>
    event EventHandler<bool>? LockStateChanged;

    /// <summary>
    /// 在 IDfuiAuthService 中调度 Sign In，调用方需要观察异步结果及异常。
    /// <para>Coordinates sign in in IDfuiAuthService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 SignInAsync 的处理结果。 / Await for the result of sign in.</returns>
    Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default);
    /// <summary>
    /// 为 IDfuiAuthService 约定 Lock 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the lock operation for identity and session permissions within IDfuiAuthService.</para>
    /// </summary>
    void Lock();
    /// <summary>
    /// 为 IDfuiAuthService 约定 Sign Out 的调用边界，依据身份验证和会话权限的当前状态处理。
    /// <para>Defines the sign out operation for identity and session permissions within IDfuiAuthService.</para>
    /// </summary>
    void SignOut();
}
