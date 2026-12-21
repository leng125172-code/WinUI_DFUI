// ============================================================================
// 文件名称 / File Name   : IDfuiReAuthService.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ReAuthService 中的身份验证和会话权限。
//                          Handles identity and session permissions in ReAuthService.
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
/// 处理 ReAuthService 中的身份验证和会话权限。
/// <para>Verifies a different reviewer without signing out, navigating, or changing the active operator.</para>
/// </summary>
public interface IDfuiReAuthService
{
    /// <summary>
    /// 在 IDfuiReAuthService 中调度 Verify，调用方需要观察异步结果及异常。
    /// <para>Coordinates verify in IDfuiReAuthService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="windowId">限定操作范围的窗口标识。 / Window identity delimiting the operation.</param>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 VerifyAsync 的处理结果。 / Await for the result of verify.</returns>
    Task<DfuiReAuthResult> VerifyAsync(string windowId, DfuiReAuthRequest request, CancellationToken cancellationToken = default);
}
