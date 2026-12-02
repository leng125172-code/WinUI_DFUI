using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

/// <summary>Tracks the workbench and its secondary windows on the host's WinUI dispatcher.</summary>
public interface IDfuiWindowManager
{
    Window? PrimaryWindow { get; }
    IReadOnlyList<Window> Windows { get; }

    /// <summary>Resolves and activates a registered window. Register repeatable windows as transient.</summary>
    TWindow OpenSecondary<TWindow>() where TWindow : Window;

    /// <summary>Attaches an existing window to the same host and activates it.</summary>
    void OpenSecondary(Window window);

    /// <summary>Loads saved placements off the UI thread. Await before creating/activating windows.</summary>
    Task LoadPlacementsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>Captures attached windows on the UI thread and waits for accepted background writes.</summary>
    Task SavePlacementsAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <summary>Reactivates the same keyed window, or resolves a new window with that persistent identity.</summary>
    TWindow OpenSecondary<TWindow>(string key) where TWindow : Window => throw new NotSupportedException("This window manager does not support persistent window keys.");

    /// <summary>Tracks a stable, case-sensitive identity. A key cannot belong to another attached window.</summary>
    void OpenSecondary(Window window, string key) => throw new NotSupportedException("This window manager does not support persistent window keys.");
}

/// <summary>Contributes window-scoped behavior from an optional framework module.</summary>
public interface IDfuiWindowContribution
{
    void Attach(Window window, FrameworkElement root);
    void Detach(Window window, FrameworkElement root);
}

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

    public Window? PrimaryWindow { get; private set; }
    public IReadOnlyList<Window> Windows
    {
        get
        {
            VerifyUiThread();
            return [.. _windows.Keys];
        }
    }

    public TWindow OpenSecondary<TWindow>() where TWindow : Window
    {
        VerifySecondaryAllowed();
        var window = services.GetRequiredService<TWindow>();
        OpenSecondary(window);
        return window;
    }

    public void OpenSecondary(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        VerifySecondaryAllowed();
        if (!ReferenceEquals(window, PrimaryWindow))
            Track(window);
        PrepareActivation(window);
        window.Activate();
    }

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

    public Task LoadPlacementsAsync(CancellationToken cancellationToken = default) => placements.LoadAsync(cancellationToken);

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

    public void DetachInput(Window window)
    {
        if (_windows.TryGetValue(window, out var attachment))
            attachment.DetachInput();
    }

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
        public FrameworkElement? Root => root;
        public string? Key { get; set; }
        public DfuiWindowPlacementAttachment? Placement { get; set; }
        public List<IDfuiWindowContribution> Applied { get; } = [];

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
