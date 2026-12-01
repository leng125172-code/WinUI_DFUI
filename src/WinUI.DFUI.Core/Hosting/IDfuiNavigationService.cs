using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace WinUI.DFUI.Hosting;

/// <summary>The active route and in-memory parameter for one Frame entry.</summary>
public sealed record DfuiNavigationContext(string Key, object? Parameter, string SelectionKey, NavigationMode Mode, IDfuiNavigationService Navigation);

public sealed record DfuiNavigationOptions(bool ResetHistory = false, string? SelectionKey = null);

public interface IDfuiNavigationAware
{
    void OnNavigatedTo(DfuiNavigationContext context);
    void OnNavigatedFrom(DfuiNavigationContext context);
}

public interface IDfuiViewModel
{
    void Activate(DfuiNavigationContext context);
    void Deactivate(DfuiNavigationContext context);
}

/// <summary>Creates a navigation service for an empty Frame owned by the window.</summary>
public interface IDfuiNavigationServiceFactory
{
    IDfuiNavigationService Create(Frame frame);
}

/// <summary>Manages a Frame with dependency-injected views and a bounded, in-memory history.</summary>
public interface IDfuiNavigationService : IDisposable
{
    DfuiNavigationContext? Current { get; }
    FrameworkElement? CurrentView { get; }
    bool CanGoBack { get; }
    event EventHandler<DfuiNavigationContext>? Navigated;

    Task<bool> NavigateAsync(string key, object? parameter = null, DfuiNavigationOptions? options = null);

    /// <summary>Returns to the previous entry on the Frame's UI thread.</summary>
    bool GoBack();
}

internal sealed class DfuiNavigationServiceFactory(IDfuiPageFactory pages) : IDfuiNavigationServiceFactory
{
    private readonly ConditionalWeakTable<Frame, DfuiNavigationService> _services = new();

    public IDfuiNavigationService Create(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!frame.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("Create a navigation service on the Frame's UI thread.");
        return _services.GetValue(frame, target => new DfuiNavigationService(target, pages));
    }
}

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

    public DfuiNavigationService(Frame frame, IDfuiPageFactory pages)
    {
        if (frame.Content is not null || frame.BackStack.Count != 0 || frame.ForwardStack.Count != 0)
            throw new InvalidOperationException("A DFUI navigation service requires an empty Frame.");
        _frame = frame;
        _pages = pages;
        _frame.Navigating += OnFrameNavigating;
    }

    public DfuiNavigationContext? Current { get; private set; }
    public FrameworkElement? CurrentView => _current?.View;
    public bool CanGoBack => !_disposed && _frame.CanGoBack;
    public event EventHandler<DfuiNavigationContext>? Navigated;

    private void OnFrameNavigating(object sender, NavigatingCancelEventArgs args)
    {
        if (!_changing)
            args.Cancel = true;
    }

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
        public IDfuiViewModel? Model { get; } = View.DataContext as IDfuiViewModel;
    }
}
