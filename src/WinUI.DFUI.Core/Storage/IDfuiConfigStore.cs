using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Storage;

/// <summary>
/// Persisted framework &amp; application preferences stored atomically in JSON.
/// </summary>
public sealed class DfuiAppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public DfuiThemeMode ThemeMode { get; set; } = DfuiThemeMode.Light;
    public string AccentColorHex { get; set; } = "#FFFFF044";
    public bool IsNavigationRailPinned { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LastSignedInAccount { get; set; }
    public Dictionary<string, JsonElement> CustomSections { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    [JsonExtensionData]
    public Dictionary<string, JsonElement> AdditionalProperties { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    internal DfuiAppSettingsSnapshot ToSnapshot() => new(
        SchemaVersion, ThemeMode, AccentColorHex, IsNavigationRailPinned, LastSignedInAccount,
        Freeze(CustomSections), Freeze(AdditionalProperties));

    private static ImmutableDictionary<string, JsonElement> Freeze(Dictionary<string, JsonElement>? source)
    {
        var target = ImmutableDictionary.CreateBuilder<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (source is not null)
            foreach (var entry in source)
                target[entry.Key] = entry.Value.Clone();
        return target.ToImmutable();
    }

    public Color ParseAccentColor(Color fallback) => TryParseHex(AccentColorHex, out var color) ? color : fallback;

    public static string ToHex(Color color) => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    public static bool TryParseHex(string? hex, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex))
            return false;
        string raw = hex.Trim().TrimStart('#');
        if (raw.Length == 6)
            raw = "FF" + raw;
        if (raw.Length != 8 || !uint.TryParse(raw, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint argb))
            return false;
        color = Color.FromArgb(
            (byte)((argb >> 24) & 0xFF),
            (byte)((argb >> 16) & 0xFF),
            (byte)((argb >> 8) & 0xFF),
            (byte)(argb & 0xFF));
        return true;
    }
}

/// <summary>Immutable, thread-safe view of one committed preferences revision.</summary>
public sealed record DfuiAppSettingsSnapshot(
    int SchemaVersion,
    DfuiThemeMode ThemeMode,
    string AccentColorHex,
    bool IsNavigationRailPinned,
    string? LastSignedInAccount,
    ImmutableDictionary<string, JsonElement> CustomSections,
    ImmutableDictionary<string, JsonElement> AdditionalProperties)
{
    internal DfuiAppSettings ToEditable() => new()
    {
        SchemaVersion = SchemaVersion,
        ThemeMode = ThemeMode,
        AccentColorHex = AccentColorHex,
        IsNavigationRailPinned = IsNavigationRailPinned,
        LastSignedInAccount = LastSignedInAccount,
        CustomSections = new Dictionary<string, JsonElement>(CustomSections, StringComparer.OrdinalIgnoreCase),
        AdditionalProperties = new Dictionary<string, JsonElement>(AdditionalProperties, StringComparer.OrdinalIgnoreCase)
    };
}

/// <summary>Upgrades a persisted JSON document by one schema version before binding typed settings.</summary>
public interface IDfuiConfigMigration
{
    int FromVersion { get; }
    void Apply(JsonObject settings);
}

/// <summary>
/// Crash-safe, atomic local JSON configuration store for DFUI framework settings and consumer app sections.
/// </summary>
public interface IDfuiConfigStore
{
    string FilePath { get; }
    /// <summary>Returns a detached copy for consumers of the existing mutable API.</summary>
    DfuiAppSettings Current { get; }
    DfuiAppSettingsSnapshot Snapshot => Current.ToSnapshot();
    /// <summary>
    /// Returns committed preferences before the first window and theme resources are created.
    /// The default uses <see cref="Snapshot"/> for existing custom stores. Persistent custom
    /// stores may synchronously load and commit their startup snapshot here; do not wait on
    /// work that requires the calling UI thread or raise UI notifications before attachment.
    /// Called once by each host lifecycle when automatic preferences are enabled.
    /// </summary>
    DfuiAppSettingsSnapshot ReadStartupSnapshot() => Snapshot;
    event EventHandler<DfuiAppSettings>? SettingsChanged;

    Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default);
    T GetSection<T>(string key, T defaultValue);
    Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default);
}

internal sealed class DfuiJsonConfigStore : IDfuiConfigStore, IDisposable
{
    private const int FrameworkSchemaVersion = 1;
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        Converters = { new JsonStringEnumConverter<DfuiThemeMode>() }
    };
    private static readonly HashSet<string> ReservedPropertyNames = SerializerOptions
        .GetTypeInfo(typeof(DfuiAppSettings)).Properties
        .Where(property => !property.IsExtensionData)
        .Select(property => property.Name)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ILogger<DfuiJsonConfigStore> _logger;
    private readonly IDfuiDispatcher _dispatcher;
    private readonly string _directory;
    private readonly string _filePath;
    private readonly string _backupPath;
    private readonly DfuiStorageOptions _storage;
    private readonly DfuiPreferencesConfiguration? _configuration;
    private readonly IDfuiConfigMigration[] _migrations;
    private readonly int _schemaVersion;
    private DfuiAppSettingsSnapshot _current;
    private bool _loaded;

    public DfuiJsonConfigStore(
        IOptions<DfuiStorageOptions> storageOptions,
        IOptions<DfuiHostOptions> hostOptions,
        IEnumerable<IDfuiConfigMigration> migrations,
        IDfuiDispatcher dispatcher,
        ILogger<DfuiJsonConfigStore> logger,
        DfuiPreferencesConfiguration? configuration = null)
    {
        _logger = logger;
        _dispatcher = dispatcher;
        _storage = storageOptions.Value;
        _configuration = configuration;
        _directory = _storage.ResolveApplicationDataDirectory(hostOptions.Value);
        _filePath = Path.Combine(_directory, _storage.ConfigFileName);
        _backupPath = _filePath + ".bak";
        _migrations = migrations.OrderBy(migration => migration.FromVersion).ToArray();
        for (int index = 0; index < _migrations.Length; index++)
        {
            if (_migrations[index].FromVersion != FrameworkSchemaVersion + index)
                throw new InvalidOperationException("DFUI config migrations must be unique and contiguous from version 1.");
        }
        _schemaVersion = FrameworkSchemaVersion + _migrations.Length;
        _current = new DfuiAppSettings
        {
            SchemaVersion = _schemaVersion,
            ThemeMode = hostOptions.Value.DefaultTheme,
            AccentColorHex = DfuiAppSettings.ToHex(hostOptions.Value.AccentColor ?? DfuiAccentPresets.SignalYellow)
        }.ToSnapshot();
    }

    public string FilePath => _filePath;
    public DfuiAppSettings Current => Snapshot.ToEditable();
    public DfuiAppSettingsSnapshot Snapshot => Volatile.Read(ref _current);
    public event EventHandler<DfuiAppSettings>? SettingsChanged;

    internal bool StartupSnapshotRead { get; private set; }

    public DfuiAppSettingsSnapshot ReadStartupSnapshot()
    {
        // Async window launch already loaded preferences away from the UI thread.
        // Do not synchronously reopen the same files when initializing theme resources.
        if (StartupSnapshotRead || Volatile.Read(ref _loaded))
        {
            StartupSnapshotRead = true;
            return Snapshot;
        }
        var source = TryReadAsync(_filePath, CancellationToken.None).GetAwaiter().GetResult()
            ?? TryReadAsync(_backupPath, CancellationToken.None).GetAwaiter().GetResult();
        if (source is not null)
            Volatile.Write(ref _current, source.Snapshot);
        StartupSnapshotRead = true;
        if (_configuration?.SetSnapshot(Snapshot) == true)
            NotifyConfigurationChanged();
        return Snapshot;
    }

    internal async Task WaitForPendingWritesAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        _gate.Release();
    }

    public async Task<DfuiAppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        DfuiAppSettingsSnapshot snapshot;
        bool reload;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _loaded = false;
            await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
            snapshot = Snapshot;
            reload = _configuration?.SetSnapshot(snapshot) == true;
        }
        finally
        {
            _gate.Release();
        }
        if (reload)
            NotifyConfigurationChanged();
        return snapshot.ToEditable();
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        bool reload;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
            await WriteAtomicAsync(_filePath, _backupPath, Snapshot, cancellationToken).ConfigureAwait(false);
            reload = _configuration?.SetSnapshot(Snapshot) == true;
        }
        finally
        {
            _gate.Release();
        }
        if (reload)
            NotifyConfigurationChanged();
    }

    public async Task UpdateAsync(Action<DfuiAppSettings> mutate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mutate);
        DfuiAppSettingsSnapshot snapshot;
        bool reload;
        bool changed;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
            var before = Snapshot;
            // Writable options bind against this revision while the store serializes competing edits.
            reload = _configuration?.SetSnapshot(before) == true;
            var editable = before.ToEditable();
            mutate(editable);
            if (editable.AdditionalProperties?.Keys.FirstOrDefault(ReservedPropertyNames.Contains) is { } reserved)
                throw new ArgumentException($"'{reserved}' is a DFUI preference. Set the corresponding property instead of AdditionalProperties.", nameof(mutate));
            snapshot = Normalize(editable);
            changed = !Equivalent(before, snapshot);
            if (changed)
            {
                await WriteAtomicAsync(_filePath, _backupPath, snapshot, cancellationToken).ConfigureAwait(false);
                Volatile.Write(ref _current, snapshot);
            }
            reload |= _configuration?.SetSnapshot(Snapshot) == true;
        }
        finally
        {
            _gate.Release();
        }

        if (reload)
            NotifyConfigurationChanged();
        if (!changed)
            return;
        if (_dispatcher.IsAttached && !_dispatcher.HasThreadAccess)
            await _dispatcher.EnqueueAsync(() => NotifySettingsChanged(snapshot)).ConfigureAwait(false);
        else
            NotifySettingsChanged(snapshot);
    }

    private void NotifyConfigurationChanged()
    {
        try { _configuration?.NotifyChanged(); }
        catch (Exception error) { _logger.LogError(error, "DFUI options reload subscriber failed"); }
    }

    public T GetSection<T>(string key, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (Snapshot.CustomSections.TryGetValue(key, out var element))
        {
            try
            {
                var value = element.Deserialize<T>(SerializerOptions);
                if (value is not null)
                    return value;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize DFUI config section {Key}", key);
            }
        }
        return defaultValue;
    }

    public Task SetSectionAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        var element = JsonSerializer.SerializeToElement(value, SerializerOptions);
        return UpdateAsync(settings => settings.CustomSections[key] = element, cancellationToken);
    }

    private async Task EnsureLoadedAsync(CancellationToken token)
    {
        if (_loaded)
            return;

        var primary = await TryReadAsync(_filePath, token).ConfigureAwait(false);
        bool rewritePrimary = primary is null || primary.NeedsRewrite;
        bool rotateBackup = primary is { NeedsRewrite: true, ScrubbedAccount: false };
        ConfigRead? backup = null;
        // Validate a backup that will survive the load before replacing the primary.
        if (primary is null || (!_storage.RememberLastSignedInAccount && !rotateBackup))
            backup = await TryReadAsync(_backupPath, token).ConfigureAwait(false);
        if (primary is null && backup is not null)
            _logger.LogWarning("Recovered DFUI configuration from backup file {BackupPath}", _backupPath);

        var snapshot = (primary ?? backup)?.Snapshot ?? Snapshot;
        if (backup is { ScrubbedAccount: true })
            await WriteAtomicAsync(_backupPath, null, backup.Snapshot, token).ConfigureAwait(false);
        if (rewritePrimary)
            await WriteAtomicAsync(_filePath, rotateBackup ? _backupPath : null, snapshot, token).ConfigureAwait(false);

        Volatile.Write(ref _current, snapshot);
        _loaded = true;
    }

    private sealed record ConfigRead(DfuiAppSettingsSnapshot Snapshot, bool NeedsRewrite, bool ScrubbedAccount);

    private async Task<ConfigRead?> TryReadAsync(string path, CancellationToken token)
    {
        if (!File.Exists(path))
            return null;

        JsonDocument document;
        try
        {
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
            await using var file = stream.ConfigureAwait(false);
            document = await JsonDocument.ParseAsync(stream, cancellationToken: token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            _logger.LogWarning(error, "Unable to read DFUI configuration from {Path}", path);
            return null;
        }

        using (document)
            return ReadDocument(document.RootElement, path, token);
    }

    private ConfigRead? ReadDocument(JsonElement root, string path, CancellationToken token)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            _logger.LogWarning("DFUI configuration in {Path} must be a JSON object", path);
            return null;
        }
        JsonProperty? version = null;
        bool hasStoredAccount = false;
        foreach (var property in root.EnumerateObject())
        {
            hasStoredAccount |= property.Name.Equals("lastSignedInAccount", StringComparison.OrdinalIgnoreCase);
            if (!property.Name.Equals("schemaVersion", StringComparison.OrdinalIgnoreCase))
                continue;
            if (version is not null)
                throw new InvalidDataException($"DFUI configuration at {path} contains multiple schemaVersion properties.");
            version = property;
        }

        int originalVersion = 0;
        if (version is { } marker && (marker.Value.ValueKind != JsonValueKind.Number
            || !marker.Value.TryGetInt32(out originalVersion) || originalVersion < 0))
        {
            _logger.LogWarning("Invalid DFUI schemaVersion in {Path}", path);
            return null;
        }

        if (originalVersion > _schemaVersion)
            throw new InvalidDataException($"DFUI configuration schema {originalVersion} at {path} exceeds supported version {_schemaVersion}.");

        var settings = JsonObject.Create(root)!;
        if (version is { } original)
            settings.Remove(original.Name);
        // Schema 0 is the original file format. Its fields already have the version 1 names.
        int firstVersion = Math.Max(originalVersion, FrameworkSchemaVersion);
        for (int current = firstVersion; current < _schemaVersion; current++)
        {
            token.ThrowIfCancellationRequested();
            _migrations[current - FrameworkSchemaVersion].Apply(settings);
            settings["schemaVersion"] = current + 1;
        }
        settings["schemaVersion"] = _schemaVersion;
        DfuiAppSettings? config;
        try
        {
            config = settings.Deserialize<DfuiAppSettings>(SerializerOptions);
        }
        catch (JsonException error)
        {
            if (firstVersion < _schemaVersion)
                throw new InvalidDataException(
                    $"DFUI configuration migration at {path} from schema {originalVersion} to {_schemaVersion} produced invalid settings.", error);
            _logger.LogWarning(error, "DFUI configuration values in {Path} are invalid", path);
            return null;
        }
        if (config is null)
            return null;

        bool scrubbed = !_storage.RememberLastSignedInAccount && (hasStoredAccount || config.LastSignedInAccount is not null);
        return new ConfigRead(Normalize(config), scrubbed || originalVersion != _schemaVersion, scrubbed);
    }

    private DfuiAppSettingsSnapshot Normalize(DfuiAppSettings settings)
    {
        settings.SchemaVersion = _schemaVersion;
        if (!_storage.RememberLastSignedInAccount)
            settings.LastSignedInAccount = null;
        return settings.ToSnapshot();
    }

    private static bool Equivalent(DfuiAppSettingsSnapshot first, DfuiAppSettingsSnapshot second) =>
        first.ThemeMode == second.ThemeMode && first.AccentColorHex == second.AccentColorHex
        && first.IsNavigationRailPinned == second.IsNavigationRailPinned
        && first.LastSignedInAccount == second.LastSignedInAccount
        && SameSections(first.CustomSections, second.CustomSections)
        && SameSections(first.AdditionalProperties, second.AdditionalProperties);

    private static bool SameSections(ImmutableDictionary<string, JsonElement> first, ImmutableDictionary<string, JsonElement> second) =>
        first.Count == second.Count && first.All(entry => second.TryGetValue(entry.Key, out var other)
            && JsonElement.DeepEquals(entry.Value, other));

    private void NotifySettingsChanged(DfuiAppSettingsSnapshot snapshot)
    {
        if (SettingsChanged is not { } handlers)
            return;
        foreach (EventHandler<DfuiAppSettings> handler in handlers.GetInvocationList())
        {
            try { handler(this, snapshot.ToEditable()); }
            catch (Exception error) { _logger.LogError(error, "DFUI settings subscriber failed"); }
        }
    }

    private async Task WriteAtomicAsync(string filePath, string? backupPath, DfuiAppSettingsSnapshot settings, CancellationToken token)
    {
        Directory.CreateDirectory(_directory);
        string tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096,
                FileOptions.Asynchronous | FileOptions.WriteThrough);
            await using (stream.ConfigureAwait(false))
            {
                await JsonSerializer.SerializeAsync(stream, settings.ToEditable(), SerializerOptions, token).ConfigureAwait(false);
                await stream.FlushAsync(token).ConfigureAwait(false);
            }

            token.ThrowIfCancellationRequested();
            if (File.Exists(filePath))
                File.Replace(tempPath, filePath, backupPath, ignoreMetadataErrors: false);
            else
                File.Move(tempPath, filePath);
        }
        finally
        {
            try { File.Delete(tempPath); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(error, "Could not remove temporary DFUI configuration file {Path}", tempPath);
            }
        }
    }

    public void Dispose() => _gate.Dispose();
}
