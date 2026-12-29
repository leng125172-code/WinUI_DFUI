// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationSnapshotDispatcher.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
//                          2026-12-29 Codex 在桥接包中提供两应用共用的快照调度 / Share snapshot dispatch between both applications through the bridge
// 功能说明 / Description : 合并通讯页面的刷新请求，避免在窗口队列积压快照。
//                          Coalesce page refresh requests without queuing stale snapshots.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 在回调执行时读取最新数据，并按实际刷新时间限制频率。
//                          Read current data on dispatch and rate-limit actual refreshes.
// 关键约束 / Constraints : 挂接、卸载和申请在所属 UI 线程执行。排队回调不能持有已卸载的页面。
//                          Attach, detach and request on the owning UI thread. Queued work must release detached pages.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 按页面合并请求，渲染时读取最新快照。每页最多排队一次，两次渲染至少相隔 100 毫秒。
/// <para>Coalesces requests per page. Read current data when rendering, with one pending callback and at least 100 ms between renders.</para>
/// </summary>
/// <remarks>
/// 挂接、请求和卸载都由同一窗口的 UI 线程调用，采集任务不持有页面。
/// <para>Call attach, request and detach on the same window's UI thread. Acquisition workers retain no page.</para>
/// </remarks>
public sealed class DfuiCommunicationSnapshotDispatcher
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMilliseconds(100);
    private readonly IDfuiDispatcher _dispatcher;
    private readonly TimeProvider _clock;
    private Action? _render;
    private long? _lastRefresh;
    private long _generation;
    private int _pending;

    /// <summary>
    /// 绑定窗口的调度器与单调计时来源。
    /// <para>Use the window dispatcher and a monotonic time source.</para>
    /// </summary>
    /// <param name="dispatcher">窗口所属的调度器。 / Dispatcher for the owning window.</param>
    /// <param name="timeProvider">默认使用系统时钟。 / Uses the system clock by default.</param>
    /// <exception cref="ArgumentNullException">未提供调度器。 / The dispatcher is null.</exception>
    public DfuiCommunicationSnapshotDispatcher(IDfuiDispatcher dispatcher, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
        _clock = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// 挂接当前页面，旧页面发出的请求失效。
    /// <para>Bind the current page and invalidate requests from its predecessor.</para>
    /// </summary>
    /// <param name="render">在 UI 线程读取并显示最新数据。 / Read and render the current values on the UI thread.</param>
    /// <exception cref="ArgumentNullException">未提供渲染回调。 / The render callback is null.</exception>
    public void Attach(Action render)
    {
        ArgumentNullException.ThrowIfNull(render);
        _generation++;
        _render = render;
    }

    /// <summary>
    /// 清除页面引用并阻止排队回调更新旧页面。
    /// <para>Release the page reference and invalidate outstanding refresh requests.</para>
    /// </summary>
    public void Detach()
    {
        _generation++;
        _render = null;
    }

    /// <summary>
    /// 按窗口节拍申请一次刷新。窗口关闭或达到频率上限时不补发。
    /// <para>Request one refresh without replaying requests missed during closure or throttling.</para>
    /// </summary>
    /// <returns>调度尝试结束时完成。合并、取消或渲染失败时不保证画面已经更新。 / Completes after dispatch is attempted. Coalescing, cancellation or rendering failure may leave the view unchanged.</returns>
    public Task RequestAsync()
    {
        // [AI-Note] 同线程调度可能立即重入，因此在调用调度器前占位，直到回调退出才释放。
        // [AI-Note] Inline dispatch can reenter. Reserve the slot before dispatch and hold it through rendering.
        if (_render is null || !_dispatcher.IsAttached ||
            (_lastRefresh is long last && _clock.GetElapsedTime(last) < MinimumInterval) ||
            Interlocked.CompareExchange(ref _pending, 1, 0) != 0)
            return Task.CompletedTask;
        return DispatchAsync(_generation);
    }

    private async Task DispatchAsync(long generation)
    {
        try
        {
            // [AI-Note] 只捕获代次，不能把页面委托复制到排队闭包；卸载时立即断开引用。
            // [AI-Note] Capture the generation, never the page delegate. Detach can release the page immediately.
            await _dispatcher.EnqueueAsync(() =>
            {
                if (_generation != generation || _render is null) return;
                _lastRefresh = _clock.GetTimestamp();
                _render();
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // 关闭中的窗口会拒绝入队，下一次刷新由页面定时器决定。
            // A closing window can reject dispatch. Only a later page tick may retry.
        }
        catch (Exception error)
        {
            Trace.TraceError("Communication snapshot refresh failed ({0}).", error.GetType().Name);
        }
        finally
        {
            Volatile.Write(ref _pending, 0);
        }
    }
}
