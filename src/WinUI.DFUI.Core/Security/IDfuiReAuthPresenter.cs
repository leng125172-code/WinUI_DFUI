// ============================================================================
// 文件名称 / File Name   : IDfuiReAuthPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
// 功能说明 / Description : 为 IDfuiReAuthService 提供 ShowReAuthAsync 操作，调用范围由 IDfuiReAuthPresenter 限定。
//                          Provides ShowReAuthAsync operations for IDfuiReAuthService through IDfuiReAuthPresenter.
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
/// 在 ReAuthService 中隔离 IDfuiReAuthPresenter 的身份验证和会话权限。
/// <para>Optional window presenter capability. Invoke verify at most once, while the modal is open, and await both verification and native closure. Cancellation must not abandon an active validator.</para>
/// </summary>
public interface IDfuiReAuthPresenter : IDfuiDialogPresenter
{
    /// <summary>
    /// 在 IDfuiReAuthPresenter 中调度 Show Re Auth，调用方需要观察异步结果及异常。
    /// <para>Coordinates show re auth in IDfuiReAuthPresenter. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="verify">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 ShowReAuthAsync 的处理结果。 / Await for the result of show re auth.</returns>
    Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken);
}
