# WinUI.DFUI.Storage.Sqlite

Version `2.0.0`; public API baseline is Shipped.

This package connects `AddDfuiSqliteAudit()` to `IDfuiReAuthAuditSink`. Reviewer decisions retain both operator and verified reviewer identities without credentials. The adapter checks admission and awaits the SQLite flush barrier before confirming the audit; a failed commit cannot authorize the action. Repeated registration installs one adapter.

Register `builder.AddDfuiSqlite()` to use SQLite connections, migrations, the local cache and typed background writes. For the built-in data tables, add `builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit()` as needed. Host configuration and preference JSON are available without this package.

The `DfuiSqlite` configuration section overrides legacy SQLite settings in `DfuiStorage`. The database and audit replay file share the host data directory unless the host explicitly chooses a different data directory.

`IDfuiTelemetryStore` exposes the bounded telemetry buffer and automatic retention. `IDfuiAuditStore` uses a non-dropping buffer and retries database delivery. `EnqueueAudit` confirms admission to the in-memory queue. Await `IDfuiSqliteStore.FlushAsync` to confirm earlier audits committed or to observe a delivery error. Audit batches and recovery replay use SQLite `synchronous=FULL`, which synchronizes the WAL at commit. Telemetry batches use `NORMAL`. Failed SQLite delivery is retained in the replay file, and a later start replays the data once per event ID.

During recovery, SQLite can commit valid records around unreadable JSON or encrypted lines and around individual inserts rejected or skipped by SQLite. DFUI rejects lines containing invalid encoded bytes and preserves the original recovery file while any records remain unresolved. `FlushAsync` reports the recovery error, and a later restart skips event IDs already committed and removes the file once every record is resolved. New recovery records use UTF-8 by default. Appends retain the existing encoding when a BOM identifies it and isolate an incomplete final line before adding new records.

Failed batches are flushed to a temporary append journal before being added to the existing recovery file. Appending only writes the new batch. If a process stops midway, startup verifies the bytes already appended, completes the matching append, and then replays the recovery file. Preserve `dfui-deadletter.jsonl` together with `dfui-deadletter.jsonl.append` if both exist. A conflict preserves both files and faults `FlushAsync`.

When the recovery file cannot be appended, later failed batches are saved in separate `dfui-deadletter.jsonl.batch-*.jsonl` files. Preserve these files with the rest of the audit recovery data. Startup replays each batch independently, keeps damaged files available for investigation, and removes batches whose events are all committed. The SQLCipher variant applies the same Windows DPAPI protection to new records in these files.

`SetCacheAsync` completes after its cache update commits, and `CheckpointAsync` completes after SQLite runs the checkpoint. Once the host starts, the writer handles these commands after earlier queued records. Before host startup, an on-demand background worker handles cache and checkpoint commands while audit, telemetry, and custom batches wait for the hosted writer. Graceful shutdown drains admitted work and rejects new commands.

Set `DfuiSqlite:EnableAuditHashChain` to `true` to backfill existing audit records and install append-only guards. Once enabled the database keeps the chain across restarts. `IDfuiAuditStore.VerifyIntegrityAsync` checks the chain and returns its tail hash. An independent checkpoint of that hash can also reveal a complete chain rewrite or truncation.

## Configuration

| Property in `DfuiSqlite` | Default | Purpose |
| --- | --- | --- |
| `DatabaseFileName` | `dfui-local.db` | Database file inside the application's data directory |
| `SqliteBusyTimeoutMs` | `5000` | Wait for SQLite locks |
| `SqliteCacheSizeKiB` | `32768` | Connection page cache budget |
| `SqliteMmapSizeBytes` | `134217728` | Maximum SQLite memory-mapped region |
| `WriteBatchMaxSize` | `256` | Maximum number of queued writes selected for each batch |
| `WriteBatchFlushInterval` | `00:00:00.250` | Flush cadence for a batch below its size limit |
| `WriteQueueCapacity` | `16384` | Capacity of the telemetry queue |
| `TelemetryRetention` | 30 days | Age limit for telemetry. Set it to `null` to retain all telemetry |
| `TelemetryMaintenanceInterval` | 1 hour | Check for expired telemetry |
| `EnableAuditHashChain` | `false` | Enable the built-in audit chain and verify it independently |

Register each `IDfuiSqliteMigration` with `AddDfuiSqliteMigration<T>()`. Use a unique version greater than the core version `1`. Execute statements on the provided connection and assign the provided transaction to each command, so the changes and migration record commit together. `OpenConnectionAsync` opens connections in the background. Schedule subsequent SQLite commands on a worker thread when calling them from a UI window.

## Optional SQLCipher storage

Reference `WinUI.DFUI.Storage.Sqlite.SqlCipher` as the application's storage package. It provides the same .NET API with a SQLCipher native provider. Choose a single SQLite bundle for the process. For direct ADO.NET references in a SQLCipher app, use `Microsoft.Data.Sqlite.Core`.

```csharp
builder.AddDfuiSqlite();
builder.Services.AddDfuiSqliteEncryption(services =>
    services.GetRequiredService<WorkbenchSecrets>().ReadDatabasePassword());
```

`WorkbenchSecrets` represents the application's own secret provider. DFUI retrieves the passphrase during storage initialization, keeps it in memory for the active store and omits it from the returned connection string. The encrypted variant requires a passphrase. A missing or incorrect passphrase prevents startup. SQLCipher encrypts the database pages and WAL. DFUI also protects new audit recovery lines using Windows DPAPI for the current Windows user. Replay those lines under the same account profile.

For an existing plaintext database, perform a separate SQLCipher export into a new encrypted file, verify it with the supplied passphrase and then select that file through `DatabaseFileName`. Storage initialization rejects the plaintext database when a key is supplied. Values in the preference JSON retain the host's normal settings behavior. See [SQLCipher export](https://www.zetetic.net/sqlcipher/sqlcipher-api/#sqlcipher_export).

## Support export summary

`AddDfuiSqlite` registers one provider-neutral diagnostics source. With the
optional Diagnostics exporter it reports counts, write metrics and audit
integrity, without exporting database paths, raw rows, WAL or credentials.
An unstarted store stays unstarted. Audit read failure retains statistics and
reports partial availability; verification and statistics are independent live
queries. The source works with both the ordinary SQLite and SQLCipher variants.
