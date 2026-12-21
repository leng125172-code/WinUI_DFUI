// ============================================================================
// 文件名称 / File Name   : DfuiBusyOperation.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 为 DfuiWindowInteractions 提供 PresentAsync, NotSupportedException, Run 操作，调用范围由 DfuiBusyOperation 限定。
//                          Provides PresentAsync, NotSupportedException, Run operations for DfuiWindowInteractions through DfuiBusyOperation.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Dialogs 内协调调用方和 WindowInteractions 的数据边界。
//                          Coordinates data exchanged with WindowInteractions in Dialogs.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Dialogs;

internal static class DfuiBusyOperation
{
    /// <summary>
    /// 在 DfuiBusyOperation 中执行 Present，等待 Run 返回后再继续后续处理。
    /// <para>Coordinates present in DfuiBusyOperation, awaiting Run before continuing.</para>
    /// </summary>
    /// <param name="presenter">传给 InvalidOperationException 的 IDfuiDialogPresenter 输入。 / IDfuiDialogPresenter input to InvalidOperationException.</param>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="operation">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <returns>异步完成后提供 PresentAsync 的处理结果。 / Await for the result of present.</returns>
    /// <exception cref="NotSupportedException">不满足调用要求，触发条件包括 <c>presenter is not IDfuiInteractionPresenter interactions</c>。 / Rejected when a guard holds, including <c>presenter is not IDfuiInteractionPresenter interactions</c>.</exception>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>Interlocked.Exchange(ref started, 1) != 0</c>, <c>status == DfuiDialogStatus.Accepted &amp;&amp; work is null</c>。 / Rejected when a guard holds, including <c>Interlocked.Exchange(ref started, 1) != 0</c>, <c>status == DfuiDialogStatus.Accepted &amp;&amp; work is null</c>.</exception>
    public static async Task<DfuiDialogStatus> PresentAsync(IDfuiDialogPresenter presenter, DfuiBusyRequest request,
        Func<CancellationToken, Task> operation, CancellationToken cancellationToken, ILogger logger)
    {
        if (presenter is not IDfuiInteractionPresenter interactions)
            throw new NotSupportedException("The window presenter does not support busy operations.");
        Task? work = null;
        using var presentationFailed = new CancellationTokenSource();
        int started = 0;
        async Task Run(CancellationToken userCancellation)
        {
            // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
            // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, userCancellation, presentationFailed.Token);
            await Task.Run(() => operation(linked.Token), linked.Token).ConfigureAwait(false);
        }
        Task Start(CancellationToken userCancellation)
        {
            if (Interlocked.Exchange(ref started, 1) != 0)
                throw new InvalidOperationException("A busy operation can only be started once.");
            return work = Run(userCancellation);
        }
        DfuiDialogStatus status = DfuiDialogStatus.Dismissed;
        Exception? presentationError = null;
        try { status = await interactions.RunBusyAsync(request, Start, cancellationToken).ConfigureAwait(true); }
        catch (Exception error)
        {
            presentationError = error;
            try { presentationFailed.Cancel(); }
            catch (AggregateException failure) { logger.LogWarning(failure, "A busy operation cancellation callback failed after presentation failure"); }
        }
        if (work is not null)
        {
            try { await work.ConfigureAwait(true); }
            catch (OperationCanceledException) when (presentationError is not null) { }
            catch (OperationCanceledException) when (presentationError is null && status == DfuiDialogStatus.Dismissed && !cancellationToken.IsCancellationRequested) { }
        }
        if (presentationError is not null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(presentationError).Throw();
        if (status == DfuiDialogStatus.Accepted && work is null)
            throw new InvalidOperationException("The presenter accepted a busy operation without starting it.");
        return status;
    }
}
