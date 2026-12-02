using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace WinUI.DFUI.Hosting;

/// <summary>All native reads and event subscription changes belong to the owning UI thread.</summary>
internal sealed class DfuiWindowPlacementAttachment : IDisposable
{
    private readonly AppWindow _window;
    private readonly Action<DfuiWindowPlacement> _save;
    private DfuiWindowPlacement _last;
    private bool _disposed;
    private bool _restoreMaximized;

    internal DfuiWindowPlacementAttachment(Window window, DfuiWindowPlacement? saved, Action<DfuiWindowPlacement> save)
    {
        _window = window.AppWindow;
        _save = save;
        _last = new(default, false);
        if (_window.Presenter is OverlappedPresenter initial)
        {
            if (initial.State == OverlappedPresenterState.Restored)
                _last = new(ReadBounds(), false);
            else if (DfuiWindowRestoreBounds.TryRead(window, out var normal))
                _last = new(normal, initial.State == OverlappedPresenterState.Maximized);
        }
        if (saved is not null && _window.Presenter is OverlappedPresenter presenter)
        {
            // Use the WinRT vector's indexed contract. Some runtime/SDK combinations
            // expose its vector view but not the projected IEnumerable interface.
            var displays = DisplayArea.FindAll();
            var areas = new DfuiWindowBounds[displays.Count];
            for (int i = 0; i < displays.Count; i++)
            {
                var area = displays[i].WorkArea;
                areas[i] = new(area.X, area.Y, area.Width, area.Height);
            }
            if (areas.Length == 0)
            {
                _last = saved;
                _disposed = true;
                return;
            }
            if (areas.Length > 0)
            {
                var restored = DfuiWindowPlacementGeometry.Clamp(saved, areas);
                var bounds = restored.NormalBounds;
                if (presenter.State != OverlappedPresenterState.Restored)
                    presenter.Restore(activateWindow: false);
                _window.MoveAndResize(new RectInt32(bounds.X, bounds.Y, bounds.Width, bounds.Height));
                _last = restored;
                _restoreMaximized = restored.IsMaximized;
            }
        }
        _window.Changed += OnChanged;
        _window.Closing += OnClosing;
    }

    private DfuiWindowBounds ReadBounds() => new(_window.Position.X, _window.Position.Y, _window.Size.Width, _window.Size.Height);

    internal void PrepareActivation()
    {
        if (!_disposed && _window.Presenter is OverlappedPresenter minimized && minimized.State == OverlappedPresenterState.Minimized)
            minimized.Restore(activateWindow: false);
        if (_restoreMaximized && !_disposed && _window.Presenter is OverlappedPresenter presenter)
        {
            _restoreMaximized = false;
            presenter.Maximize();
        }
    }

    internal void Capture()
    {
        if (_disposed || _window.Presenter is not OverlappedPresenter presenter)
            return;
        if (presenter.State == OverlappedPresenterState.Restored && ReadBounds() is { IsValid: true } bounds)
            _last = new(bounds, false);
        else if (presenter.State == OverlappedPresenterState.Maximized)
            _last = _last with { IsMaximized = true };
        // Minimized coordinates must never replace the normal restore rectangle or maximized flag.
        if (_last.NormalBounds.IsValid)
            _save(_last);
    }

    private void OnChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (args.DidPositionChange || args.DidSizeChange || args.DidPresenterChange)
            Capture();
    }

    private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args) => Capture();

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _window.Changed -= OnChanged;
        _window.Closing -= OnClosing;
    }
}
