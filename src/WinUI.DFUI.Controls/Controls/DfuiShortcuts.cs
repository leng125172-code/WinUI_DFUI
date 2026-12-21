// ============================================================================
// 文件名称 / File Name   : DfuiShortcuts.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 Shortcuts 的快捷键路由。
//                          Coordinates shortcut dispatch for Shortcuts in Controls.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Shortcuts。
//                          Map view data and interaction results to Shortcuts.
// 关键约束 / Constraints : 按活动窗口和焦点匹配，避免一次按键触发多个操作。
//                          Scope dispatch to the active window and focus to prevent duplicate execution.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Input;
using DispatcherQueue = Microsoft.UI.Dispatching.DispatcherQueue;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using Windows.UI.Core;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 Shortcuts 的快捷键路由。
/// <para>Resolves managed window commands and creates page registrations that end at Unloaded.</para>
/// </summary>
public static class DfuiShortcuts
{
    internal static readonly DependencyProperty BindingProperty = DependencyProperty.RegisterAttached(
        "Binding", typeof(object), typeof(DfuiShortcuts), new PropertyMetadata(null));

    /// <summary>
    /// DfuiShortcuts 处理 Find Window Context 时使用 GetValue，结果受本次调用上下文约束。
    /// <para>Uses GetValue in the DfuiShortcuts path for find window context.</para>
    /// </summary>
    /// <param name="element">承载附加属性或交互行为的目标元素。不可为空。 / Target element that owns the attached value or behavior. Required.</param>
    /// <returns>可用时返回 IDfuiShortcutWindow，否则为空。 / A IDfuiShortcutWindow when available, otherwise null.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IDfuiShortcutWindow? FindWindowContext(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        DependencyObject? current = element;
        while (current is not null)
        {
            if (current.GetValue(BindingProperty) is NativeBinding binding) return binding.Context;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    /// <summary>
    /// DfuiShortcuts 处理 Create Page Scope 时使用 FindWindowContext，结果受本次调用上下文约束。
    /// <para>Call for each Loaded/activation. Unloaded disposes the scope; cached pages create a fresh scope on return.</para>
    /// </summary>
    /// <param name="owner">传给 PageScope 的 FrameworkElement 输入。不可为空。 / FrameworkElement input to PageScope. Required.</param>
    /// <returns>供调用方继续处理的 IDfuiShortcutScope 结果。 / IDfuiShortcutScope result for the caller of create page scope.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!owner.IsLoaded</c>。 / Rejected when a guard holds, including <c>!owner.IsLoaded</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public static IDfuiShortcutScope CreatePageScope(FrameworkElement owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (!owner.IsLoaded) throw new InvalidOperationException("Create page shortcuts after the page has loaded.");
        var window = FindWindowContext(owner) ?? throw new InvalidOperationException("The page is not inside a DFUI shortcut window.");
        return new PageScope(owner, window, window.CreateScope());
    }

    private sealed class PageScope : IDfuiShortcutScope
    {
        private FrameworkElement? _owner;
        private IDfuiShortcutWindow? _window;
        private IDfuiShortcutScope? _scope;
        private readonly DispatcherQueue _dispatcher;
        /// <summary>
        /// 为 PageScope 绑定本次使用的依赖与初始条件（owner, window, scope）。
        /// <para>Initializes PageScope with the supplied owner, window, scope context.</para>
        /// </summary>
        /// <param name="owner">传给 PageScope 的 FrameworkElement 输入。 / FrameworkElement input to PageScope.</param>
        /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
        /// <param name="scope">限定服务的解析与释放范围，不能在作用域结束后继续引用。 / Service resolution boundary. Release references when the scope ends.</param>
        public PageScope(FrameworkElement owner, IDfuiShortcutWindow window, IDfuiShortcutScope scope)
        {
            _owner = owner; _window = window; _scope = scope;
            _dispatcher = owner.DispatcherQueue;
            owner.Unloaded += OnUnloaded;
        }
        /// <summary>
        /// PageScope 处理 Register 时使用 IsActive，结果受本次调用上下文约束。
        /// <para>Uses IsActive in the PageScope path for register.</para>
        /// </summary>
        /// <param name="gesture">传给 Register 的 DfuiShortcutGesture 输入。 / DfuiShortcutGesture input to Register.</param>
        /// <param name="execute">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="canExecute">本次调用使用的 canExecute 委托，由调用方提供。省略时为 <c>null</c>。 / Caller-provided delegate for can execute. Defaults to <c>null</c>.</param>
        /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
        /// <returns>供调用方继续处理的 IDisposable 结果。 / IDisposable result for the caller of register.</returns>
        /// <exception cref="ObjectDisposedException">实例已经释放。 / The instance has been disposed.</exception>
        public IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
            Func<bool>? canExecute = null, DfuiShortcutOptions? options = null)
        {
            var scope = _scope ?? throw new ObjectDisposedException(nameof(IDfuiShortcutScope));
            return scope.Register(gesture, execute, () => IsActive() && (canExecute?.Invoke() ?? true), options);
        }
        private bool IsActive()
        {
            if (_owner is not { IsLoaded: true, IsHitTestVisible: true } owner || !ReferenceEquals(FindWindowContext(owner), _window)) return false;
            DependencyObject? current = owner;
            while (current is FrameworkElement element)
            {
                if (element.Visibility != Visibility.Visible || !element.IsHitTestVisible || element is Control { IsEnabled: false }) return false;
                current = VisualTreeHelper.GetParent(element);
            }
            return true;
        }
        private void OnUnloaded(object sender, RoutedEventArgs args) => Dispose();
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            _window = null;
            try { Interlocked.Exchange(ref _scope, null)?.Dispose(); }
            finally
            {
                if (owner is not null)
                {
                    // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
                    // [AI-Note] Check thread affinity before touching UI state from background work.
                    if (_dispatcher.HasThreadAccess) owner.Unloaded -= OnUnloaded;
                    else _dispatcher.TryEnqueue(() => owner.Unloaded -= OnUnloaded);
                }
            }
        }
    }

    internal sealed class NativeBinding : IDisposable
    {
        private readonly FrameworkElement _root;
        internal IDfuiShortcutWindow Context { get; }
        internal NativeBinding(FrameworkElement root, IDfuiShortcutWindow context)
        {
            _root = root; Context = context;
            root.KeyDown += OnKeyDown;
        }
        private static bool Down(VirtualKey key) => InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
        private void OnKeyDown(object sender, KeyRoutedEventArgs args)
        {
            if (args.Handled || !_root.IsLoaded || _root.Visibility != Visibility.Visible || !_root.IsHitTestVisible
                || _root is Control { IsEnabled: false } || _root.XamlRoot is null || args.KeyStatus.WasKeyDown) return;
            var modifiers = VirtualKeyModifiers.None;
            if (Down(VirtualKey.Control)) modifiers |= VirtualKeyModifiers.Control;
            if (Down(VirtualKey.Menu)) modifiers |= VirtualKeyModifiers.Menu;
            if (Down(VirtualKey.Shift)) modifiers |= VirtualKeyModifiers.Shift;
            if (Down(VirtualKey.LeftWindows) || Down(VirtualKey.RightWindows)) return;
            var gesture = new DfuiShortcutGesture(args.Key, modifiers);
            if (!gesture.IsSupported) return;
            bool editor = false, tabs = false, within = false;
            var focus = FocusManager.GetFocusedElement(_root.XamlRoot) as DependencyObject;
            while (focus is not null)
            {
                if (focus is ContentDialog) return;
                editor |= focus is TextBox or PasswordBox or RichEditBox;
                tabs |= focus is TabView;
                if (ReferenceEquals(focus, _root)) { within = true; break; }
                focus = VisualTreeHelper.GetParent(focus);
            }
            if (!within || tabs && (modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu)) == VirtualKeyModifiers.Control
                && args.Key is VirtualKey.Tab or VirtualKey.F4) return;
            if (Context is IDfuiShortcutInputRouter router && router.TryInvokeOnUi(gesture, editor, out var execution))
            {
                args.Handled = true;
                // The router observes command errors and cancellation; native routed input
                // never acquires an async-void application command callback.
                _ = execution;
            }
        }
        /// <inheritdoc />
        /// <remarks>
        /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
        /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
        /// </remarks>
        public void Dispose()
        {
            try
            {
                _root.KeyDown -= OnKeyDown;
                if (ReferenceEquals(_root.GetValue(BindingProperty), this)) _root.ClearValue(BindingProperty);
            }
            finally { Context.Dispose(); }
        }
    }
}
