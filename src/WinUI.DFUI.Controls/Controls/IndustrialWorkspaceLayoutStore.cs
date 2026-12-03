using System.Text.Json;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Controls;

/// <summary>Persists only layout snapshots in an independent config section. Own per workspace; load before queueing, flush on window close.</summary>
public sealed class IndustrialWorkspaceLayoutStore : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDfuiConfigStore _config;
    private readonly string _section;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _operations = new();
    private readonly CancellationToken _operationToken;
    private readonly TimeSpan _shutdownTimeout;
    private Task<IndustrialWorkspaceLayout?>? _load;
    private Task? _writer, _dispose;
    private IndustrialWorkspaceLayout? _pending;
    private IndustrialWorkspaceLayout? _current;
    private Exception? _error;
    private bool _loaded, _stopping;
    private int _flushing;

    public IndustrialWorkspaceLayoutStore(IDfuiConfigStore config, string workspaceKey, TimeSpan? shutdownTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(config); WorkspaceLayoutRules.ValidateId(workspaceKey);
        _shutdownTimeout = shutdownTimeout ?? TimeSpan.FromSeconds(5);
        if (_shutdownTimeout <= TimeSpan.Zero || _shutdownTimeout > TimeSpan.FromMinutes(1)) throw new ArgumentOutOfRangeException(nameof(shutdownTimeout));
        _operationToken = _operations.Token; _config = config; _section = "Dfui.Workspace." + workspaceKey;
    }
    /// <summary>Last background save error. Pending data is retained and FlushAsync explicitly retries it.</summary>
    public Exception? LastSaveError { get { lock (_gate) return _error; } }

    /// <summary>Invalid or newer layouts throw without overwriting the stored section. Cancellation affects only this wait.</summary>
    public async Task<IndustrialWorkspaceLayout?> LoadAsync(CancellationToken cancellationToken = default)
    {
        Task<IndustrialWorkspaceLayout?> load;
        lock (_gate) { ObjectDisposedException.ThrowIf(_stopping, this); _load ??= Task.Run(ReadAsync); load = _load; }
        await load.WaitAsync(cancellationToken).ConfigureAwait(false);
        lock (_gate) return _current is null ? null : Clone(_current);
    }
    private async Task<IndustrialWorkspaceLayout?> ReadAsync()
    {
        try
        {
            var settings = await _config.LoadAsync(_operationToken).ConfigureAwait(false);
            _operationToken.ThrowIfCancellationRequested();
            var layout = Read(settings);
            lock (_gate) { _operationToken.ThrowIfCancellationRequested(); _current = layout; _loaded = true; }
            return layout;
        }
        catch { lock (_gate) _load = null; throw; }
    }
    private IndustrialWorkspaceLayout? Read(DfuiAppSettings settings)
    {
        if (!settings.CustomSections.TryGetValue(_section, out var value)) return null;
        if (value.ValueKind != JsonValueKind.Object) throw new InvalidDataException("The stored workspace layout must be an object.");
        var properties = new HashSet<string>(StringComparer.OrdinalIgnoreCase); int? version = null;
        foreach (var property in value.EnumerateObject())
        {
            if (!properties.Add(property.Name)) throw new InvalidDataException("Duplicate workspace layout properties were preserved without interpretation.");
            if (property.Name.Equals("version", StringComparison.OrdinalIgnoreCase))
            {
                if (property.Value.ValueKind != JsonValueKind.Number || !property.Value.TryGetInt32(out int number)) throw new InvalidDataException("The workspace layout version is invalid.");
                version = number;
            }
        }
        if (version != 1) throw new InvalidDataException("The workspace layout version is missing or unsupported; it was preserved.");
        IndustrialWorkspaceLayout? layout;
        try { layout = value.Deserialize<IndustrialWorkspaceLayout>(JsonOptions); }
        catch (JsonException error) { throw new InvalidDataException("The stored workspace layout is invalid; it was preserved.", error); }
        if (layout is null || !WorkspaceLayoutRules.IsValid(layout)) throw new InvalidDataException("The stored workspace layout is invalid or unsupported; it was preserved.");
        return layout;
    }
    public void QueueSave(IndustrialWorkspaceLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!WorkspaceLayoutRules.IsValid(layout)) throw new ArgumentException("Provide a supported workspace layout.", nameof(layout));
        var snapshot = Clone(layout);
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            if (!_loaded) throw new InvalidOperationException("Load the workspace layout successfully before saving it.");
            _pending = snapshot; _error = null; StartWriter();
        }
    }
    private void StartWriter() { if (_writer is null) _writer = Task.Run(WriteLoopAsync); }
    private async Task WriteLoopAsync()
    {
        try
        {
            bool delay;
            lock (_gate) delay = _flushing == 0;
            if (delay) await Task.Delay(TimeSpan.FromMilliseconds(150)).ConfigureAwait(false);
            while (true)
            {
                IndustrialWorkspaceLayout? batch;
                lock (_gate) batch = _pending;
                if (batch is null) return;
                // Invoke custom stores on the worker too; an async-shaped implementation may perform synchronous IO.
                await _config.UpdateAsync(settings =>
                {
                    _operationToken.ThrowIfCancellationRequested();
                    _ = Read(settings); // Never overwrite a newer schema introduced by another writer.
                    settings.CustomSections[_section] = JsonSerializer.SerializeToElement(batch, JsonOptions);
                }, _operationToken).ConfigureAwait(false);
                _operationToken.ThrowIfCancellationRequested();
                lock (_gate) { _operationToken.ThrowIfCancellationRequested(); _current = batch; _error = null; if (ReferenceEquals(_pending, batch)) _pending = null; }
            }
        }
        catch (Exception error) { lock (_gate) _error = error; }
        finally
        {
            lock (_gate)
            {
                _writer = null;
                if (_pending is not null && _error is null) StartWriter();
            }
        }
    }
    /// <summary>Drains accepted changes, retrying a previous failure. A cancelled wait does not discard data or stop the writer.</summary>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        _operationToken.ThrowIfCancellationRequested();
        lock (_gate) _flushing++;
        try
        {
            while (true)
            {
                Task? writer;
                lock (_gate)
                {
                    if (_pending is not null && _writer is null) { _error = null; StartWriter(); }
                    writer = _writer;
                    if (writer is null) return;
                }
                await writer.WaitAsync(cancellationToken).ConfigureAwait(false);
                lock (_gate) if (_error is not null) throw new IOException("Workspace layout save failed; pending data was retained.", _error);
            }
        }
        finally { lock (_gate) _flushing--; }
    }
    public ValueTask DisposeAsync()
    {
        lock (_gate) { _stopping = true; _dispose ??= Task.Run(StopAsync); return new(_dispose); }
    }
    private async Task StopAsync()
    {
        using var deadline = new CancellationTokenSource(_shutdownTimeout);
        try
        {
            Task? load;
            lock (_gate) load = _load;
            if (load is not null)
            {
                try { await load.WaitAsync(deadline.Token).ConfigureAwait(false); }
                catch (Exception) when (load.IsFaulted) { /* An observed load failure accepted no writes. */ }
            }
            await FlushAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException error) when (deadline.IsCancellationRequested)
        { throw new TimeoutException("Workspace layout shutdown timed out; outstanding IO was cancelled.", error); }
        finally
        {
            // Mark the operation token cancelled before returning, including for non-cooperative custom stores.
            // Such a store may return late, but our mutation then refuses to write or publish a loaded state.
            Task cancellation = _operations.CancelAsync();
            Task[] operations;
            lock (_gate) operations = new[] { _load, _writer }.OfType<Task>().ToArray();
            _ = Task.WhenAll(operations.Append(cancellation)).ContinueWith(static (completed, state) =>
            { _ = completed.Exception; ((CancellationTokenSource)state!).Dispose(); }, _operations,
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
    }
    private static IndustrialWorkspaceLayout Clone(IndustrialWorkspaceLayout value) => new()
    {
        Version = value.Version, IsSplit = value.IsSplit, ActivePane = value.ActivePane,
        PrimarySelectedId = value.PrimarySelectedId, SecondarySelectedId = value.SecondarySelectedId,
        Documents = Array.AsReadOnly(value.Documents.Select(d => new IndustrialWorkspacePlacement { Id = d.Id, Pane = d.Pane, IsPinned = d.IsPinned }).ToArray())
    };
}
