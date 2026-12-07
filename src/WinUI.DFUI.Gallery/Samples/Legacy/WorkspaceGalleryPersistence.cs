using Microsoft.Extensions.Hosting;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Gallery.Samples.Legacy;

/// <summary>Window-host-owned snapshot persistence; does not retain a model, page, or view.</summary>
public sealed class WorkspaceGalleryPersistence(IDfuiConfigStore config) : IAsyncDisposable
{
    private readonly IndustrialWorkspaceLayoutStore _store = new(config, "Gallery");
    private readonly object _gate = new();
    private bool _stopping;
    internal Task<IndustrialWorkspaceLayout?> LoadAsync() => _store.LoadAsync();
    internal bool TryQueueSave(IndustrialWorkspaceLayout layout)
    { lock (_gate) { if (_stopping) return false; _store.QueueSave(layout); return true; } }
    internal Task StopAsync(CancellationToken token)
    { lock (_gate) { _stopping = true; return _store.FlushAsync(token); } }
    public ValueTask DisposeAsync()
    { lock (_gate) { _stopping = true; return _store.DisposeAsync(); } }
}

internal sealed class WorkspaceGalleryLifetime(WorkspaceGalleryPersistence persistence) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    public Task StopAsync(CancellationToken cancellationToken) => persistence.StopAsync(cancellationToken);
}
