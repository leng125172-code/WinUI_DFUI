// ============================================================================
// 文件名称 / File Name   : DfuiSqliteDiagnosticsSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteDiagnosticsSource 中的诊断材料与导出。
//                          Handles diagnostic records and export in SqliteDiagnosticsSource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteDiagnosticsSource 的数据边界。
//                          Coordinates data exchanged with SqliteDiagnosticsSource in Storage.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WinUI.DFUI.Diagnostics;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteDiagnosticsSource(IDfuiSqliteStore store, IServiceProvider services) : IDfuiDiagnosticsSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    /// <summary>
    /// 供 DfuiSqliteDiagnosticsSource 处理诊断材料与导出时使用的 Name，按 string 契约传递。
    /// <para>Carries name as string for diagnostic records and export in DfuiSqliteDiagnosticsSource.</para>
    /// </summary>
    public string Name => "sqlite";
    /// <summary>
    /// 在 DfuiSqliteDiagnosticsSource 中执行 Capture，等待 GetStatsAsync 返回后再继续后续处理。
    /// <para>Coordinates capture in DfuiSqliteDiagnosticsSource, awaiting GetStatsAsync before continuing.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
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
