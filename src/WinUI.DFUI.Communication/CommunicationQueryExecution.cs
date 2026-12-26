// ============================================================================
// 文件名称 / File Name   : CommunicationQueryExecution.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 在会话内串行执行受限的状态查询。
//                          Run bounded status queries within one session.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 在会话内串行执行受限的状态查询。
//                          Run bounded status queries within one session.
// 关键约束 / Constraints : 驱动和取消回调全部退出后才释放预算，超时不重发。
//                          Retain capacity through driver and callback exit. Never retry on timeout.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication;

using WinUI.DFUI.Communication.Abstractions;

internal sealed class CommunicationQueryExecution(CommunicationQueryDefinition definition, CommunicationIoBudget budget,
    CommunicationIoKind kind, Task hostStopping)
{
    private ICommunicationQueryExecutor? _driver;
    private Task? _stopped;
    private Task? _fault;

    internal void Attach(ICommunicationSessionLifetime session, Task stopped, Task? fault)
    {
        _driver = session as ICommunicationQueryExecutor
            ?? throw new CommunicationSessionLifecycleException(CommunicationSessionFailure.ReadNotSupported);
        _stopped = stopped;
        _fault = fault;
    }

    internal bool Online => _stopped is { IsCompleted: false } && _fault?.IsCompleted != true && !hostStopping.IsCompleted;

    internal async Task<CommunicationQueryResult> ExecuteAsync(CommunicationQueryRequest request,
        SemaphoreSlim serial, TimeProvider clock, long started, Task stopping, Task failure,
        CancellationToken lifetime, CancellationToken caller,
        Action<CommunicationSessionFailure, CommunicationFailureKind?> fail)
    {
        // [AI-Note] 调用方正持有宿主和会话锁。先让出线程，避免在界面线程同步调用驱动。
        // [AI-Note] Admission holds host and session locks. Yield before any synchronous driver work on a UI caller.
        await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        try
        {
            var remaining = definition.Timeout - clock.GetElapsedTime(started);
            if (remaining <= TimeSpan.Zero) return new(CommunicationQueryStatus.TimedOut);
            using var deadline = new CancellationTokenSource(remaining, clock);
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(lifetime, caller, deadline.Token);
            CommunicationQueryStatus? Interrupted()
            {
                if (deadline.IsCancellationRequested || clock.GetElapsedTime(started) >= definition.Timeout)
                    return CommunicationQueryStatus.TimedOut;
                if (stopping.IsCompleted || failure.IsCompleted || lifetime.IsCancellationRequested || !Online)
                    return CommunicationQueryStatus.Stopping;
                return caller.IsCancellationRequested ? CommunicationQueryStatus.Canceled : null;
            }

            try
            {
                await serial.WaitAsync(waiting.Token).ConfigureAwait(false);
                try
                {
                    var grant = await budget.AcquireAsync(kind, waiting.Token).ConfigureAwait(false);
                    using var lease = grant.Lease;
                    if (Interrupted() is { } status) return new(status);
                    if (lease is null) return new(grant.Admission == CommunicationIoAdmission.Stopping
                        ? CommunicationQueryStatus.Stopping : CommunicationQueryStatus.Busy);
                    return await InvokeAsync(request, waiting.Token, deadline.Token, Interrupted, fail).ConfigureAwait(false);
                }
                finally { serial.Release(); }
            }
            catch (OperationCanceledException) when (waiting.IsCancellationRequested)
            {
                return new(Interrupted() ?? CommunicationQueryStatus.Canceled);
            }
        }
        catch (Exception error)
        {
            fail(CommunicationSessionFailure.ReadFailed, CommunicationSessionFault.Classify(error));
            return new(CommunicationQueryStatus.Failed);
        }
    }

    private async Task<CommunicationQueryResult> InvokeAsync(CommunicationQueryRequest request,
        CancellationToken cancellation, CancellationToken deadline, Func<CommunicationQueryStatus?> interrupted,
        Action<CommunicationSessionFailure, CommunicationFailureKind?> fail)
    {
        // [AI-Note] 仅在进入驱动后将超时视为连接故障，等待预算时没有发出任何请求。
        // [AI-Note] Fault the connection only on driver timeout. Waiting for capacity sends no request.
        using var sdk = new CancellationTokenSource();
        var cancel = new Lazy<Task>(sdk.CancelAsync);
        const int waiting = 0, committed = 1, expired = 2;
        var phase = waiting;
        void Expire()
        {
            if (Interlocked.Exchange(ref phase, expired) == committed)
                fail(CommunicationSessionFailure.ReadTimedOut, null);
        }

        var cancelRegistration = cancellation.UnsafeRegister(state => { _ = cancel.Value; }, null);
        var timeoutRegistration = deadline.UnsafeRegister(_ => Expire(), null);
        CommunicationQueryResponse? response = null;
        try
        {
            if (interrupted() is { } status) return new(status);
            // [AI-Note] 若注册回调期间已超时，不能启动驱动，也不能让空闲连接退役。
            // [AI-Note] A deadline during registration must neither dispatch nor retire an unused connection.
            if (Interlocked.CompareExchange(ref phase, committed, waiting) != waiting)
                return new(CommunicationQueryStatus.TimedOut);
            response = await _driver!.QueryAsync(request, sdk.Token).ConfigureAwait(false);
        }
        catch (CommunicationTransportException error) when (error.Kind == CommunicationFailureKind.UnsupportedOperation)
        {
            return new(interrupted() ?? CommunicationQueryStatus.NotAllowed);
        }
        catch (OperationCanceledException error) when (sdk.IsCancellationRequested && error.CancellationToken == sdk.Token) { }
        catch (Exception error)
        {
            fail(CommunicationSessionFailure.ReadFailed, CommunicationSessionFault.Classify(error));
            return new(deadline.IsCancellationRequested ? CommunicationQueryStatus.TimedOut : CommunicationQueryStatus.Failed);
        }
        finally
        {
            // [AI-Note] 先断开取消转发，再等已启动的回调退出，期间持有串行锁和全局额度。
            // [AI-Note] Detach forwarding and drain callbacks before releasing the serial lock or shared lease.
            await cancelRegistration.DisposeAsync().ConfigureAwait(false);
            try { if (cancel.IsValueCreated) await cancel.Value.ConfigureAwait(false); }
            catch { fail(CommunicationSessionFailure.ReadCancellationCallbackFailed, null); }
            finally { await timeoutRegistration.DisposeAsync().ConfigureAwait(false); }
        }

        if (interrupted() is { } reason)
        {
            if (reason == CommunicationQueryStatus.TimedOut) Expire();
            return new(reason);
        }
        if (response?.Request != request)
        {
            fail(CommunicationSessionFailure.ReadEvidenceInvalid, null);
            return new(CommunicationQueryStatus.Failed);
        }
        return new(CommunicationQueryStatus.Completed, response.Payload);
    }
}
