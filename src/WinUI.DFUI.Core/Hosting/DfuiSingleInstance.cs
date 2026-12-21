// ============================================================================
// 文件名称 / File Name   : DfuiSingleInstance.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SingleInstance 中的应用实例激活。
//                          Handles application activation in SingleInstance.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 SingleInstance 的数据边界。
//                          Coordinates data exchanged with SingleInstance in Hosting.
// 关键约束 / Constraints : 转交激活请求前核对目标实例的生命周期。
//                          Check the target lifetime before redirecting activation.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiSingleInstance(string key, ILogger logger, Action<AppActivationArguments> onActivated) : IDisposable
{
    private readonly object _gate = new();
    private readonly Queue<AppActivationArguments> _pending = new();
    private AppInstance? _current;
    private Window? _window;
    private DispatcherQueue? _dispatcher;
    private bool _disposed;

    /// <summary>
    /// 用于在 DfuiSingleInstance 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within DfuiSingleInstance independently of display text.</para>
    /// </summary>
    public string Key => key;

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 在 DfuiSingleInstance 中执行 Claim，等待 RedirectActivationToAsync 返回后再继续后续处理。
    /// <para>Coordinates claim in DfuiSingleInstance, awaiting RedirectActivationToAsync before continuing.</para>
    /// </summary>
    /// <returns>异步完成后提供 ClaimAsync 的处理结果。 / Await for the result of claim.</returns>
    public async Task<bool> ClaimAsync()
    {
        var current = AppInstance.GetCurrent();
        // Subscribe before registering the key so an early redirect can wait for the first window.
        current.Activated += OnActivated;
        var retain = false;
        try
        {
            var owner = AppInstance.FindOrRegisterForKey(key);
            if (!owner.IsCurrent)
            {
                var arguments = current.GetActivatedEventArgs();
                _ = AllowSetForegroundWindow(owner.ProcessId);
                try
                {
                    await owner.RedirectActivationToAsync(arguments).AsTask()
                        .WaitAsync(TimeSpan.FromSeconds(8)).ConfigureAwait(false);
                    return false;
                }
                catch (Exception error)
                {
                    owner = AppInstance.FindOrRegisterForKey(key);
                    if (!owner.IsCurrent)
                    {
                        logger.LogError(error, "Could not redirect activation to the existing {AppId} instance", key);
                        throw;
                    }
                    logger.LogInformation("Previous {AppId} instance exited during activation; acquired the key", key);
                }
            }

            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                _current = current;
                retain = true;
            }
            return true;
        }
        finally
        {
            if (!retain)
                current.Activated -= OnActivated;
        }
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    public void Attach(Window window)
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _window = window;
            _dispatcher = window.DispatcherQueue;
        }
        DrainPending();
    }

    private void OnActivated(object? sender, AppActivationArguments arguments)
    {
        DispatcherQueue? dispatcher;
        lock (_gate)
        {
            if (_disposed)
                return;
            _pending.Enqueue(arguments);
            dispatcher = _dispatcher;
        }

        if (dispatcher is not null && !dispatcher.TryEnqueue(DrainPending))
            logger.LogWarning("The window dispatcher stopped before a redirected activation could be delivered");
    }

    private void DrainPending()
    {
        AppActivationArguments[] batch;
        Window? window;
        lock (_gate)
        {
            window = _window;
            if (_disposed || window is null || _pending.Count == 0)
                return;
            batch = [.. _pending];
            _pending.Clear();
        }

        if (window.AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
            presenter.Restore();
        window.Activate();
        _ = SetForegroundWindow(WinRT.Interop.WindowNative.GetWindowHandle(window));

        foreach (var arguments in batch)
            onActivated(arguments);
    }

    // [AI-Note] 共享状态的读写需遵循这里的锁范围，避免观察到部分更新。
    // [AI-Note] Keep shared state changes within this lock boundary to avoid partial observations.
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        AppInstance? current;
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            current = _current;
            _current = null;
            _window = null;
            _dispatcher = null;
            _pending.Clear();
        }

        if (current is not null)
        {
            current.Activated -= OnActivated;
            current.UnregisterKey();
        }
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AllowSetForegroundWindow(uint processId);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint window);
}
