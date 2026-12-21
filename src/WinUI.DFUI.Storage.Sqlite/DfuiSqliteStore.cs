// ============================================================================
// 文件名称 / File Name   : DfuiSqliteStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteStore 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteStore.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStore 的数据边界。
//                          Coordinates data exchanged with SqliteStore in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteStore : IDfuiSqliteStore, IDfuiTelemetryStore, IDfuiAuditStore
{
    private sealed record ConnectionTuning(int BusyTimeout, int CacheSize, long MmapSize);
    private sealed record AppliedConnectionTuning(ConnectionTuning Tuning, bool FullAuditSync);

    private static readonly ConditionalWeakTable<SQLitePCL.sqlite3, AppliedConnectionTuning> TunedHandles = new();
    private readonly DfuiSqliteOptions _options;
    private readonly IServiceProvider _services;
    private readonly SqliteEncryptionRegistration? _encryption;
    private string? _cipherPassword;
    internal bool TelemetryEnabled { get; }
    internal bool AuditEnabled { get; }
    private bool _auditHashChainEnabled;
    private readonly IDfuiSqliteMigration[] _migrations;
    private readonly ILogger<DfuiSqliteStore> _logger;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly object _queueLock = new();
    private readonly Queue<QueuedWrite> _telemetryQueue = new();
    private readonly Queue<QueuedWrite> _retainedQueue = new();
    private readonly Queue<WriteCommand> _preHostCommands = new();
    private readonly Channel<byte> _writeSignal = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true
    });
    private long _nextSequence;
    private long _droppedTelemetry;
    private bool _queueClosed;
    private bool _hostedWriterStarted;
    private Task? _preHostWriter;
    private readonly string _directory;
    private readonly string _dbPath;
    private readonly string _connectionString;
    private readonly string _externalConnectionString;
    private readonly ConnectionTuning _tuning;
    private bool _initialized;
    private string _journalMode = "wal";
    private long _totalBatches;
    private long _totalQueuedRows;
    private double _lastFlushMs;

    /// <summary>
    /// 为 DfuiSqliteStore 绑定本次使用的依赖与初始条件（storageOptions, sqliteOptions, hostOptions, migrations）。
    /// <para>Initializes DfuiSqliteStore with the supplied storageOptions, sqliteOptions, hostOptions, migrations context.</para>
    /// </summary>
    /// <param name="storageOptions">本次调用的 storageOptions 输入，按 IOptions&lt;DfuiStorageOptions&gt; 约定处理。 / IOptions&lt;DfuiStorageOptions&gt; input for storage options in this operation.</param>
    /// <param name="sqliteOptions">本次调用的 sqliteOptions 输入，按 IOptions&lt;DfuiSqliteOptions&gt; 约定处理。 / IOptions&lt;DfuiSqliteOptions&gt; input for sqlite options in this operation.</param>
    /// <param name="hostOptions">传给 ResolveApplicationDataDirectory 的 IOptions&lt;DfuiHostOptions&gt; 输入。 / IOptions&lt;DfuiHostOptions&gt; input to ResolveApplicationDataDirectory.</param>
    /// <param name="migrations">本次处理使用的 migrations 集合，调用期间保持内容稳定。 / Input sequence for migrations. Keep it stable during the call.</param>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="telemetry">用于初始化 TelemetryEnabled 的 SqliteTelemetryModule? 值。省略时为 <c>null</c>。 / SqliteTelemetryModule? value used to initialize TelemetryEnabled. Defaults to <c>null</c>.</param>
    /// <param name="audit">用于初始化 AuditEnabled 的 SqliteAuditModule? 值。省略时为 <c>null</c>。 / SqliteAuditModule? value used to initialize AuditEnabled. Defaults to <c>null</c>.</param>
    /// <param name="encryption">用于初始化 Pooling 的 SqliteEncryptionRegistration? 值。省略时为 <c>null</c>。 / SqliteEncryptionRegistration? value used to initialize Pooling. Defaults to <c>null</c>.</param>
    public DfuiSqliteStore(
        IOptions<DfuiStorageOptions> storageOptions,
        IOptions<DfuiSqliteOptions> sqliteOptions,
        IOptions<DfuiHostOptions> hostOptions,
        IEnumerable<IDfuiSqliteMigration> migrations,
        IServiceProvider services,
        ILogger<DfuiSqliteStore> logger,
        SqliteTelemetryModule? telemetry = null,
        SqliteAuditModule? audit = null,
        SqliteEncryptionRegistration? encryption = null)
    {
        _options = sqliteOptions.Value;
        _services = services;
        _encryption = encryption;
        TelemetryEnabled = telemetry is not null;
        AuditEnabled = audit is not null;
        _migrations = migrations.OrderBy(m => m.Version).ToArray();
        _logger = logger;
        _directory = storageOptions.Value.ResolveApplicationDataDirectory(hostOptions.Value);
        _dbPath = Path.Combine(_directory, _options.DatabaseFileName);
        _tuning = new ConnectionTuning(
            Math.Max(1, _options.SqliteBusyTimeoutMs),
            Math.Max(1024, _options.SqliteCacheSizeKiB),
            Math.Max(0, _options.SqliteMmapSizeBytes));
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            // An unkeyed connection string cannot safely partition pools by password.
            Pooling = encryption is null,
            DefaultTimeout = (int)Math.Ceiling(_tuning.BusyTimeout / 1_000d)
        };
        _connectionString = connection.ToString();
        connection.Pooling = false;
        _externalConnectionString = connection.ToString();
    }

    /// <summary>
    /// 由当前实例的 <c>_dbPath</c> 计算，读取时以 DfuiSqliteStore 的状态为准。
    /// <para>Derived from <c>_dbPath</c> in the current DfuiSqliteStore context.</para>
    /// </summary>
    public string DatabasePath => _dbPath;
    /// <summary>
    /// 供 DfuiSqliteStore 核对 Is Initialized 的当前观测值，并发更新后应重新读取。
    /// <para>Observed is initialized in DfuiSqliteStore. Read again after concurrent updates.</para>
    /// </summary>
    public bool IsInitialized => Volatile.Read(ref _initialized);
    /// <summary>
    /// 供 DfuiSqliteStore 核对 Dropped Telemetry Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed dropped telemetry count in DfuiSqliteStore. Read again after concurrent updates.</para>
    /// </summary>
    public long DroppedTelemetryCount => Interlocked.Read(ref _droppedTelemetry);
    internal string DeadLetterPath => Path.Combine(_directory, "dfui-deadletter.jsonl");
    internal bool ProtectAuditRecovery => _encryption is not null;

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Initialize，调用方需要观察异步结果及异常。
    /// <para>Coordinates initialize in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);
        return IsInitialized
            ? Task.CompletedTask
            : Task.Run(() => InitializeCoreAsync(cancellationToken), cancellationToken);
    }

    private async Task InitializeCoreAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (Volatile.Read(ref _initialized))
            return;

        await _initLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
                return;

            var duplicate = _migrations.GroupBy(migration => migration.Version).FirstOrDefault(group => group.Count() > 1);
            if (duplicate is not null)
                throw new InvalidOperationException($"Duplicate DFUI SQLite migration version {duplicate.Key}: {string.Join(", ", duplicate.Select(migration => migration.Name))}");

            ConfigureCipher();
            Directory.CreateDirectory(_directory);
            using var conn = await OpenConnectionInternalAsync(cancellationToken).ConfigureAwait(false);

            using (var pragmaCmd = conn.CreateCommand())
            {
                // Fresh workbench databases support bounded incremental space reclamation.
                // An existing database keeps its existing page format and reuses the freed pages.
                pragmaCmd.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' LIMIT 1;";
                if (await pragmaCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is null)
                {
                    pragmaCmd.CommandText = "PRAGMA auto_vacuum=INCREMENTAL;";
                    await pragmaCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                }

                pragmaCmd.CommandText = "PRAGMA journal_mode = WAL;";
                var mode = (await pragmaCmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false))?.ToString();
                if (!string.IsNullOrWhiteSpace(mode))
                    _journalMode = mode.ToLowerInvariant();
            }

            using (var createMig = conn.CreateCommand())
            {
                createMig.CommandText = """
                    CREATE TABLE IF NOT EXISTS _dfui_migrations (
                        version INTEGER PRIMARY KEY,
                        name TEXT NOT NULL,
                        applied_utc_ms INTEGER NOT NULL
                    );
                    """;
                await createMig.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await EnsureBuiltInModulesAsync(conn, cancellationToken).ConfigureAwait(false);

            var applied = new HashSet<int>();
            using (var readMig = conn.CreateCommand())
            {
                readMig.CommandText = "SELECT version FROM _dfui_migrations;";
                using var reader = await readMig.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    applied.Add(reader.GetInt32(0));
            }

            foreach (var migration in _migrations)
            {
                if (applied.Contains(migration.Version))
                    continue;

                using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    await migration.ApplyAsync(conn, tx, cancellationToken).ConfigureAwait(false);
                    using var insertMig = conn.CreateCommand();
                    insertMig.Transaction = tx;
                    insertMig.CommandText = "INSERT INTO _dfui_migrations (version, name, applied_utc_ms) VALUES ($v, $n, $ts);";
                    insertMig.Parameters.AddWithValue("$v", migration.Version);
                    insertMig.Parameters.AddWithValue("$n", migration.Name);
                    insertMig.Parameters.AddWithValue("$ts", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                    await insertMig.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                    applied.Add(migration.Version);
                    _logger.LogInformation("Applied DFUI SQLite migration v{Version} ({Name})", migration.Version, migration.Name);
                }
                catch
                {
                    await tx.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
                    throw;
                }
            }

            Volatile.Write(ref _initialized, true);
            _logger.LogInformation("DFUI SQLite initialized at {Path} (journal_mode={Mode})", _dbPath, _journalMode);
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task EnsureBuiltInModulesAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        if (!TelemetryEnabled && !AuditEnabled)
            return;

        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        if (TelemetryEnabled)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS dfui_telemetry_log (
                    id INTEGER PRIMARY KEY,
                    ts_utc_ms INTEGER NOT NULL,
                    station_code TEXT NOT NULL,
                    metric_name TEXT NOT NULL,
                    metric_value REAL NOT NULL,
                    unit TEXT NOT NULL,
                    status TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS idx_dfui_telemetry_station_ts
                    ON dfui_telemetry_log (station_code, ts_utc_ms DESC);
                CREATE INDEX IF NOT EXISTS idx_dfui_telemetry_ts
                    ON dfui_telemetry_log (ts_utc_ms DESC);
                """;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        if (AuditEnabled)
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS dfui_audit_log (
                    id INTEGER PRIMARY KEY,
                    ts_utc_ms INTEGER NOT NULL,
                    account TEXT NOT NULL,
                    role TEXT NOT NULL,
                    action TEXT NOT NULL,
                    target TEXT NOT NULL,
                    detail TEXT NOT NULL
                );
                CREATE INDEX IF NOT EXISTS idx_dfui_audit_ts
                    ON dfui_audit_log (ts_utc_ms DESC);
                CREATE TABLE IF NOT EXISTS _dfui_audit_delivery (event_id TEXT PRIMARY KEY);
                """;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            _auditHashChainEnabled = await DfuiAuditIntegrity.EnsureAsync(connection, transaction,
                _options.EnableAuditHashChain, cancellationToken).ConfigureAwait(false);
        }
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中执行 Open Connection，等待 InitializeCoreAsync 返回后再继续后续处理。
    /// <para>Coordinates open connection in DfuiSqliteStore, awaiting InitializeCoreAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 OpenConnectionAsync 的处理结果。 / Await for the result of open connection.</returns>
    public Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken = default) =>
        Task.Run(async () =>
        {
            if (!IsInitialized)
                await InitializeCoreAsync(cancellationToken).ConfigureAwait(false);
            return await OpenConnectionInternalAsync(cancellationToken, external: true).ConfigureAwait(false);
        }, cancellationToken);

    private void ConfigureCipher()
    {
#if DFUI_SQLCIPHER
        if (_encryption is null)
            throw new InvalidOperationException("Register a SQLCipher password source with AddDfuiSqliteEncryption before opening the database.");
#endif
        if (_encryption is null)
            return;

        using var probe = new SqliteConnection("Data Source=:memory:;Pooling=False");
        probe.Open();
        using var command = probe.CreateCommand();
        command.CommandText = "PRAGMA cipher_version;";
        if (command.ExecuteScalar() is not string { Length: > 0 })
            throw new InvalidOperationException("Encryption requires the SQLCipher provider. Use WinUI.DFUI.Storage.Sqlite.SqlCipher.");

        string password;
        try { password = _encryption.GetPassword(_services); }
        catch (Exception error)
        {
            throw new InvalidOperationException($"The SQLCipher password source failed ({error.GetType().Name}).");
        }
        if (string.IsNullOrWhiteSpace(password) || password.Contains('\0'))
            throw new InvalidOperationException("The SQLCipher password source must supply a nonempty passphrase without NUL characters.");
        _cipherPassword = password;
    }

    private async Task<SqliteConnection> OpenConnectionCoreAsync(CancellationToken cancellationToken, bool fullAuditSync = false)
    {
        if (!IsInitialized)
            await InitializeCoreAsync(cancellationToken).ConfigureAwait(false);
        return await OpenConnectionInternalAsync(cancellationToken, fullAuditSync: fullAuditSync).ConfigureAwait(false);
    }

    private async Task<SqliteConnection> OpenConnectionInternalAsync(
        CancellationToken cancellationToken, bool external = false, bool fullAuditSync = false)
    {
        var conn = new SqliteConnection(external ? _externalConnectionString : _connectionString);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            if (_cipherPassword is { } password)
                ApplyCipherKey(conn, password);
            var handle = conn.Handle!;
            TunedHandles.TryGetValue(handle, out var applied);
            bool applyConnectionTuning = applied?.Tuning != _tuning;
            if (applyConnectionTuning || applied?.FullAuditSync != fullAuditSync)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = fullAuditSync ? "PRAGMA synchronous = FULL;" : "PRAGMA synchronous = NORMAL;";
                if (applyConnectionTuning)
                {
                    cmd.CommandText += $"""

                        PRAGMA busy_timeout = {_tuning.BusyTimeout};
                        PRAGMA temp_store = MEMORY;
                        PRAGMA foreign_keys = ON;
                        PRAGMA cache_size = -{_tuning.CacheSize};
                        PRAGMA mmap_size = {_tuning.MmapSize};
                        PRAGMA wal_autocheckpoint = 1000;
                        """;
                }
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                if (!external)
                    TunedHandles.AddOrUpdate(handle, new(_tuning, fullAuditSync));
            }
            return conn;
        }
        catch
        {
            conn.Dispose();
            throw;
        }
    }

    private static void ApplyCipherKey(SqliteConnection connection, string password)
    {
        // Keep the password out of ConnectionString, including connections returned to callers.
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT quote($password);";
        command.Parameters.AddWithValue("$password", password);
        string quoted = (string)command.ExecuteScalar()!;
        command.Parameters.Clear();
        command.CommandText = "PRAGMA key = " + quoted;
        command.ExecuteNonQuery();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master;";
        command.ExecuteScalar();
    }

    /// <summary>
    /// 将工作交给队列所有者，接纳结果不能证明后续处理已经完成。
    /// <para>Hands work to the queue owner. Admission alone does not establish execution.</para>
    /// </summary>
    /// <typeparam name="T">约束 EnqueueAsync 所用的 T 类型。 / Type used for the T contract in EnqueueAsync.</typeparam>
    /// <param name="record">本次调用的 record 输入，按 T 约定处理。 / T input for record in this operation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 EnqueueAsync 的处理结果。 / Await for the result of enqueue.</returns>
    public ValueTask<bool> EnqueueAsync<T>(T record, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var writer = _services.GetRequiredService<IDfuiBatchWriter<T>>();
        return ValueTask.FromResult(Enqueue(QueuedWrite.ForRegistered(new QueuedBatch<T>(writer, record))));
    }

    /// <summary>
    /// DfuiSqliteStore 处理 Enqueue Telemetry 时使用 Enqueue，结果受本次调用上下文约束。
    /// <para>Uses Enqueue in the DfuiSqliteStore path for enqueue telemetry.</para>
    /// </summary>
    /// <param name="stationCode">传给 EnqueueTelemetry 的 string 输入。 / string input to EnqueueTelemetry.</param>
    /// <param name="metricName">传给 EnqueueTelemetry 的 string 输入。 / string input to EnqueueTelemetry.</param>
    /// <param name="metricValue">传给 EnqueueTelemetry 的 double 输入。 / double input to EnqueueTelemetry.</param>
    /// <param name="unit">传给 EnqueueTelemetry 的 string 输入。省略时为 <c>""</c>。 / string input to EnqueueTelemetry. Defaults to <c>""</c>.</param>
    /// <param name="status">本次调用的 status 输入，按 string 约定处理。省略时为 <c>"OK"</c>。 / string input for status in this operation. Defaults to <c>"OK"</c>.</param>
    /// <param name="timestampUtc">用于跨时区比较事件先后的 UTC 时间。省略时为 <c>null</c>。 / UTC event time for ordering records across time zones. Defaults to <c>null</c>.</param>
    /// <returns>满足 EnqueueTelemetry 判定条件时为真。 / True when the enqueue telemetry condition holds.</returns>
    public bool EnqueueTelemetry(string stationCode, string metricName, double metricValue, string unit = "", string status = "OK", DateTimeOffset? timestampUtc = null) =>
        Enqueue(QueuedWrite.ForTelemetry(new TelemetryPayload(
            (timestampUtc ?? DateTimeOffset.UtcNow).ToUnixTimeMilliseconds(),
            stationCode, metricName, metricValue, unit, status)));

    /// <summary>
    /// DfuiSqliteStore 处理 Enqueue Audit 时使用 Enqueue，结果受本次调用上下文约束。
    /// <para>Uses Enqueue in the DfuiSqliteStore path for enqueue audit.</para>
    /// </summary>
    /// <param name="account">用于身份匹配的账号标识，显示名称不能替代该值。不可为空。 / Account identity used for matching independently of the display name. Required.</param>
    /// <param name="role">本次调用的 role 输入，按 string 约定处理。不可为空。 / string input for role in this operation. Required.</param>
    /// <param name="action">传给 LogError 的 string 输入。不可为空。 / string input to LogError. Required.</param>
    /// <param name="target">本次调用的 target 输入，按 string 约定处理。不可为空。 / string input for target in this operation. Required.</param>
    /// <param name="detail">本次调用的 detail 输入，按 string 约定处理。不可为空。省略时为 <c>""</c>。 / string input for detail in this operation. Required. Defaults to <c>""</c>.</param>
    /// <param name="timestampUtc">用于跨时区比较事件先后的 UTC 时间。省略时为 <c>null</c>。 / UTC event time for ordering records across time zones. Defaults to <c>null</c>.</param>
    /// <returns>满足 EnqueueAudit 判定条件时为真。 / True when the enqueue audit condition holds.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public bool EnqueueAudit(string account, string role, string action, string target, string detail = "", DateTimeOffset? timestampUtc = null)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(role);
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(detail);
        if (Enqueue(QueuedWrite.ForAudit(new AuditPayload(Guid.NewGuid(),
            (timestampUtc ?? DateTimeOffset.UtcNow).ToUnixTimeMilliseconds(), account, role, action, target, detail))))
            return true;

        _logger.LogError("DFUI audit enqueue rejected for action {Action}. The writer has stopped.", action);
        return false;
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中执行 Flush，等待 InitializeAsync 返回后再继续后续处理。
    /// <para>Coordinates flush in DfuiSqliteStore, awaiting InitializeAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!Enqueue(QueuedWrite.ForFlush(barrier))</c>。 / Rejected when a guard holds, including <c>!Enqueue(QueuedWrite.ForFlush(barrier))</c>.</exception>
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await InitializeAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        var barrier = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!Enqueue(QueuedWrite.ForFlush(barrier)))
            throw new InvalidOperationException("The DFUI SQLite writer is no longer accepting flush requests.");
        await barrier.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private bool Enqueue(QueuedWrite item)
    {
        lock (_queueLock)
        {
            if (_queueClosed)
                return false;

            if (!_hostedWriterStarted && item.Command is { } command)
            {
                _preHostCommands.Enqueue(command);
                _preHostWriter ??= Task.Run(DrainPreHostCommandsAsync);
                return true;
            }

            item = item with { Sequence = ++_nextSequence };
            if (item.Telemetry is not null)
            {
                if (_telemetryQueue.Count >= Math.Max(1, _options.WriteQueueCapacity))
                {
                    _telemetryQueue.Dequeue();
                    Interlocked.Increment(ref _droppedTelemetry);
                }
                _telemetryQueue.Enqueue(item);
            }
            else
            {
                _retainedQueue.Enqueue(item);
            }

            _writeSignal.Writer.TryWrite(0);
            return true;
        }
    }

    internal Task BeginHostedWrites()
    {
        lock (_queueLock)
        {
            _hostedWriterStarted = true;
            return _preHostWriter ?? Task.CompletedTask;
        }
    }

    private async Task DrainPreHostCommandsAsync()
    {
        while (true)
        {
            WriteCommand? command;
            lock (_queueLock)
            {
                if (!_preHostCommands.TryDequeue(out command))
                {
                    _preHostWriter = null;
                    return;
                }
            }

            await command.RunAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    internal ValueTask<bool> WaitForWritesAsync(CancellationToken cancellationToken) =>
        _writeSignal.Reader.WaitToReadAsync(cancellationToken);

    internal void AcknowledgeWakeup() => _writeSignal.Reader.TryRead(out _);

    internal bool TryTakeWrite(out QueuedWrite item)
    {
        lock (_queueLock)
        {
            if (_telemetryQueue.TryPeek(out var telemetry) &&
                (!_retainedQueue.TryPeek(out var audit) || telemetry.Sequence < audit.Sequence))
                return _telemetryQueue.TryDequeue(out item);
            return _retainedQueue.TryDequeue(out item);
        }
    }

    internal void SignalPendingWrites()
    {
        lock (_queueLock)
        {
            if (_telemetryQueue.Count != 0 || _retainedQueue.Count != 0)
                _writeSignal.Writer.TryWrite(0);
            else if (_queueClosed)
                _writeSignal.Writer.TryComplete();
        }
    }

    internal void CompleteQueue()
    {
        lock (_queueLock)
        {
            _queueClosed = true;
            // Wake a reader waiting to coalesce a partial batch during shutdown.
            _writeSignal.Writer.TryWrite(0);
        }
        SignalPendingWrites();
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Set Cache，调用方需要观察异步结果及异常。
    /// <para>Coordinates set cache in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 SetCacheCoreAsync 的 string 输入。 / string input to SetCacheCoreAsync.</param>
    /// <param name="valueJson">传给 SetCacheCoreAsync 的 string 输入。 / string input to SetCacheCoreAsync.</param>
    /// <param name="timeToLive">本次处理的 timeToLive 字节区间，不得超出可用长度。省略时为 <c>null</c>。 / Byte range for time to live, bounded by the available length. Defaults to <c>null</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task SetCacheAsync(string key, string valueJson, TimeSpan? timeToLive = null, CancellationToken cancellationToken = default) =>
        QueueCommandAsync(token => SetCacheCoreAsync(key, valueJson, timeToLive, token), cancellationToken);

    private async Task QueueCommandAsync(Func<CancellationToken, Task> execute, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var command = new WriteCommand(execute, cancellationToken);
        using var cancellation = cancellationToken.UnsafeRegister(static state => ((WriteCommand)state!).CancelPending(), command);
        if (!Enqueue(QueuedWrite.ForCommand(command)))
            throw new InvalidOperationException("The DFUI SQLite writer is no longer accepting write commands.");
        await command.Completion.ConfigureAwait(false);
    }

    private async Task SetCacheCoreAsync(string key, string valueJson, TimeSpan? timeToLive, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        object expires = timeToLive is { } ttl ? nowMs + (long)ttl.TotalMilliseconds : DBNull.Value;

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                INSERT INTO dfui_kv_cache (key, value_json, updated_utc_ms, expires_utc_ms)
                VALUES ($k, $v, $u, $e)
                ON CONFLICT(key) DO UPDATE SET value_json = excluded.value_json, updated_utc_ms = excluded.updated_utc_ms, expires_utc_ms = excluded.expires_utc_ms;
                """;
            cmd.Parameters.AddWithValue("$k", key);
            cmd.Parameters.AddWithValue("$v", valueJson);
            cmd.Parameters.AddWithValue("$u", nowMs);
            cmd.Parameters.AddWithValue("$e", expires);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Get Cache，调用方需要观察异步结果及异常。
    /// <para>Coordinates get cache in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="key">传给 GetCacheCoreAsync 的 string 输入。 / string input to GetCacheCoreAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 GetCacheAsync 的处理结果。 / Await for the result of get cache.</returns>
    public Task<string?> GetCacheAsync(string key, CancellationToken cancellationToken = default) =>
        Task.Run(() => GetCacheCoreAsync(key, cancellationToken), cancellationToken);

    private async Task<string?> GetCacheCoreAsync(string key, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        long nowMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT value_json, expires_utc_ms FROM dfui_kv_cache WHERE key = $k LIMIT 1;";
        cmd.Parameters.AddWithValue("$k", key);
        using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            return null;
        if (!reader.IsDBNull(1) && reader.GetInt64(1) <= nowMs)
            return null;
        return reader.GetString(0);
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Query Recent Telemetry，调用方需要观察异步结果及异常。
    /// <para>Coordinates query recent telemetry in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="stationCode">传给 QueryRecentTelemetryCoreAsync 的 string? 输入。省略时为 <c>null</c>。 / string? input to QueryRecentTelemetryCoreAsync. Defaults to <c>null</c>.</param>
    /// <param name="limit">传给 QueryRecentTelemetryCoreAsync 的 int 输入。省略时为 <c>50</c>。 / int input to QueryRecentTelemetryCoreAsync. Defaults to <c>50</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 QueryRecentTelemetryAsync 的处理结果。 / Await for the result of query recent telemetry.</returns>
    public Task<IReadOnlyList<DfuiTelemetryRecord>> QueryRecentTelemetryAsync(string? stationCode = null, int limit = 50, CancellationToken cancellationToken = default) =>
        Task.Run(() => QueryRecentTelemetryCoreAsync(stationCode, limit, cancellationToken), cancellationToken);

    private async Task<IReadOnlyList<DfuiTelemetryRecord>> QueryRecentTelemetryCoreAsync(string? stationCode, int limit, CancellationToken cancellationToken)
    {
        int take = Math.Clamp(limit, 1, 10_000);
        using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        if (string.IsNullOrWhiteSpace(stationCode))
        {
            cmd.CommandText = "SELECT id, ts_utc_ms, station_code, metric_name, metric_value, unit, status FROM dfui_telemetry_log ORDER BY ts_utc_ms DESC, id DESC LIMIT $n;";
        }
        else
        {
            cmd.CommandText = "SELECT id, ts_utc_ms, station_code, metric_name, metric_value, unit, status FROM dfui_telemetry_log WHERE station_code = $s ORDER BY ts_utc_ms DESC, id DESC LIMIT $n;";
            cmd.Parameters.AddWithValue("$s", stationCode);
        }
        cmd.Parameters.AddWithValue("$n", take);

        var rows = new List<DfuiTelemetryRecord>(Math.Min(take, 128));
        using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new DfuiTelemetryRecord(
                reader.GetInt64(0),
                DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(1)),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDouble(4),
                reader.GetString(5),
                reader.GetString(6)));
        }
        return rows;
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Query Recent Audit，调用方需要观察异步结果及异常。
    /// <para>Coordinates query recent audit in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="limit">传给 QueryRecentAuditCoreAsync 的 int 输入。省略时为 <c>50</c>。 / int input to QueryRecentAuditCoreAsync. Defaults to <c>50</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 QueryRecentAuditAsync 的处理结果。 / Await for the result of query recent audit.</returns>
    public Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditAsync(int limit = 50, CancellationToken cancellationToken = default) =>
        Task.Run(() => QueryRecentAuditCoreAsync(limit, cancellationToken), cancellationToken);

    private async Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditCoreAsync(int limit, CancellationToken cancellationToken)
    {
        int take = Math.Clamp(limit, 1, 5_000);
        using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT id, ts_utc_ms, account, role, action, target, detail FROM dfui_audit_log ORDER BY ts_utc_ms DESC, id DESC LIMIT $n;";
        cmd.Parameters.AddWithValue("$n", take);

        var rows = new List<DfuiAuditRecord>(Math.Min(take, 128));
        using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(new DfuiAuditRecord(
                reader.GetInt64(0),
                DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(1)),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6)));
        }
        return rows;
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中执行 Verify Integrity，等待 OpenConnectionCoreAsync 返回后再继续后续处理。
    /// <para>Coordinates verify integrity in DfuiSqliteStore, awaiting OpenConnectionCoreAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 VerifyIntegrityAsync 的处理结果。 / Await for the result of verify integrity.</returns>
    public Task<DfuiAuditIntegrityReport> VerifyIntegrityAsync(CancellationToken cancellationToken = default) =>
        Task.Run(async () =>
        {
            using var connection = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            return _auditHashChainEnabled
                ? DfuiAuditIntegrity.Verify(connection, cancellationToken)
                : new DfuiAuditIntegrityReport(false, null, 0, null, null, false);
        }, cancellationToken);

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Get Stats，调用方需要观察异步结果及异常。
    /// <para>Coordinates get stats in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 GetStatsAsync 的处理结果。 / Await for the result of get stats.</returns>
    public Task<DfuiSqliteStats> GetStatsAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => GetStatsCoreAsync(cancellationToken), cancellationToken);

    private async Task<DfuiSqliteStats> GetStatsCoreAsync(CancellationToken cancellationToken)
    {
        using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
        long telemetryCount = 0;
        long auditCount = 0;
        using (var cmd = conn.CreateCommand())
        {
            string telemetry = TelemetryEnabled ? "(SELECT COUNT(*) FROM dfui_telemetry_log)" : "0";
            string audit = AuditEnabled ? "(SELECT COUNT(*) FROM dfui_audit_log)" : "0";
            cmd.CommandText = $"SELECT {telemetry}, {audit};";
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                telemetryCount = reader.GetInt64(0);
                auditCount = reader.GetInt64(1);
            }
        }

        long fileBytes = File.Exists(_dbPath) ? new FileInfo(_dbPath).Length : 0;
        string walPath = _dbPath + "-wal";
        if (File.Exists(walPath))
            fileBytes += new FileInfo(walPath).Length;

        return new DfuiSqliteStats(
            _dbPath,
            fileBytes,
            _journalMode,
            telemetryCount,
            auditCount,
            Interlocked.Read(ref _totalBatches),
            Interlocked.Read(ref _totalQueuedRows),
            Volatile.Read(ref _lastFlushMs))
        {
            DroppedTelemetryCount = DroppedTelemetryCount
        };
    }

    internal async Task<int> PruneTelemetryBatchAsync(long cutoffUnixMilliseconds, CancellationToken cancellationToken)
    {
        const int batchSize = 4_096;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var connection = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            using var command = connection.CreateCommand();
            command.CommandText = """
                DELETE FROM dfui_telemetry_log WHERE id IN (
                    SELECT id FROM dfui_telemetry_log WHERE ts_utc_ms < $cutoff ORDER BY ts_utc_ms LIMIT $count
                );
                """;
            command.Parameters.AddWithValue("$cutoff", cutoffUnixMilliseconds);
            command.Parameters.AddWithValue("$count", batchSize);
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    internal async Task ReclaimTelemetryPagesAsync(CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var connection = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA incremental_vacuum(64);";
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>
    /// 在 DfuiSqliteStore 中调度 Checkpoint，调用方需要观察异步结果及异常。
    /// <para>Coordinates checkpoint in DfuiSqliteStore. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    public Task CheckpointAsync(CancellationToken cancellationToken = default) =>
        QueueCommandAsync(CheckpointCoreAsync, cancellationToken);

    private async Task CheckpointCoreAsync(CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var conn = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);";
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    internal async Task CommitBatchAsync(IReadOnlyList<QueuedWrite> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0)
            return;

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var watch = Stopwatch.StartNew();
            // WAL synchronizes every FULL commit. Use it for both queued and replayed audit rows.
            bool containsAudit = batch.Any(static item => item.Audit is not null);
            using var conn = await OpenConnectionCoreAsync(cancellationToken, fullAuditSync: containsAudit).ConfigureAwait(false);
            using var tx = (SqliteTransaction)await conn.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            SqliteCommand? telemetryCmd = null;
            SqliteParameter? tTs = null, tStation = null, tMetric = null, tVal = null, tUnit = null, tStatus = null;
            SqliteCommand? auditCmd = null;
            SqliteCommand? auditDelivery = null;
            SqliteParameter? eventId = null;
            SqliteParameter? aTs = null, aAcct = null, aRole = null, aAct = null, aTarget = null, aDetail = null;
            SqliteParameter? aId = null, aPrevious = null, aHash = null;
            long lastAuditId = 0;
            string previousHash = DfuiAuditIntegrity.Genesis;

            int written = 0;
            try
            {
                foreach (var item in batch)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (item.Telemetry is { } tel)
                    {
                        if (telemetryCmd is null)
                        {
                            telemetryCmd = conn.CreateCommand();
                            telemetryCmd.Transaction = tx;
                            telemetryCmd.CommandText = "INSERT INTO dfui_telemetry_log (ts_utc_ms, station_code, metric_name, metric_value, unit, status) VALUES ($ts,$s,$m,$v,$u,$st);";
                            tTs = telemetryCmd.Parameters.Add("$ts", SqliteType.Integer);
                            tStation = telemetryCmd.Parameters.Add("$s", SqliteType.Text);
                            tMetric = telemetryCmd.Parameters.Add("$m", SqliteType.Text);
                            tVal = telemetryCmd.Parameters.Add("$v", SqliteType.Real);
                            tUnit = telemetryCmd.Parameters.Add("$u", SqliteType.Text);
                            tStatus = telemetryCmd.Parameters.Add("$st", SqliteType.Text);
                            telemetryCmd.Prepare();
                        }
                        tTs!.Value = tel.TsUtcMs;
                        tStation!.Value = tel.StationCode;
                        tMetric!.Value = tel.MetricName;
                        tVal!.Value = tel.MetricValue;
                        tUnit!.Value = tel.Unit;
                        tStatus!.Value = tel.Status;
                        telemetryCmd.ExecuteNonQuery();
                    }
                    else if (item.Audit is { } aud)
                    {
                        if (auditCmd is null)
                        {
                            auditDelivery = conn.CreateCommand();
                            auditDelivery.Transaction = tx;
                            auditDelivery.CommandText = "INSERT OR IGNORE INTO _dfui_audit_delivery(event_id) VALUES ($id);";
                            eventId = auditDelivery.Parameters.Add("$id", SqliteType.Text);
                            auditDelivery.Prepare();
                            auditCmd = conn.CreateCommand();
                            auditCmd.Transaction = tx;
                            if (_auditHashChainEnabled)
                            {
                                (lastAuditId, previousHash) = DfuiAuditIntegrity.ReadTail(conn, tx);
                                auditCmd.CommandText = """
                                    INSERT INTO dfui_audit_log (id, ts_utc_ms, account, role, action, target, detail, prev_hash, row_hash)
                                    VALUES ($id,$ts,$ac,$r,$act,$tg,$d,$previous,$hash);
                                    """;
                                aId = auditCmd.Parameters.Add("$id", SqliteType.Integer);
                                aPrevious = auditCmd.Parameters.Add("$previous", SqliteType.Text);
                                aHash = auditCmd.Parameters.Add("$hash", SqliteType.Text);
                            }
                            else
                            {
                                auditCmd.CommandText = "INSERT INTO dfui_audit_log (ts_utc_ms, account, role, action, target, detail) VALUES ($ts,$ac,$r,$act,$tg,$d);";
                            }
                            aTs = auditCmd.Parameters.Add("$ts", SqliteType.Integer);
                            aAcct = auditCmd.Parameters.Add("$ac", SqliteType.Text);
                            aRole = auditCmd.Parameters.Add("$r", SqliteType.Text);
                            aAct = auditCmd.Parameters.Add("$act", SqliteType.Text);
                            aTarget = auditCmd.Parameters.Add("$tg", SqliteType.Text);
                            aDetail = auditCmd.Parameters.Add("$d", SqliteType.Text);
                            auditCmd.Prepare();
                        }
                        if (aud.EventId != Guid.Empty)
                        {
                            eventId!.Value = aud.EventId.ToString("N");
                            if (auditDelivery!.ExecuteNonQuery() == 0)
                                continue;
                        }
                        aTs!.Value = aud.TsUtcMs;
                        aAcct!.Value = aud.Account;
                        aRole!.Value = aud.Role;
                        aAct!.Value = aud.Action;
                        aTarget!.Value = aud.Target;
                        aDetail!.Value = aud.Detail;
                        if (_auditHashChainEnabled)
                        {
                            lastAuditId = checked(lastAuditId + 1);
                            aPrevious!.Value = previousHash;
                            previousHash = DfuiAuditIntegrity.Hash(lastAuditId, previousHash, aud);
                            aId!.Value = lastAuditId;
                            aHash!.Value = previousHash;
                        }
                        if (auditCmd.ExecuteNonQuery() != 1)
                            throw new AuditInsertRejectedException();
                    }
                    written++;
                }

                await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
                watch.Stop();
                Interlocked.Increment(ref _totalBatches);
                Interlocked.Add(ref _totalQueuedRows, written);
                Volatile.Write(ref _lastFlushMs, watch.Elapsed.TotalMilliseconds);
            }
            finally
            {
                telemetryCmd?.Dispose();
                auditCmd?.Dispose();
                auditDelivery?.Dispose();
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    internal async Task CommitRegisteredBatchesAsync(IReadOnlyList<QueuedWrite> batch, CancellationToken cancellationToken)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var watch = Stopwatch.StartNew();
            using var connection = await OpenConnectionCoreAsync(cancellationToken).ConfigureAwait(false);
            using var transaction = connection.BeginTransaction();

            for (int offset = 0; offset < batch.Count;)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var first = batch[offset].Registered!;
                int end = offset + 1;
                while (end < batch.Count && ReferenceEquals(batch[end].Registered!.WriterIdentity, first.WriterIdentity)
                    && batch[end].Registered!.GetType() == first.GetType())
                {
                    end++;
                }
                await first.WriteAsync(connection, transaction, batch, offset, end - offset, cancellationToken).ConfigureAwait(false);
                offset = end;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            Interlocked.Increment(ref _totalBatches);
            Interlocked.Add(ref _totalQueuedRows, batch.Count);
            Volatile.Write(ref _lastFlushMs, watch.Elapsed.TotalMilliseconds);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    internal interface IQueuedBatch
    {
        /// <summary>
        /// 供 IQueuedBatch 处理SQLite 读写与事务时使用的 WriterIdentity，按 object 契约传递。
        /// <para>Carries writer identity as object for SQLite access and transactions in IQueuedBatch.</para>
        /// </summary>
        object WriterIdentity { get; }
        /// <summary>
        /// 在 IQueuedBatch 中调度 Write，调用方需要观察异步结果及异常。
        /// <para>Coordinates write in IQueuedBatch. Observe completion and failures through the returned operation.</para>
        /// </summary>
        /// <param name="connection">传给 WriteAsync 的 SqliteConnection 输入。 / SqliteConnection input to WriteAsync.</param>
        /// <param name="transaction">传给 WriteAsync 的 SqliteTransaction 输入。 / SqliteTransaction input to WriteAsync.</param>
        /// <param name="batch">本次处理使用的 batch 集合，调用期间保持内容稳定。 / Input sequence for batch. Keep it stable during the call.</param>
        /// <param name="offset">本次调用的 offset 输入，按 int 约定处理。 / int input for offset in this operation.</param>
        /// <param name="count">本次操作涉及的元素数量。 / Number of elements included in the operation.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        Task WriteAsync(SqliteConnection connection, SqliteTransaction transaction,
            IReadOnlyList<QueuedWrite> batch, int offset, int count, CancellationToken cancellationToken);
    }

    private sealed class QueuedBatch<T>(IDfuiBatchWriter<T> writer, T item) : IQueuedBatch
    {
        /// <summary>
        /// 由当前实例的 <c>writer</c> 计算，读取时以 QueuedBatch 的状态为准。
        /// <para>Derived from <c>writer</c> in the current QueuedBatch context.</para>
        /// </summary>
        public object WriterIdentity => writer;
        private T Item => item;

        /// <inheritdoc />
        /// <remarks>
        /// 在 QueuedBatch 中调度 Write，调用方需要观察异步结果及异常。
        /// <para>Coordinates write in QueuedBatch. Observe completion and failures through the returned operation.</para>
        /// </remarks>
        public Task WriteAsync(SqliteConnection connection, SqliteTransaction transaction,
            IReadOnlyList<QueuedWrite> batch, int offset, int count, CancellationToken cancellationToken)
        {
            var records = new T[count];
            for (int index = 0; index < count; index++)
                records[index] = ((QueuedBatch<T>)batch[offset + index].Registered!).Item;
            return writer.WriteAsync(connection, transaction, records, cancellationToken);
        }
    }

    internal sealed record TelemetryPayload(long TsUtcMs, string StationCode, string MetricName, double MetricValue, string Unit, string Status);
    internal sealed record AuditPayload(Guid EventId, long TsUtcMs, string Account, string Role, string Action, string Target, string Detail);

    internal sealed class AuditInsertRejectedException() : IOException("SQLite did not insert the audit record.");

    internal sealed class WriteCommand(Func<CancellationToken, Task> execute, CancellationToken callerToken)
    {
        private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _claimed;

        /// <summary>
        /// 供所有者观察最终结果，不能用任务已创建来推断成功。
        /// <para>Lets the owner observe the final outcome independently of task creation.</para>
        /// </summary>
        public Task Completion => _completion.Task;

        /// <summary>
        /// WriteCommand 处理 Cancel Pending 时使用 Exchange，结果受本次调用上下文约束。
        /// <para>Uses Exchange in the WriteCommand path for cancel pending.</para>
        /// </summary>
        public void CancelPending()
        {
            if (Interlocked.Exchange(ref _claimed, 1) == 0)
                _completion.TrySetCanceled(callerToken);
        }

        /// <summary>
        /// 为 WriteCommand 约定 Fail 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the fail operation for SQLite access and transactions within WriteCommand.</para>
        /// </summary>
        /// <param name="error">传给 TrySetException 的 Exception 输入。 / Exception input to TrySetException.</param>
        public void Fail(Exception error) => _completion.TrySetException(error);

        /// <summary>
        /// 在 WriteCommand 中执行 Run，等待 execute 返回后再继续后续处理。
        /// <para>Coordinates run in WriteCommand, awaiting execute before continuing.</para>
        /// </summary>
        /// <param name="writerToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public async Task RunAsync(CancellationToken writerToken)
        {
            if (Interlocked.Exchange(ref _claimed, 1) != 0)
                return;

            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(callerToken, writerToken);
            try
            {
                cancellation.Token.ThrowIfCancellationRequested();
                await execute(cancellation.Token).ConfigureAwait(false);
                _completion.TrySetResult();
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                _completion.TrySetCanceled(callerToken.IsCancellationRequested ? callerToken : writerToken);
            }
            catch (Exception error)
            {
                Fail(error);
            }
        }
    }

    internal readonly record struct QueuedWrite
    {
        /// <summary>
        /// 供同一来源的记录排序使用，不能跨独立会话推定先后关系。
        /// <para>Orders records within one source without imposing order across unrelated sessions.</para>
        /// </summary>
        public long Sequence { get; init; }
        /// <summary>
        /// 供 QueuedWrite 处理SQLite 读写与事务时使用的 Telemetry，按 TelemetryPayload? 契约传递。
        /// <para>Carries telemetry as TelemetryPayload? for SQLite access and transactions in QueuedWrite.</para>
        /// </summary>
        public TelemetryPayload? Telemetry { get; init; }
        /// <summary>
        /// 供 QueuedWrite 处理SQLite 读写与事务时使用的 Audit，按 AuditPayload? 契约传递。
        /// <para>Carries audit as AuditPayload? for SQLite access and transactions in QueuedWrite.</para>
        /// </summary>
        public AuditPayload? Audit { get; init; }
        /// <summary>
        /// 供 QueuedWrite 处理SQLite 读写与事务时使用的 Registered，按 IQueuedBatch? 契约传递。
        /// <para>Carries registered as IQueuedBatch? for SQLite access and transactions in QueuedWrite.</para>
        /// </summary>
        public IQueuedBatch? Registered { get; init; }
        /// <summary>
        /// 供等待方观察 QueuedWrite 的 Flush Barrier 时点，避免依赖固定延时。
        /// <para>Lets callers observe the Flush Barrier milestone in QueuedWrite without relying on fixed delays.</para>
        /// </summary>
        public TaskCompletionSource? FlushBarrier { get; init; }
        /// <summary>
        /// 将 QueuedWrite 的 Command 操作交给命令处理，执行前核对可用状态。
        /// <para>Routes Command through the command bound to QueuedWrite. Check availability before invocation.</para>
        /// </summary>
        public WriteCommand? Command { get; init; }

        /// <summary>
        /// 为 QueuedWrite 约定 For Telemetry 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the for telemetry operation for SQLite access and transactions within QueuedWrite.</para>
        /// </summary>
        /// <param name="payload">本次处理的数据，按调用约定解释。 / Data interpreted in the context of this operation.</param>
        /// <returns>供调用方继续处理的 QueuedWrite 结果。 / QueuedWrite result for the caller of for telemetry.</returns>
        public static QueuedWrite ForTelemetry(TelemetryPayload payload) => new() { Telemetry = payload };
        /// <summary>
        /// 为 QueuedWrite 约定 For Audit 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the for audit operation for SQLite access and transactions within QueuedWrite.</para>
        /// </summary>
        /// <param name="payload">本次处理的数据，按调用约定解释。 / Data interpreted in the context of this operation.</param>
        /// <returns>供调用方继续处理的 QueuedWrite 结果。 / QueuedWrite result for the caller of for audit.</returns>
        public static QueuedWrite ForAudit(AuditPayload payload) => new() { Audit = payload };
        /// <summary>
        /// 为 QueuedWrite 约定 For Registered 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the for registered operation for SQLite access and transactions within QueuedWrite.</para>
        /// </summary>
        /// <param name="record">用于初始化 Registered 的 IQueuedBatch 值。 / IQueuedBatch value used to initialize Registered.</param>
        /// <returns>供调用方继续处理的 QueuedWrite 结果。 / QueuedWrite result for the caller of for registered.</returns>
        public static QueuedWrite ForRegistered(IQueuedBatch record) => new() { Registered = record };
        /// <summary>
        /// 为 QueuedWrite 约定 For Flush 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the for flush operation for SQLite access and transactions within QueuedWrite.</para>
        /// </summary>
        /// <param name="barrier">用于初始化 FlushBarrier 的 TaskCompletionSource 值。 / TaskCompletionSource value used to initialize FlushBarrier.</param>
        /// <returns>供调用方继续处理的 QueuedWrite 结果。 / QueuedWrite result for the caller of for flush.</returns>
        public static QueuedWrite ForFlush(TaskCompletionSource barrier) => new() { FlushBarrier = barrier };
        /// <summary>
        /// 为 QueuedWrite 约定 For Command 的调用边界，依据SQLite 读写与事务的当前状态处理。
        /// <para>Defines the for command operation for SQLite access and transactions within QueuedWrite.</para>
        /// </summary>
        /// <param name="command">用于初始化 Command 的 WriteCommand 值。 / WriteCommand value used to initialize Command.</param>
        /// <returns>供调用方继续处理的 QueuedWrite 结果。 / QueuedWrite result for the caller of for command.</returns>
        public static QueuedWrite ForCommand(WriteCommand command) => new() { Command = command };
    }
}
