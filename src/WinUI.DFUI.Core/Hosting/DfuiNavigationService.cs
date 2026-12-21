// ============================================================================
// 文件名称 / File Name   : DfuiNavigationService.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNavigationService.cs 拆分 / Extracted from IDfuiNavigationService.cs
// 功能说明 / Description : 为 IDfuiNavigationService 提供 InvalidOperationException, OnFrameNavigating, NavigateAsync 操作，调用范围由 DfuiNavigationService 限定。
//                          Provides InvalidOperationException, OnFrameNavigating, NavigateAsync operations for IDfuiNavigationService through DfuiNavigationService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 NavigationService 的数据边界。
//                          Coordinates data exchanged with NavigationService in Hosting.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiNavigationService : IDfuiNavigationService
{
    private const int MaxBackStackDepth = 32;
    private readonly Frame _frame;
    private readonly IDfuiPageFactory _pages;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private Entry? _current;
    private bool _changing;
    private bool _disposeRequested;
    private bool _disposed;

    /// <summary>
    /// 为 DfuiNavigationService 绑定本次使用的依赖与初始条件（frame, pages）。
    /// <para>Initializes DfuiNavigationService with the supplied frame, pages context.</para>
    /// </summary>
    /// <param name="frame">传给 DfuiNavigationService 的 Frame 输入。 / Frame input to DfuiNavigationService.</param>
    /// <param name="pages">传给 DfuiNavigationService 的 IDfuiPageFactory 输入。 / IDfuiPageFactory input to DfuiNavigationService.</param>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>frame.Content is not null || frame.BackStack.Count != 0 || frame.ForwardStack.Count != 0</c>。 / Rejected when a guard holds, including <c>frame.Content is not null || frame.BackStack.Count != 0 || frame.ForwardStack.Count != 0</c>.</exception>
    public DfuiNavigationService(Frame frame, IDfuiPageFactory pages)
    {
        if (frame.Content is not null || frame.BackStack.Count != 0 || frame.ForwardStack.Count != 0)
            throw new InvalidOperationException("A DFUI navigation service requires an empty Frame.");
        _frame = frame;
        _pages = pages;
        _frame.Navigating += OnFrameNavigating;
    }

    /// <summary>
    /// 供 DfuiNavigationService 处理页面导航与选中状态时使用的 Current，按 DfuiNavigationContext? 契约传递。
    /// <para>Carries current as DfuiNavigationContext? for page navigation and selection in DfuiNavigationService.</para>
    /// </summary>
    public DfuiNavigationContext? Current { get; private set; }
    /// <summary>
    /// 由当前实例的 <c>_current?.View</c> 计算，读取时以 DfuiNavigationService 的状态为准。
    /// <para>Derived from <c>_current?.View</c> in the current DfuiNavigationService context.</para>
    /// </summary>
    public FrameworkElement? CurrentView => _current?.View;
    /// <summary>
    /// 供 DfuiNavigationService 在处理 Can Go Back 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can go back in DfuiNavigationService. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanGoBack => !_disposed && _frame.CanGoBack;
    /// <summary>
    /// 在 DfuiNavigationService 的 Navigated 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiNavigationService subscribers of Navigated. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<DfuiNavigationContext>? Navigated;

    private void OnFrameNavigating(object sender, NavigatingCancelEventArgs args)
    {
        if (!_changing)
            args.Cancel = true;
    }

    /// <summary>
    /// 在 DfuiNavigationService 中调度 Navigate，调用方需要观察异步结果及异常。
    /// <para>Coordinates navigate in DfuiNavigationService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 Navigate 的 string 输入。不可为空。 / string input to Navigate. Required.</param>
    /// <param name="parameter">传给 Navigate 的 object? 输入。省略时为 <c>null</c>。 / object? input to Navigate. Defaults to <c>null</c>.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <returns>异步完成后提供 NavigateAsync 的处理结果。 / Await for the result of navigate.</returns>
    public Task<bool> NavigateAsync(string key, object? parameter = null, DfuiNavigationOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (_frame.DispatcherQueue.HasThreadAccess)
            return Task.FromResult(Navigate(key, parameter, options));

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_frame.DispatcherQueue.TryEnqueue(() =>
        {
            try { completion.SetResult(Navigate(key, parameter, options)); }
            catch (Exception error) { completion.SetException(error); }
        }))
        {
            completion.SetCanceled();
        }
        return completion.Task;
    }

    private bool Navigate(string key, object? parameter, DfuiNavigationOptions? options)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_changing)
            throw new InvalidOperationException("A navigation callback cannot start another transition synchronously.");

        string selectionKey = options?.SelectionKey ?? key;
        if (options?.ResetHistory != true && Current is { } current &&
            string.Equals(current.Key, key, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(current.SelectionKey, selectionKey, StringComparison.OrdinalIgnoreCase) &&
            Equals(current.Parameter, parameter))
        {
            return true;
        }

        _changing = true;
        try
        {
            var next = new Entry(Guid.NewGuid().ToString("N"), key, parameter, selectionKey, _pages.CreatePage(key));
            if (next.View.Parent is not null && !ReferenceEquals(next.View, _current?.View))
                throw new InvalidOperationException("A registered singleton view is already displayed. Use transient views for multiple Frames.");

            var previousHost = _frame.Content as DfuiFramePage;
            // Frame.Navigate can return true when Navigating canceled the request.
            if (!_frame.Navigate(typeof(DfuiFramePage), next.Token, new SuppressNavigationTransitionInfo()) ||
                ReferenceEquals(previousHost, _frame.Content))
            {
                return false;
            }

            if (options?.ResetHistory == true)
                _frame.BackStack.Clear();
            else if (_frame.BackStack.Count > MaxBackStackDepth)
                _frame.BackStack.RemoveAt(0);
            _entries.Add(next.Token, next);
            Commit(next, previousHost, NavigationMode.New);
            return true;
        }
        finally { EndTransition(); }
    }

    /// <summary>
    /// DfuiNavigationService 处理 Go Back 时使用 ThrowIf，结果受本次调用上下文约束。
    /// <para>Uses ThrowIf in the DfuiNavigationService path for go back.</para>
    /// </summary>
    /// <returns>满足 GoBack 判定条件时为真。 / True when the go back condition holds.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!_frame.DispatcherQueue.HasThreadAccess</c>。 / Rejected when a guard holds, including <c>!_frame.DispatcherQueue.HasThreadAccess</c>.</exception>
    public bool GoBack()
    {
        if (!_frame.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("GoBack must run on the Frame's UI thread.");
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_changing || !_frame.CanGoBack)
            return false;

        var next = _entries[(string)_frame.BackStack[^1].Parameter];
        _changing = true;
        try
        {
            var previousHost = (DfuiFramePage)_frame.Content;
            _frame.GoBack(new SuppressNavigationTransitionInfo());
            if (ReferenceEquals(previousHost, _frame.Content))
                return false;
            // The service exposes a back stack. Replaced detail views need no forward retention.
            _frame.ForwardStack.Clear();
            Commit(next, previousHost, NavigationMode.Back);
            return true;
        }
        finally { EndTransition(); }
    }

    private void EndTransition()
    {
        _changing = false;
        if (_disposeRequested)
            Dispose();
    }

    private void Commit(Entry next, DfuiFramePage? previousHost, NavigationMode mode)
    {
        var previous = _current;
        var previousContext = Current is { } previousRoute ? previousRoute with { Mode = mode } : null;
        var context = new DfuiNavigationContext(next.Key, next.Parameter, next.SelectionKey, mode, this);
        if (previousHost is not null)
            previousHost.Content = null;

        ((DfuiFramePage)_frame.Content).Content = next.View;
        _current = next;
        Current = context;
        var retained = _frame.BackStack.Select(entry => (string)entry.Parameter).ToHashSet(StringComparer.Ordinal);
        foreach (string token in _entries.Keys.Where(token => token != next.Token && !retained.Contains(token)).ToArray())
            _entries.Remove(token);

        try
        {
            try { Deactivate(previous, previousContext); }
            finally
            {
                try { next.Model?.Activate(context); }
                finally { (next.View as IDfuiNavigationAware)?.OnNavigatedTo(context); }
            }
        }
        finally { Navigated?.Invoke(this, context); }
    }

    private static void Deactivate(Entry? entry, DfuiNavigationContext? context)
    {
        if (entry is null || context is null)
            return;
        try { (entry.View as IDfuiNavigationAware)?.OnNavigatedFrom(context); }
        finally { entry.Model?.Deactivate(context); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!_frame.DispatcherQueue.HasThreadAccess</c>。 / Rejected when a guard holds, including <c>!_frame.DispatcherQueue.HasThreadAccess</c>.</exception>
    public void Dispose()
    {
        if (!_frame.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("Close the navigation service on the Frame's UI thread.");
        if (_disposed)
            return;
        if (_changing)
        {
            // Balance the current page and ViewModel callbacks before tearing down the new route.
            _disposeRequested = true;
            return;
        }

        _disposeRequested = false;
        _disposed = true;
        _frame.Navigating -= OnFrameNavigating;
        if (_frame.Content is DfuiFramePage host)
            host.Content = null;
        // The window owns the Frame. Its journal contains only tokens, and can be locked after cancellation.
        var previous = _current;
        var context = Current;
        _current = null;
        Current = null;
        _entries.Clear();
        Navigated = null;
        Deactivate(previous, context);
    }

    private sealed record Entry(string Token, string Key, object? Parameter, string SelectionKey, FrameworkElement View)
    {
        /// <summary>
        /// 供 Entry 处理页面导航与选中状态时使用的 Model，按 IDfuiViewModel? 契约传递。
        /// <para>Carries model as IDfuiViewModel? for page navigation and selection in Entry.</para>
        /// </summary>
        public IDfuiViewModel? Model { get; } = View.DataContext as IDfuiViewModel;
    }
}
