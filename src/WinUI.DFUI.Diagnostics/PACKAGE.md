# WinUI.DFUI.Diagnostics

Version `2.0.0`; public API baseline is Shipped.

Use `DfuiSqliteBenchmark.RunAsync()` to measure batched writes to a temporary SQLite WAL database. The diagnostic initializes and cleans up its own database directory. Use the reported row count and elapsed time to compare environments under the same benchmark settings. `ElapsedMilliseconds` measures the prepared transaction; `TotalElapsedMilliseconds` also includes initialization, database setup, disposal and cleanup on the background worker. Neither duration includes the caller’s UI scheduling delay.

```csharp
using WinUI.DFUI.Diagnostics;

var result = await DfuiSqliteBenchmark.RunAsync();
```

## Support bundles

Register `services.AddDfuiDiagnosticsBundles()` to resolve
`IDfuiDiagnosticsBundleService`. `ExportAsync` writes a bounded support ZIP on a
worker thread, with explicit overwrite, cancellation and atomic publication.
Defaults export safe framework settings and structured log metadata, omitting
account identifiers, arbitrary custom values and free-form messages. An optional
thread-safe `LogTextRedactor` can supply additional scrubbed log text.

Core's `IDfuiDiagnosticsSource` supplies optional summaries. Storage.Sqlite and
its SQLCipher variant contribute statistics and audit integrity automatically
when registered. Diagnostics does not force ordinary SQLite storage into a
SQLCipher consumer. No production database, WAL or recovery payload is copied.
See `docs/DIAGNOSTICS_BUNDLES.md` in the repository for limits and ZIP schema.
