// ============================================================================
// 文件名称 / File Name   : IDfuiReAuthPresenter.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiReAuthService.cs 拆分 / Extracted from IDfuiReAuthService.cs
//                          2026-12-21 Codex 说明窗口关闭与回调约束 / Clarified dismissal and callback contracts
// 功能说明 / Description : 为当前操作请求一次身份复核。
//                          Requests identity verification for the current action.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 限制每次提交的核验次数，并等待验证回调和对话框都结束。
//                          Limit verification to one submission per dialog and await both the callback and dismissal.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

/// <summary>
/// 窗口可选的身份复核接口。取消时仍须等待正在执行的核验和原生对话框关闭。
/// <para>Optional window presenter capability. Invoke verify at most once, while the modal is open, and await both verification and native closure. Cancellation must not abandon an active validator.</para>
/// </summary>
public interface IDfuiReAuthPresenter : IDfuiDialogPresenter
{
    /// <summary>
    /// 在对话框内核验操作者身份，每次打开最多提交一次。
    /// <para>Verify the operator’s identity with at most one submission per dialog.</para>
    /// </summary>
    /// <param name="request">对话框标题及本次复核原因。 / Dialog title and reason for reauthentication.</param>
    /// <param name="verify">接收登录请求和本次提交的取消令牌，返回核验结果。关闭窗口前需等待该回调结束。 / Receives the login request and submission token. Await its decision before completing dismissal.</param>
    /// <param name="cancellationToken">调用方请求取消本次交互的信号。 / Caller cancellation for this interaction.</param>
    /// <returns>核验结果，或未提交即关闭时的取消状态。 / Verification outcome, or dismissal if closed without submission.</returns>
    Task<DfuiReAuthResult> ShowReAuthAsync(DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken);
}
