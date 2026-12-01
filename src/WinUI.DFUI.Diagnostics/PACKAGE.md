# WinUI.DFUI.Diagnostics

Use `DfuiSqliteBenchmark.RunAsync()` to measure batched writes to a temporary SQLite WAL database. The diagnostic initializes and cleans up its own database directory. Use the reported row count and elapsed time to compare environments under the same benchmark settings.

```csharp
using WinUI.DFUI.Diagnostics;

var result = await DfuiSqliteBenchmark.RunAsync();
```
