// ============================================================================
// 文件名称 / File Name   : GalleryRecordingDispatcher.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
// 功能说明 / Description : 手动推进调度时间，控制排队和执行之间的延迟。
//                          Advance time manually to control the delay before dispatch.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 记录窗口队列请求并模拟关闭和同步执行。
//                          Record dispatch requests and simulate shutdown or inline execution.
// 关键约束 / Constraints : 使用独立测试时钟，无需真实窗口或休眠。
//                          Use an isolated clock without a window or real-time delays.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

internal sealed class GalleryRecordingDispatcher : TimeProvider, IDfuiDispatcher
{
    private long _milliseconds;
    private readonly Queue<(Action Callback, TaskCompletionSource Completion)> _queue = new();
    internal int Requests { get; private set; }
    internal bool Inline { get; set; }
    internal bool Reject { get; set; }

    /// <inheritdoc />
    public override long TimestampFrequency => 1000;

    /// <inheritdoc />
    public override long GetTimestamp() => _milliseconds;

    internal void Advance(int milliseconds) => _milliseconds += milliseconds;

    /// <inheritdoc />
    public bool IsAttached { get; set; } = true;

    /// <inheritdoc />
    public bool HasThreadAccess => Inline;

    /// <inheritdoc />
    public void Attach(DispatcherQueue dispatcherQueue) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        Requests++;
        if (Reject) return Task.FromCanceled(new CancellationToken(true));
        if (Inline)
        {
            action();
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _queue.Enqueue((action, completion));
        return completion.Task;
    }

    internal void RunNext()
    {
        var (callback, completion) = _queue.Dequeue();
        try { callback(); }
        finally { completion.SetResult(); }
    }

    /// <inheritdoc />
    public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) =>
        throw new NotSupportedException();

    /// <inheritdoc />
    public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal) =>
        throw new NotSupportedException();
}
