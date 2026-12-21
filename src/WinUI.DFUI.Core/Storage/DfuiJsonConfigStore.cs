// ============================================================================
// 文件名称 / File Name   : DfuiJsonConfigStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiConfigStore.cs 拆分 / Extracted from IDfuiConfigStore.cs
// 功能说明 / Description : 为 IDfuiConfigStore 提供 InvalidOperationException, ReadStartupSnapshot, TryReadAsync 操作，调用范围由 DfuiJsonConfigStore 限定。
//                          Provides InvalidOperationException, ReadStartupSnapshot, TryReadAsync operations for IDfuiConfigStore through DfuiJsonConfigStore.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 ConfigStore 的数据边界。
//                          Coordinates data exchanged with ConfigStore in Storage.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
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

    /// <summary>
    /// 为 DfuiJsonConfigStore 绑定本次使用的依赖与初始条件（storageOptions, hostOptions, migrations, dispatcher）。
    /// <para>Initializes DfuiJsonConfigStore with the supplied storageOptions, hostOptions, migrations, dispatcher context.</para>
    /// </summary>
    /// <param name="storageOptions">本次调用的 storageOptions 输入，按 IOptions&lt;DfuiStorageOptions&gt; 约定处理。 / IOptions&lt;DfuiStorageOptions&gt; input for storage options in this operation.</param>
    /// <param name="hostOptions">用于初始化 ThemeMode 的 IOptions&lt;DfuiHostOptions&gt; 值。 / IOptions&lt;DfuiHostOptions&gt; value used to initialize ThemeMode.</param>
    /// <param name="migrations">本次处理使用的 migrations 集合，调用期间保持内容稳定。 / Input sequence for migrations. Keep it stable during the call.</param>
    /// <param name="dispatcher">把界面更新投递到控件所属线程，关闭期间需处理投递失败。 / Dispatches UI updates to the owning thread. Handle rejection during shutdown.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="configuration">本次调用的 configuration 输入，按 DfuiPreferencesConfiguration? 约定处理。省略时为 <c>null</c>。 / DfuiPreferencesConfiguration? input for configuration in this operation. Defaults to <c>null</c>.</param>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>_migrations[index].FromVersion != FrameworkSchemaVersion + index</c>。 / Rejected when a guard holds, including <c>_migrations[index].FromVersion != FrameworkSchemaVersion + index</c>.</exception>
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

    /// <summary>
    /// 由当前实例的 <c>_filePath</c> 计算，读取时以 DfuiJsonConfigStore 的状态为准。
    /// <para>Derived from <c>_filePath</c> in the current DfuiJsonConfigStore context.</para>
    /// </summary>
    public string FilePath => _filePath;
    /// <summary>
    /// 由当前实例的 <c>Snapshot.ToEditable()</c> 计算，读取时以 DfuiJsonConfigStore 的状态为准。
    /// <para>Derived from <c>Snapshot.ToEditable()</c> in the current DfuiJsonConfigStore context.</para>
    /// </summary>
    public DfuiAppSettings Current => Snapshot.ToEditable();
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    public DfuiAppSettingsSnapshot Snapshot => Volatile.Read(ref _current);
    /// <summary>
    /// 在 DfuiJsonConfigStore 的 Settings Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies DfuiJsonConfigStore subscribers of Settings Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    public event EventHandler<DfuiAppSettings>? SettingsChanged;

    internal bool StartupSnapshotRead { get; private set; }

    /// <summary>
    /// DfuiJsonConfigStore 处理 Read Startup Snapshot 时使用 Read，结果受本次调用上下文约束。
    /// <para>Uses Read in the DfuiJsonConfigStore path for read startup snapshot.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiAppSettingsSnapshot 结果。 / DfuiAppSettingsSnapshot result for the caller of read startup snapshot.</returns>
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

    /// <summary>
    /// 在 DfuiJsonConfigStore 中执行 Load，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates load in DfuiJsonConfigStore, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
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

    /// <summary>
    /// 在 DfuiJsonConfigStore 中执行 Save，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates save in DfuiJsonConfigStore, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <summary>
    /// 在 DfuiJsonConfigStore 中执行 Update，等待 WaitAsync 返回后再继续后续处理。
    /// <para>Coordinates update in DfuiJsonConfigStore, awaiting WaitAsync before continuing.</para>
    /// </summary>
    /// <param name="mutate">本次调用使用的 mutate 委托，由调用方提供。不可为空。 / Caller-provided delegate for mutate. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>editable.AdditionalProperties?.Keys.FirstOrDefault(ReservedPropertyNames.Contains) is { } reserved</c>。 / Rejected when a guard holds, including <c>editable.AdditionalProperties?.Keys.FirstOrDefault(ReservedPropertyNames.Contains) is { } reserved</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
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
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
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

    /// <summary>
    /// DfuiJsonConfigStore 处理 Get Section 时使用 ThrowIfNullOrWhiteSpace，结果受本次调用上下文约束。
    /// <para>Uses ThrowIfNullOrWhiteSpace in the DfuiJsonConfigStore path for get section.</para>
    /// </summary>
    /// <typeparam name="T">约束 GetSection 所用的 T 类型。 / Type used for the T contract in GetSection.</typeparam>
    /// <param name="key">传给 LogWarning 的 string 输入。不可为空。 / string input to LogWarning. Required.</param>
    /// <param name="defaultValue">找不到有效配置项时由调用方指定的回退值。 / Caller-provided fallback when no usable setting is found.</param>
    /// <returns>供调用方继续处理的 T 结果。 / T result for the caller of get section.</returns>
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

    /// <summary>
    /// 在 DfuiJsonConfigStore 中调度 Set Section，调用方需要观察异步结果及异常。
    /// <para>Coordinates set section in DfuiJsonConfigStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <typeparam name="T">约束 SetSectionAsync 所用的 T 类型。 / Type used for the T contract in SetSectionAsync.</typeparam>
    /// <param name="key">传给 UpdateAsync 的 string 输入。不可为空。 / string input to UpdateAsync. Required.</param>
    /// <param name="value">传给 SerializeToElement 的 T 输入。 / T input to SerializeToElement.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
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

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => _gate.Dispose();
}
