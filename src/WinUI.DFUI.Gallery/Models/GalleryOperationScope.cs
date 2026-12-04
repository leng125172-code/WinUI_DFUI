namespace WinUI.DFUI.Gallery.Models;

/// <summary>Owned by the page's UI thread. An invalidated operation may still be unwinding.</summary>
internal sealed class GalleryOperationScope
{
    private Operation? _current;
    internal bool IsRunning => _current is not null;

    internal Operation? TryBegin(CancellationToken lifetime, CancellationToken selection)
    {
        if (_current is not null || lifetime.IsCancellationRequested || selection.IsCancellationRequested) return null;
        return _current = new(this, lifetime, selection);
    }

    internal void Cancel() => _current?.Cancel();
    internal void Invalidate()
    {
        var previous = _current; _current = null;
        previous?.Cancel();
    }

    internal sealed class Operation : IDisposable
    {
        private readonly GalleryOperationScope _owner;
        private readonly CancellationTokenSource _source;
        private bool _disposed;
        internal Operation(GalleryOperationScope owner, CancellationToken lifetime, CancellationToken selection)
        {
            _owner = owner; _source = CancellationTokenSource.CreateLinkedTokenSource(lifetime, selection);
            Token = _source.Token;
        }
        internal CancellationToken Token { get; }
        internal bool IsCurrent => ReferenceEquals(_owner._current, this);
        internal bool CanPublish => IsCurrent && !Token.IsCancellationRequested;
        internal void Cancel() { if (!_disposed) _source.Cancel(); }
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (IsCurrent) _owner._current = null;
            _source.Dispose();
        }
    }
}
