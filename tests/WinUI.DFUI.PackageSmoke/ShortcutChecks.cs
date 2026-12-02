#if SMOKE_CONTROLS
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

public partial class App
{
    // Deliberately passive: the external desktop probe must deliver actual keyboard input.
    private void LaunchShortcuts(string report)
    {
        _lifecycle.InitializeResources(this);
        var state = new ShortcutProbeState();
        var root = new StackPanel { Spacing = 8, Padding = new Thickness(20) };
        var summary = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetAutomationId(summary, "S.Status");
        void Update() => summary.Text = state.Snapshot();
        state.Changed = Update;
        root.Children.Add(summary);
        Button Action(string id, string text, Action clicked)
        {
            var button = new Button { Content = text };
            AutomationProperties.SetAutomationId(button, id);
            button.Click += (_, _) => clicked(); root.Children.Add(button); return button;
        }
        Action("S.Focus", "Focus for window commands", () => { });
        Action("S.Enabled", "Toggle CanExecute", () => { state.Enabled = !state.Enabled; Update(); });
        var editor = new TextBox { Text = "Owned editor fixture", Style = (Style)Resources["DfTextBox"] };
        AutomationProperties.SetAutomationId(editor, "S.Editor"); root.Children.Add(editor);
        var frame = new Frame { Height = 100 };
        var navigation = _lifecycle.GetRequiredService<IDfuiNavigationServiceFactory>().Create(frame);
        async void Navigate(string route)
        {
            try { await navigation.NavigateAsync(route, state, new(ResetHistory: true)); }
            catch (Exception error) { state.Error = error.ToString(); Update(); }
        }
        Action("S.PageA", "Cached page A", () => Navigate("ShortcutA"));
        Action("S.PageB", "Cached page B", () => Navigate("ShortcutB"));
        root.Children.Add(frame);
        var tabs = new TabView { Height = 130, IsAddTabButtonVisible = false };
        AutomationProperties.SetAutomationId(tabs, "S.Tabs");
        foreach (string name in new[] { "one", "two", "three" })
        {
            var text = new TextBox { Text = name };
            AutomationProperties.SetAutomationId(text, "S.TabEditor." + name);
            tabs.TabItems.Add(new TabViewItem { Header = name, Content = text });
        }
        NativeTabNavigation.SetIsEnabled(tabs, true);
        NativeTabNavigation.SetCloseCommand(tabs, new RelayCommand<object?>(item =>
        { if (item is not null) tabs.TabItems.Remove(item); state.TabCount = tabs.TabItems.Count; state.TabClosed++; Update(); }));
        tabs.SelectionChanged += (_, _) => { state.TabIndex = tabs.SelectedIndex; state.TabCount = tabs.TabItems.Count; Update(); };
        root.Children.Add(tabs);
        Action("S.Modal", "Open framework modal", () => _ = ShowModal());
        async Task ShowModal()
        {
            try
            {
                state.Modal = "opening"; Update();
                var dialogs = DfuiDialogs.FindWindowContext(root)!;
                var result = await dialogs.ShowAsync(new() { Title = "Owned shortcut modal", Message = "Window commands must remain suspended." });
                state.Modal = result.Status.ToString(); Update();
            }
            catch (Exception error) { state.Error = error.ToString(); Update(); }
        }
        IDfuiShortcutWindow? childContext = null;
        Window? child = null;
        Action("S.Secondary", "Open independent window", () =>
        {
            if (child is not null) { child.Activate(); return; }
            var childRoot = new StackPanel { Padding = new Thickness(20), Spacing = 8 };
            var childFocus = new Button { Content = "Focus secondary command" };
            AutomationProperties.SetAutomationId(childFocus, "S.ChildFocus"); childRoot.Children.Add(childFocus);
            var childStatus = new TextBlock { Text = "Child=0" };
            AutomationProperties.SetAutomationId(childStatus, "S.ChildStatus"); childRoot.Children.Add(childStatus);
            var window = new Window { Title = "DFUI Shortcut Secondary", Content = childRoot };
            IDfuiShortcutScope? childScope = null;
            childRoot.Loaded += (_, _) =>
            {
                if (childScope is not null) return;
                childContext = DfuiShortcuts.FindWindowContext(childRoot)!;
                childScope = childContext.CreateScope();
                childScope.Register(new(VirtualKey.F9, VirtualKeyModifiers.Control), _ =>
                { state.Child++; childStatus.Text = "Child=" + state.Child; Update(); return Task.CompletedTask; });
            };
            window.Closed += (_, _) => window.DispatcherQueue.TryEnqueue(() =>
            {
                state.ChildRemoved = childContext is not null && _lifecycle.GetRequiredService<IDfuiShortcutService>().FindWindow(childContext.WindowId) is null;
                child = null; Update();
            });
            child = window; _lifecycle.GetRequiredService<IDfuiWindowManager>().OpenSecondary(window);
        });
        Action("S.Finish", "Save observations", () => WriteReport(report, new
        {
            Result = string.IsNullOrEmpty(state.Error) ? "OBSERVED" : "FAIL", Snapshot = state.Snapshot(),
            RasterizationScale = root.XamlRoot.RasterizationScale, SystemHighContrast = new AccessibilitySettings().HighContrast
        }));
        var main = new Window { Title = "DFUI Shortcut Package Smoke", Content = root };
        main.Closed += (_, _) => navigation.Dispose();
        main.AppWindow.Resize(new Windows.Graphics.SizeInt32(800, 900));
        IDfuiShortcutScope? windowScope = null;
        root.Loaded += (_, _) =>
        {
            if (windowScope is not null) return;
            var context = DfuiShortcuts.FindWindowContext(root)!;
            windowScope = context.CreateScope();
            windowScope.Register(new(VirtualKey.F9, VirtualKeyModifiers.Control), _ =>
            { state.Window++; Update(); return Task.CompletedTask; }, () => state.Enabled);
            windowScope.Register(new(VirtualKey.F7, VirtualKeyModifiers.Control), _ =>
            { state.OptIn++; Update(); return Task.CompletedTask; }, options: new() { AllowInTextInput = true });
            windowScope.Register(new(VirtualKey.A, VirtualKeyModifiers.Control), _ =>
            { state.Protected++; Update(); return Task.CompletedTask; }, options: new() { AllowInTextInput = true });
            foreach (var gesture in new[] { new DfuiShortcutGesture(VirtualKey.Tab, VirtualKeyModifiers.Control),
                new(VirtualKey.Tab, VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift), new(VirtualKey.F4, VirtualKeyModifiers.Control) })
                windowScope.Register(gesture, _ => { state.TabStolen++; Update(); return Task.CompletedTask; }, options: new() { AllowInTextInput = true });
            Navigate("ShortcutA"); Update();
        };
        _lifecycle.LaunchWindow(main);
    }
}

internal sealed class ShortcutProbeState
{
    public Action? Changed;
    public int Window, OptIn, Protected, TabStolen, A, B, ALoads, BLoads, TabIndex, TabCount = 3, TabClosed, Child;
    public bool Enabled = true, ChildRemoved;
    public string Modal = "none", Error = "";
    public string Snapshot() => $"Window={Window};OptIn={OptIn};Protected={Protected};TabStolen={TabStolen};A={A};B={B};ALoads={ALoads};BLoads={BLoads};TabIndex={TabIndex};TabCount={TabCount};TabClosed={TabClosed};Child={Child};ChildRemoved={ChildRemoved};Enabled={Enabled};Modal={Modal};Error={Error}";
}

public class ShortcutProbePage : Page, IDfuiNavigationAware
{
    private ShortcutProbeState? _state;
    private IDfuiShortcutScope? _scope;
    public ShortcutProbePage()
    {
        var button = new Button { Content = "Focus cached page command" };
        AutomationProperties.SetAutomationId(button, "S.PageFocus"); Content = button;
        Loaded += (_, _) =>
        {
            var state = _state!;
            _scope?.Dispose(); _scope = DfuiShortcuts.CreatePageScope(this);
            _scope.Register(new(VirtualKey.F8, VirtualKeyModifiers.Control), _ =>
            { if (this is ShortcutPageA) state.A++; else state.B++; state.Changed?.Invoke(); return Task.CompletedTask; });
            if (this is ShortcutPageA) state.ALoads++; else state.BLoads++;
            state.Changed?.Invoke();
        };
        Unloaded += (_, _) => { _scope?.Dispose(); _scope = null; };
    }
    public void OnNavigatedTo(DfuiNavigationContext context) => _state = (ShortcutProbeState)context.Parameter!;
    public void OnNavigatedFrom(DfuiNavigationContext context) { _scope?.Dispose(); _scope = null; }
}
public sealed class ShortcutPageA : ShortcutProbePage { }
public sealed class ShortcutPageB : ShortcutProbePage { }
public sealed class ShortcutProbeViewModel : IDfuiViewModel
{
    public void Activate(DfuiNavigationContext context) { }
    public void Deactivate(DfuiNavigationContext context) { }
}
#endif
