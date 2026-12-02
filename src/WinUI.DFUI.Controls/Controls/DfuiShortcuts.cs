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

/// <summary>Resolves managed window commands and creates page registrations that end at Unloaded.</summary>
public static class DfuiShortcuts
{
    internal static readonly DependencyProperty BindingProperty = DependencyProperty.RegisterAttached(
        "Binding", typeof(object), typeof(DfuiShortcuts), new PropertyMetadata(null));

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

    /// <summary>Call for each Loaded/activation. Unloaded disposes the scope; cached pages create a fresh scope on return.</summary>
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
        public PageScope(FrameworkElement owner, IDfuiShortcutWindow window, IDfuiShortcutScope scope)
        {
            _owner = owner; _window = window; _scope = scope;
            _dispatcher = owner.DispatcherQueue;
            owner.Unloaded += OnUnloaded;
        }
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
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            _window = null;
            try { Interlocked.Exchange(ref _scope, null)?.Dispose(); }
            finally
            {
                if (owner is not null)
                {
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

internal sealed class ShortcutWindowContribution(IDfuiShortcutService shortcuts) : IDfuiWindowContribution
{
    public void Attach(Window window, FrameworkElement root)
    {
        var dialogs = DfuiDialogs.FindWindowContext(root) ?? throw new InvalidOperationException("Attach the window's dialog context before shortcuts.");
        var dispatcher = new DfuiDispatcher(); dispatcher.Attach(window.DispatcherQueue);
        var context = shortcuts.AttachWindow(dialogs.WindowId, dispatcher);
        DfuiShortcuts.NativeBinding? binding = null;
        try { binding = new(root, context); root.SetValue(DfuiShortcuts.BindingProperty, binding); }
        catch
        {
            if (binding is null) context.Dispose();
            else binding.Dispose();
            throw;
        }
    }
    public void Detach(Window window, FrameworkElement root)
        => (root.GetValue(DfuiShortcuts.BindingProperty) as DfuiShortcuts.NativeBinding)?.Dispose();
}
