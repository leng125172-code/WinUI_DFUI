using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Hosting;

/// <summary>Owns accepted writes independently of callers' cancellation and the UI thread.</summary>
internal sealed class DfuiWindowPlacementStore(
    IDfuiConfigStore config,
    IOptions<DfuiStorageOptions> storage,
    IOptions<DfuiWindowPlacementOptions> options,
    IOptions<DfuiHostOptions> hostOptions,
    ILogger<DfuiWindowPlacementStore> logger) : IAsyncDisposable
{
    internal const string SectionName = "Dfui.WindowPlacement";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly object _gate = new();
    private readonly CancellationTokenSource _operations = new();
    private readonly Dictionary<string, DfuiWindowPlacement> _placements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, DfuiWindowPlacement> _pending = new(StringComparer.Ordinal);
    private Task? _load;
    private Task? _writer;
    private CancellationTokenSource? _delay;
    private Exception? _failure;
    private bool _flushRequested;
    private bool _disposed;
    private bool _stopping;
    private volatile bool _supported = true;
    private Task? _stop;
    private Task? _dispose;

    internal bool Enabled => options.Value.Enabled && storage.Value.AutoPersistPreferences && _supported;
    internal bool IsLoaded { get { lock (_gate) return _load is { IsCompletedSuccessfully: true }; } }

    internal Task LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed || _stopping, this);
            if (!Enabled)
                return Task.CompletedTask;
            // A custom store may implement an async-shaped method synchronously. Its entire
            // invocation, deserialization and future writes still run away from the caller UI.
            _load ??= Task.Run(LoadCoreAsync);
            return _load.WaitAsync(cancellationToken);
        }
    }

    private async Task LoadCoreAsync()
    {
        try
        {
            var loaded = await config.LoadAsync(_operations.Token).ConfigureAwait(false);
            _operations.Token.ThrowIfCancellationRequested();
            Dictionary<string, DfuiWindowPlacement> entries;
            try { entries = ReadEntries(loaded); }
            catch (InvalidDataException error)
            {
                _supported = false;
                lock (_gate) _pending.Clear();
                logger.LogWarning(error, "The saved window layout is unsupported; using default bounds without overwriting it");
                return;
            }
            lock (_gate)
            {
                foreach (var pair in entries)
                    if (!_pending.ContainsKey(pair.Key))
                        _placements[pair.Key] = pair.Value;
            }
        }
        catch { lock (_gate) _load = null; throw; }
    }

    internal DfuiWindowPlacement? Get(string key)
    {
        DfuiWindowPlacementOptions.ValidateKey(key);
        lock (_gate)
            return _placements.GetValueOrDefault(key);
    }

    internal void Queue(string key, DfuiWindowPlacement placement)
    {
        DfuiWindowPlacementOptions.ValidateKey(key);
        ArgumentNullException.ThrowIfNull(placement);
        if (!placement.NormalBounds.IsValid)
            throw new ArgumentException("Normal window bounds must have a positive size.", nameof(placement));
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed || _stopping, this);
            if (!Enabled)
                return;
            if (_placements.GetValueOrDefault(key) == placement && !_pending.ContainsKey(key))
                return;
            _placements[key] = placement;
            _pending[key] = placement;
            StartWriter();
        }
    }

    private void StartWriter()
    {
        if (_writer is null)
            _writer = Task.Run(WriteLoopAsync);
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            Task load;
            lock (_gate) { _load ??= Task.Run(LoadCoreAsync); load = _load; }
            await load.ConfigureAwait(false);
            while (true)
            {
                CancellationTokenSource? delay;
                lock (_gate)
                {
                    if (_pending.Count == 0)
                        return;
                    delay = _flushRequested ? null : new CancellationTokenSource();
                    _delay = delay;
                }
                if (delay is not null)
                {
                    try { await Task.Delay(options.Value.SaveDelay, delay.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (delay.IsCancellationRequested) { }
                    finally
                    {
                        lock (_gate) { _delay = null; delay.Dispose(); }
                    }
                }
                Dictionary<string, DfuiWindowPlacement> batch;
                lock (_gate) batch = new(_pending, StringComparer.Ordinal);
                if (batch.Count == 0)
                    continue;
                await config.UpdateAsync(settings =>
                {
                    _operations.Token.ThrowIfCancellationRequested();
                    // Merge inside the store's serialized mutation; other writers/windows
                    // cannot be overwritten by a stale snapshot captured before the write.
                    var entries = ReadEntries(settings);
                    foreach (var item in batch)
                        entries[item.Key] = item.Value;
                    settings.CustomSections[SectionName] = JsonSerializer.SerializeToElement(new Layout(1, entries), JsonOptions);
                }, _operations.Token).ConfigureAwait(false);
                lock (_gate)
                {
                    _failure = null;
                    foreach (var item in batch)
                        if (_pending.GetValueOrDefault(item.Key) == item.Value)
                            _pending.Remove(item.Key);
                }
            }
        }
        catch (Exception error)
        {
            lock (_gate) _failure = error;
            logger.LogWarning(error, "DFUI window placement was not saved; pending placements remain available for an explicit flush retry");
        }
        finally
        {
            lock (_gate)
            {
                _writer = null;
                // Queue may have arrived after the empty check but before this finally.
                if (_pending.Count > 0 && _failure is null)
                    StartWriter();
                else
                    _flushRequested = false;
            }
        }
    }

    internal async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            Task? writer;
            lock (_gate)
            {
                if (_pending.Count == 0 && _writer is null)
                    return;
                _flushRequested = true;
                StartWriter();
                _delay?.Cancel();
                writer = _writer;
            }
            await writer!.WaitAsync(cancellationToken).ConfigureAwait(false);
            lock (_gate)
            {
                if (_failure is { } failure)
                    throw new IOException("DFUI could not commit window placement preferences.", failure);
            }
        }
    }

    private static Dictionary<string, DfuiWindowPlacement> ReadEntries(DfuiAppSettings settings)
    {
        var entries = new Dictionary<string, DfuiWindowPlacement>(StringComparer.Ordinal);
        if (!settings.CustomSections.TryGetValue(SectionName, out var element))
            return entries;
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("version", out var version)
            || version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out int number) || number != 1)
            throw new InvalidDataException("The window placement schema is not supported; its data will not be overwritten.");
        if (!element.TryGetProperty("windows", out var windows) || windows.ValueKind != JsonValueKind.Object)
            return entries;
        foreach (var item in windows.EnumerateObject())
        {
            try
            {
                DfuiWindowPlacementOptions.ValidateKey(item.Name);
                if (item.Value.Deserialize<DfuiWindowPlacement>(JsonOptions) is { NormalBounds.IsValid: true } value)
                    entries[item.Name] = value;
            }
            catch (Exception error) when (error is JsonException or ArgumentException) { }
        }
        return entries;
    }

    internal Task StopAsync(TimeSpan timeout)
    {
        lock (_gate)
        {
            _stopping = true;
            return _stop ??= StopCoreAsync(timeout);
        }
    }

    private async Task StopCoreAsync(TimeSpan timeout)
    {
        using var deadline = new CancellationTokenSource(timeout);
        try
        {
            Task? load;
            lock (_gate) load = _load;
            if (load is not null)
                await load.WaitAsync(deadline.Token).ConfigureAwait(false);
            await FlushAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            CancelOperations();
            Task? active;
            lock (_gate) active = _writer ?? _load;
            if (active is not null)
            {
                try { await active.WaitAsync(timeout).ConfigureAwait(false); }
                catch (Exception error) { logger.LogWarning(error, "A custom configuration store did not finish window placement cancellation within the shutdown deadline"); }
            }
            throw new TimeoutException("Window placement persistence exceeded the host shutdown deadline.");
        }
        finally { CancelOperations(); }
    }

    private void CancelOperations()
    {
        try { _operations.Cancel(); }
        catch (AggregateException error) { logger.LogWarning(error, "A window placement cancellation callback failed"); }
    }

    public ValueTask DisposeAsync()
    {
        lock (_gate)
        {
            _disposed = true;
            return new(_dispose ??= DisposeCoreAsync());
        }
    }

    private async Task DisposeCoreAsync()
    {
        try { await StopAsync(hostOptions.Value.ShutdownTimeout).ConfigureAwait(false); }
        catch (Exception error) { logger.LogWarning(error, "DFUI window placement disposal could not finish persistence"); }
        // A non-cooperative consumer may still own its task. Its guarded mutation is
        // cancelled, and it cannot hold a window or register another native handler.
        lock (_gate)
            if (_writer is null && _load is not { IsCompleted: false })
                _operations.Dispose();
    }

    private sealed record Layout(int Version, Dictionary<string, DfuiWindowPlacement> Windows);
}
