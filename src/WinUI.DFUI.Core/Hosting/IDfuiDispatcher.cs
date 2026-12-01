using Microsoft.UI.Dispatching;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// Thread-safe bridge from <see cref="Microsoft.Extensions.Hosting.IHost"/> background services to the WinUI UI thread.
/// </summary>
public interface IDfuiDispatcher
{
    bool IsAttached { get; }
    bool HasThreadAccess { get; }
    void Attach(DispatcherQueue dispatcherQueue);
    Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal);
    Task<T> EnqueueAsync<T>(Func<T> function, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal);
    Task EnqueueAsync(Func<Task> action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal);
}

internal sealed class DfuiDispatcher : IDfuiDispatcher
{
    private DispatcherQueue? _dispatcherQueue;

    public bool IsAttached => Volatile.Read(ref _dispatcherQueue) is not null;

    public bool HasThreadAccess => Volatile.Read(ref _dispatcherQueue)?.HasThreadAccess == true;

    public void Attach(DispatcherQueue dispatcherQueue)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        Volatile.Write(ref _dispatcherQueue, dispatcherQueue);
    }

    public Task EnqueueAsync(Action action, DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);
        var queue = GetQueueOrThrow();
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
