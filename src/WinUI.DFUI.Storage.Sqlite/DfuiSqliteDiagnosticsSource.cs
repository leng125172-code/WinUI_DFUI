using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteDiagnosticsSource(IDfuiSqliteStore store, IServiceProvider services) : IDfuiDiagnosticsSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string Name => "sqlite";
    public async Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!store.IsInitialized) return JsonSerializer.SerializeToElement(new { status = "not_started" });
        var stats = await store.GetStatsAsync(cancellationToken).ConfigureAwait(false);
        var audits = services.GetService<IDfuiAuditStore>();
        DfuiAuditIntegrityReport? integrity = null;
        string auditStatus = audits is null ? "not_registered" : "unavailable";
        if (audits is not null)
            try
            {
                integrity = await audits.VerifyIntegrityAsync(cancellationToken).ConfigureAwait(false);
                auditStatus = !integrity.Enabled ? "disabled" : integrity.IsValid == true ? "valid" : integrity.IsValid == false ? "invalid" : "unavailable";
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception) { }
        return JsonSerializer.SerializeToElement(new { status = auditStatus is "unavailable" or "invalid" ? "partial" : "collected", consistency = "independent_live_queries",
            stats.FileSizeBytes, stats.JournalMode, stats.TelemetryRowCount, stats.AuditRowCount, stats.TotalBatchesCommitted,
            stats.TotalQueuedRowsWritten, stats.LastFlushMilliseconds, stats.DroppedTelemetryCount,
            auditModuleRegistered = audits is not null, auditStatus, auditIntegrity = integrity }, JsonOptions);
    }
}
