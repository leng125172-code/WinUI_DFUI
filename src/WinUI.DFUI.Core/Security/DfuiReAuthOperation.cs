// ============================================================================
// 文件名称 / File Name   : DfuiReAuthOperation.cs
// 项目/模块 / Module      : WinUI.DFUI.Security
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ReAuthOperation 中的身份验证和会话权限。
//                          Handles identity and session permissions in ReAuthOperation.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Security 内协调调用方和 ReAuthOperation 的数据边界。
//                          Coordinates data exchanged with ReAuthOperation in Security.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Security;

internal static class DfuiReAuthOperation
{
    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiReAuthOperation 中执行 Present，等待 verify 返回后再继续后续处理。
    /// <para>Coordinates present in DfuiReAuthOperation, awaiting verify before continuing.</para>
    /// </summary>
    /// <param name="presenter">传给 PresentAsync 的 IDfuiDialogPresenter 输入。 / IDfuiDialogPresenter input to PresentAsync.</param>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="verify">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <returns>异步完成后提供 PresentAsync 的处理结果。 / Await for the result of present.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>ended || pending is not null</c>。 / Rejected when a guard holds, including <c>ended || pending is not null</c>.</exception>
    public static async Task<DfuiReAuthResult> PresentAsync(IDfuiDialogPresenter presenter, DfuiReAuthRequest request,
        Func<DfuiLoginRequest, CancellationToken, Task<DfuiReAuthResult>> verify, CancellationToken cancellationToken, ILogger logger)
    {
        if (presenter is not IDfuiReAuthPresenter review) return new(DfuiReAuthStatus.Unavailable);
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var closing = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var gate = new object();
        bool ended = false;
        Task<DfuiReAuthResult>? pending = null;
        Task<DfuiReAuthResult> Start(DfuiLoginRequest credentials, CancellationToken token)
        {
            lock (gate)
            {
                if (ended || pending is not null) throw new InvalidOperationException("The reauthentication submission is no longer available.");
                async Task<DfuiReAuthResult> Run()
                {
                    using var linked = CancellationTokenSource.CreateLinkedTokenSource(closing.Token, token);
                    return await verify(credentials, linked.Token).ConfigureAwait(false);
                }
                return pending = Run();
            }
        }
        try { return await review.ShowReAuthAsync(request, Start, cancellationToken).ConfigureAwait(true); }
        finally
        {
            Task<DfuiReAuthResult>? active;
            lock (gate) { ended = true; active = pending; }
            try { closing.Cancel(); }
            catch (AggregateException error) { logger.LogWarning("A review cancellation callback failed ({ExceptionType})", error.GetType().Name); }
            if (active is not null)
            {
                try { await active.ConfigureAwait(true); }
                catch (OperationCanceledException) when (closing.IsCancellationRequested) { }
            }
        }
    }
}
