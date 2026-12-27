// ============================================================================
// 文件名称 / File Name   : PollingReadCall.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 从轮询循环拆出单次读取状态 / Extracted per-read state from the polling loop
// 功能说明 / Description : 将读取时限、驱动取消和回调退出限定在一次轮询内。
//                          Keep the deadline, driver cancellation and callback drain local to one read.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 只允许定时回调或读取完成方中的一方报告超时。
//                          Report timeout once, from either the timer or the completing read.
// 关键约束 / Constraints : 不在锁内通知宿主。读任务及其取消回调结束前不能归还读取额度。
//                          Notify the owner outside the lock. Retain the permit until the read and cancellation callbacks exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 每次轮询独立持有回调状态，延迟执行的旧计时器不能取消下一次读取。
/// <para>Each poll owns its callback state so a delayed timer cannot cancel a later read.</para>
/// </summary>
internal sealed class PollingReadCall(CommunicationPollingLoop owner)
{
    private readonly object _gate = new();
    private readonly CancellationTokenSource _cancellation = new();
    private Task? _cancel;
    private TaskCompletionSource? _notification;
    private bool _finished, _closed, _callbackFailed;

    internal CancellationToken Token => _cancellation.Token;

    internal void Cancel()
    {
        lock (_gate)
        {
            if (!_closed) _cancel ??= CancelAsync();
        }
    }

    private async Task CancelAsync()
    {
        try { await _cancellation.CancelAsync().ConfigureAwait(false); }
        catch { _callbackFailed = true; }
    }

    internal ITimer Arm(TimeProvider clock, TimeSpan timeout) =>
        clock.CreateTimer(static state => ((PollingReadCall)state!).OnDeadline(), this, timeout, Timeout.InfiniteTimeSpan)
        ?? throw new InvalidOperationException("The clock returned no read deadline timer.");

    // [AI-Note] 时钟允许在创建计时器时触发回调，甚至在宿主收到停机请求前就已超时。
    // [AI-Note] The clock can fire during setup before the owner has received the stop request.
    internal bool DeadlineFired { get { lock (_gate) return _notification != null; } }

    private void OnDeadline()
    {
        // [AI-Note] 自定义时钟可能已复制回调，释放计时器后仍会执行。只为抢先到期的回调创建退出信号。
        // [AI-Note] Custom clocks can dispatch a captured callback after disposal. Allocate a drain signal only if it wins.
        TaskCompletionSource notification;
        lock (_gate)
        {
            if (_finished || _notification != null) return;
            notification = _notification = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        try
        {
            owner.OnReadTimeout();
            notification.TrySetResult();
        }
        catch (Exception error) { notification.TrySetException(error); }
    }

    internal bool Finish(bool expired)
    {
        lock (_gate)
        {
            if (_finished) return false;
            _finished = true;
            return expired && _notification == null;
        }
    }

    internal async Task<bool> CloseAsync()
    {
        // [AI-Note] 先等待超时通知，因为通知宿主本身可能触发驱动取消。关闭后不再接受取消请求。
        // [AI-Note] Timeout reporting can itself request driver cancellation. Join it before sealing cancellation.
        Task? reporting;
        lock (_gate) { _finished = true; reporting = _notification?.Task; }
        try
        {
            if (reporting != null) await reporting.ConfigureAwait(false);
        }
        finally
        {
            Task? cancellation;
            lock (_gate) { _closed = true; cancellation = _cancel; }
            if (cancellation != null) await cancellation.ConfigureAwait(false);
            _cancellation.Dispose();
        }
        return _callbackFailed;
    }
}
