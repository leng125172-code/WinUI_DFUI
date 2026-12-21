// ============================================================================
// 文件名称 / File Name   : DfuiDispatcher.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDispatcher.cs 拆分 / Extracted from IDfuiDispatcher.cs
// 功能说明 / Description : 为 IDfuiDispatcher 提供 Attach, EnqueueAsync, action 操作，调用范围由 DfuiDispatcher 限定。
//                          Provides Attach, EnqueueAsync, action operations for IDfuiDispatcher through DfuiDispatcher.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 Dispatcher 的数据边界。
//                          Coordinates data exchanged with Dispatcher in Hosting.
// 关键约束 / Constraints : 窗口销毁后不再更新界面。
//                          Do not update a closed window.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiDispatcher : IDfuiDispatcher
{
    private DispatcherQueue? _dispatcherQueue;

    /// <summary>
    /// 当前是否已建立绑定，用于避免重复挂接。
    /// <para>Whether an attachment exists, used to prevent duplicate registration.</para>
    /// </summary>
    public bool IsAttached => Volatile.Read(ref _dispatcherQueue) is not null;

    /// <summary>
    /// 判断能否直接更新所属线程的对象，否则应交给调度器。
    /// <para>Checks whether work can run inline or must return to the owning dispatcher.</para>
    /// </summary>
    public bool HasThreadAccess => Volatile.Read(ref _dispatcherQueue)?.HasThreadAccess == true;

    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="dispatcherQueue">传给 Write 的 DispatcherQueue 输入。不可为空。 / DispatcherQueue input to Write. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void Attach(DispatcherQueue dispatcherQueue)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        Volatile.Write(ref _dispatcherQueue, dispatcherQueue);
    }

    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
    /// </summary>
    /// <param name="action">本次调用使用的 action 委托，由调用方提供。不可为空。 / Caller-provided delegate for action. Required.</param>
    /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);
        var queue = GetQueueOrThrow();
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (queue.HasThreadAccess)
        {
            action();
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(priority, () =>
            {
                try
                {
                    action();
                    tcs.TrySetResult();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }))
        {
            tcs.TrySetCanceled();
        }
        return tcs.Task;
    }

    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
    /// </summary>
    /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
    /// <param name="function">本次调用使用的 function 委托，由调用方提供。不可为空。 / Caller-provided delegate for function. Required.</param>
    /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
    /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(function);
        var queue = GetQueueOrThrow();
        if (queue.HasThreadAccess)
            return Task.FromResult(function());

        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(priority, () =>
            {
                try
                {
                    tcs.TrySetResult(function());
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }))
        {
            tcs.TrySetCanceled();
        }
        return tcs.Task;
    }

    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
    /// </summary>
    /// <param name="action">本次调用使用的 action 委托，由调用方提供。不可为空。 / Caller-provided delegate for action. Required.</param>
    /// <param name="priority">决定回调在调度队列中的相对顺序，不保证执行时刻。省略时为 <c>DispatcherQueuePriority.Normal</c>。 / Relative queue priority without a guaranteed execution time. Defaults to <c>DispatcherQueuePriority.Normal</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);
        var queue = GetQueueOrThrow();
        if (queue.HasThreadAccess)
            return action();

        var tcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(priority, async () =>
            {
                try
                {
                    await action().ConfigureAwait(true);
                    tcs.TrySetResult();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            }))
        {
            tcs.TrySetCanceled();
        }
        return tcs.Task;
    }

    private DispatcherQueue GetQueueOrThrow() =>
        Volatile.Read(ref _dispatcherQueue)
        ?? throw new InvalidOperationException("WinUI DispatcherQueue has not been attached to IDfuiDispatcher.");
}
