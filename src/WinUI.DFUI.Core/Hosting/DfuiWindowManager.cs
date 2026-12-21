// ============================================================================
// 文件名称 / File Name   : DfuiWindowManager.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiWindowManager.cs 拆分 / Extracted from IDfuiWindowManager.cs
// 功能说明 / Description : 为 IDfuiWindowManager 提供 VerifyUiThread, OpenSecondary, VerifySecondaryAllowed 操作，调用范围由 DfuiWindowManager 限定。
//                          Provides VerifyUiThread, OpenSecondary, VerifySecondaryAllowed operations for IDfuiWindowManager through DfuiWindowManager.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowManager 的数据边界。
//                          Coordinates data exchanged with WindowManager in Hosting.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiWindowManager(
    IServiceProvider services,
    IDfuiThemeService theme,
    IDfuiAuthService auth,
    IEnumerable<IDfuiWindowContribution> contributions,
    DfuiWindowPlacementStore placements,
    IOptions<DfuiWindowPlacementOptions> placementOptions,
    ILogger<DfuiWindowManager> logger) : IDfuiWindowManager
{
    private readonly Dictionary<Window, Attachment> _windows = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, Window> _keys = new(StringComparer.Ordinal);
    private readonly IDfuiWindowContribution[] _contributions = contributions.ToArray();
    private readonly IDfuiSessionActivity? _activity = auth as IDfuiSessionActivity;
    private bool _closing;

    /// <summary>
    /// 供 DfuiWindowManager 处理窗口作用域与生命周期时使用的 PrimaryWindow，按 Window? 契约传递。
    /// <para>Carries primary window as Window? for window scope and lifetime in DfuiWindowManager.</para>
    /// </summary>
    public Window? PrimaryWindow { get; private set; }
    /// <summary>
    /// 供 DfuiWindowManager 处理窗口作用域与生命周期时使用的 Windows，按 IReadOnlyList&lt;Window&gt; 契约传递。
    /// <para>Carries windows as IReadOnlyList&lt;Window&gt; for window scope and lifetime in DfuiWindowManager.</para>
    /// </summary>
    public IReadOnlyList<Window> Windows
    {
        get
        {
            VerifyUiThread();
            return [.. _windows.Keys];
        }
    }

    /// <summary>
    /// DfuiWindowManager 处理 Open Secondary 时使用 VerifySecondaryAllowed，结果受本次调用上下文约束。
    /// <para>Uses VerifySecondaryAllowed in the DfuiWindowManager path for open secondary.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 OpenSecondary 所用的 TWindow 类型。 / Type used for the TWindow contract in OpenSecondary.</typeparam>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of open secondary.</returns>
    public TWindow OpenSecondary<TWindow>() where TWindow : Window
    {
        VerifySecondaryAllowed();
        var window = services.GetRequiredService<TWindow>();
        OpenSecondary(window);
        return window;
    }

    /// <summary>
    /// DfuiWindowManager 处理 Open Secondary 时使用 VerifySecondaryAllowed，结果受本次调用上下文约束。
    /// <para>Uses VerifySecondaryAllowed in the DfuiWindowManager path for open secondary.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。不可为空。 / Window owning the current UI context. Required.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void OpenSecondary(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        VerifySecondaryAllowed();
        if (!ReferenceEquals(window, PrimaryWindow))
            Track(window);
        PrepareActivation(window);
        window.Activate();
    }

    /// <summary>
    /// DfuiWindowManager 处理 Open Secondary 时使用 ValidateKey，结果受本次调用上下文约束。
    /// <para>Uses ValidateKey in the DfuiWindowManager path for open secondary.</para>
    /// </summary>
    /// <typeparam name="TWindow">约束 OpenSecondary 所用的 TWindow 类型。 / Type used for the TWindow contract in OpenSecondary.</typeparam>
    /// <param name="key">传给 OpenSecondary 的 string 输入。 / string input to OpenSecondary.</param>
    /// <returns>供调用方继续处理的 TWindow 结果。 / TWindow result for the caller of open secondary.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>existing is not TWindow typed</c>。 / Rejected when a guard holds, including <c>existing is not TWindow typed</c>.</exception>
    public TWindow OpenSecondary<TWindow>(string key) where TWindow : Window
    {
        DfuiWindowPlacementOptions.ValidateKey(key);
        VerifySecondaryAllowed();
        VerifyPlacementKeyAllowed(key);
        if (_keys.TryGetValue(key, out var existing))
        {
            if (existing is not TWindow typed)
                throw new InvalidOperationException("The window key already belongs to a different window type.");
            PrepareActivation(typed);
            typed.Activate();
            return typed;
        }
        var window = services.GetRequiredService<TWindow>();
        OpenSecondary(window, key);
        return window;
    }

    /// <summary>
    /// DfuiWindowManager 处理 Open Secondary 时使用 ValidateKey，结果受本次调用上下文约束。
    /// <para>Uses ValidateKey in the DfuiWindowManager path for open secondary.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。不可为空。 / Window owning the current UI context. Required.</param>
    /// <param name="key">传给 Track 的 string 输入。 / string input to Track.</param>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>ReferenceEquals(window, PrimaryWindow)</c>。 / Rejected when a guard holds, including <c>ReferenceEquals(window, PrimaryWindow)</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public void OpenSecondary(Window window, string key)
    {
        ArgumentNullException.ThrowIfNull(window);
        DfuiWindowPlacementOptions.ValidateKey(key);
        VerifySecondaryAllowed();
        if (ReferenceEquals(window, PrimaryWindow))
            throw new InvalidOperationException("The primary window cannot be opened as a keyed secondary window.");
        VerifyPlacementKeyAllowed(key);
        Track(window, key);
        PrepareActivation(window);
        window.Activate();
    }

    internal void PrepareActivation(Window window)
    {
        if (_windows.TryGetValue(window, out var attachment))
            attachment.Placement?.PrepareActivation();
    }

    /// <summary>
    /// 在 DfuiWindowManager 中调度 Load Placements，调用方需要观察异步结果及异常。
    /// <para>Coordinates load placements in DfuiWindowManager. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task LoadPlacementsAsync(CancellationToken cancellationToken = default) => placements.LoadAsync(cancellationToken);

    /// <summary>
    /// 在 DfuiWindowManager 中调度 Save Placements，调用方需要观察异步结果及异常。
    /// <para>Coordinates save placements in DfuiWindowManager. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task SavePlacementsAsync(CancellationToken cancellationToken = default)
    {
        VerifyUiThread();
        foreach (var attachment in _windows.Values)
            attachment.Placement?.Capture();
        return placements.FlushAsync(cancellationToken);
    }

    internal Task SavePlacementsBeforeShutdownAsync(TimeSpan timeout)
    {
        VerifyUiThread();
        foreach (var attachment in _windows.Values)
        {
            attachment.Placement?.Capture();
            attachment.Placement?.Dispose();
        }
        return placements.StopAsync(timeout);
    }

    /// <summary>
    /// DfuiWindowManager 处理 Attach Primary 时使用 Track，结果受本次调用上下文约束。
    /// <para>Uses Track in the DfuiWindowManager path for attach primary.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_closing || PrimaryWindow is not null</c>。 / Rejected when a guard holds, including <c>_closing || PrimaryWindow is not null</c>.</exception>
    public void AttachPrimary(Window window)
    {
        if (_closing || PrimaryWindow is not null)
            throw new InvalidOperationException("A DFUI host can have only one primary window.");
        Track(window, placementOptions.Value.PrimaryWindowKey);
        PrimaryWindow = window;
    }

    private void Track(Window window, string? key = null)
    {
        if (_windows.TryGetValue(window, out var tracked))
        {
            if (key is not null && tracked.Key != key)
                throw new InvalidOperationException("An attached window cannot change its placement key.");
            return;
        }
        if (key is not null && _keys.ContainsKey(key))
            throw new InvalidOperationException("The window key is already attached.");
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (!window.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("DFUI windows must be opened on the host's UI thread.");

        var root = window.Content as FrameworkElement;
        var attachment = new Attachment(root, _activity);
        attachment.Key = key;
        theme.AttachWindow(window, root);
        try
        {
            if (root is not null)
            {
                foreach (var contribution in _contributions)
                {
                    contribution.Attach(window, root);
                    attachment.Applied.Add(contribution);
                }
                attachment.AttachInput();
            }
            // Legacy synchronous launch never waits for IO and must not replace an
            // unobserved saved layout with a constructor's default rectangle.
            if (key is not null && placements.Enabled && placements.IsLoaded)
                attachment.Placement = new DfuiWindowPlacementAttachment(window, placements.Get(key), value =>
                {
                    try { placements.Queue(key, value); }
                    catch (ObjectDisposedException error) { logger.LogWarning(error, "DFUI placement capture arrived after host disposal"); }
                });
            window.Closed += OnWindowClosed;
            _windows.Add(window, attachment);
            if (key is not null)
                _keys.Add(key, window);
        }
        catch
        {
            Detach(window, attachment);
            throw;
        }
    }

    /// <summary>
    /// DfuiWindowManager 处理 Close Secondary Windows 时使用 VerifyUiThread，结果受本次调用上下文约束。
    /// <para>Uses VerifyUiThread in the DfuiWindowManager path for close secondary windows.</para>
    /// </summary>
    public void CloseSecondaryWindows()
    {
        VerifyUiThread();
        _closing = true;
        foreach (var window in _windows.Keys.Where(window => !ReferenceEquals(window, PrimaryWindow)).ToArray())
        {
            try
            {
                _windows[window].Placement?.Capture();
                window.Close();
            }
            catch (Exception error) { logger.LogWarning(error, "Could not close a DFUI secondary window"); }
        }
    }

    /// <summary>
    /// DfuiWindowManager 处理 Detach Input 时使用 TryGetValue，结果受本次调用上下文约束。
    /// <para>Uses TryGetValue in the DfuiWindowManager path for detach input.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    public void DetachInput(Window window)
    {
        if (_windows.TryGetValue(window, out var attachment))
            attachment.DetachInput();
    }

    /// <summary>
    /// DfuiWindowManager 处理 Detach Windows 时使用 VerifyUiThread，结果受本次调用上下文约束。
    /// <para>Uses VerifyUiThread in the DfuiWindowManager path for detach windows.</para>
    /// </summary>
    public void DetachWindows()
    {
        VerifyUiThread();
        _closing = true;
        foreach (var window in _windows.Keys.ToArray())
        {
            try { Untrack(window); }
            catch (Exception error) { logger.LogWarning(error, "Could not detach a DFUI window during shutdown"); }
        }
    }

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        if (sender is Window window)
            Untrack(window);
    }

    private void Untrack(Window window)
    {
        if (!_windows.Remove(window, out var attachment))
            return;
        if (attachment.Key is { } key)
            _keys.Remove(key);
        if (ReferenceEquals(window, PrimaryWindow))
            PrimaryWindow = null;
        Detach(window, attachment);
    }

    private void Detach(Window window, Attachment attachment)
    {
        window.Closed -= OnWindowClosed;
        attachment.Placement?.Dispose();
        attachment.DetachInput();
        if (attachment.Root is { } root)
        {
            for (int index = attachment.Applied.Count - 1; index >= 0; index--)
            {
                try { attachment.Applied[index].Detach(window, root); }
                catch (Exception error) { logger.LogWarning(error, "A DFUI window contribution could not detach"); }
            }
        }
        theme.DetachWindow(window, attachment.Root);
    }

    private void VerifySecondaryAllowed()
    {
        VerifyUiThread();
        if (_closing || PrimaryWindow is null)
            throw new InvalidOperationException("The DFUI primary window must be open before opening a secondary window.");
    }

    private void VerifyPlacementKeyAllowed(string key)
    {
        if (key == placementOptions.Value.PrimaryWindowKey)
            throw new InvalidOperationException("The primary window key is reserved.");
    }

    private void VerifyUiThread()
    {
        if (PrimaryWindow is { } window && !window.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("Use the DFUI window manager on the host's UI thread.");
    }

    private sealed class Attachment(FrameworkElement? root, IDfuiSessionActivity? activity)
    {
        private PointerEventHandler? _pointer;
        private KeyEventHandler? _keyboard;
        /// <summary>
        /// 由当前实例的 <c>root</c> 计算，读取时以 Attachment 的状态为准。
        /// <para>Derived from <c>root</c> in the current Attachment context.</para>
        /// </summary>
        public FrameworkElement? Root => root;
        /// <summary>
        /// 用于在 Attachment 范围内关联 Key 对应的记录，不能以显示文本替代。
        /// <para>Correlates key records within Attachment independently of display text.</para>
        /// </summary>
        public string? Key { get; set; }
        /// <summary>
        /// 窗口的还原位置与尺寸，应用前需检查当前显示器工作区。
        /// <para>Window restore geometry to check against the current monitor work area.</para>
        /// </summary>
        public DfuiWindowPlacementAttachment? Placement { get; set; }
        /// <summary>
        /// 供 Attachment 处理窗口作用域与生命周期时使用的 Applied，按 List&lt;IDfuiWindowContribution&gt; 契约传递。
        /// <para>Carries applied as List&lt;IDfuiWindowContribution&gt; for window scope and lifetime in Attachment.</para>
        /// </summary>
        public List<IDfuiWindowContribution> Applied { get; } = [];

        /// <summary>
        /// Attachment 处理 Attach Input 时使用 RecordActivity，结果受本次调用上下文约束。
        /// <para>Uses RecordActivity in the Attachment path for attach input.</para>
        /// </summary>
        public void AttachInput()
        {
            if (root is null || activity is null)
                return;
            _pointer = (_, _) => activity.RecordActivity();
            _keyboard = (_, _) => activity.RecordActivity();
            root.AddHandler(UIElement.PointerPressedEvent, _pointer, handledEventsToo: true);
            root.AddHandler(UIElement.PointerMovedEvent, _pointer, handledEventsToo: true);
            root.AddHandler(UIElement.PointerWheelChangedEvent, _pointer, handledEventsToo: true);
            root.AddHandler(UIElement.KeyDownEvent, _keyboard, handledEventsToo: true);
        }

        /// <summary>
        /// Attachment 处理 Detach Input 时使用 RemoveHandler，结果受本次调用上下文约束。
        /// <para>Uses RemoveHandler in the Attachment path for detach input.</para>
        /// </summary>
        public void DetachInput()
        {
            if (root is null || _pointer is null || _keyboard is null)
                return;
            root.RemoveHandler(UIElement.PointerPressedEvent, _pointer);
            root.RemoveHandler(UIElement.PointerMovedEvent, _pointer);
            root.RemoveHandler(UIElement.PointerWheelChangedEvent, _pointer);
            root.RemoveHandler(UIElement.KeyDownEvent, _keyboard);
            _pointer = null;
            _keyboard = null;
        }
    }
}
