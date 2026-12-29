// ============================================================================
// 文件名称 / File Name   : CommunicationSnapshotDispatcher.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Presentation
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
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

namespace WinUI.DFUI.Communication.Presentation;

internal sealed class CommunicationSnapshotDispatcher(IDfuiDispatcher dispatcher, TimeProvider? timeProvider = null)
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMilliseconds(100);
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;
    private Action? _render;
    private long? _lastRefresh;
    private long _generation;
    private int _pending;

    internal void Attach(Action render)
    {
        ArgumentNullException.ThrowIfNull(render);
        _generation++;
        _render = render;
    }

    internal void Detach()
    {
        _generation++;
        _render = null;
    }

    internal Task RequestAsync()
    {
        // [AI-Note] 同线程调度可能立即重入，因此在调用调度器前占位，直到回调退出才释放。
        // [AI-Note] Inline dispatch can reenter. Reserve the slot before dispatch and hold it through rendering.
        if (_render is null || !dispatcher.IsAttached ||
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
            await dispatcher.EnqueueAsync(() =>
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
