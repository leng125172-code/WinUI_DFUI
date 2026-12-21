// ============================================================================
// 文件名称 / File Name   : GalleryDiagnosticsSample.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Samples 中组织 GalleryDiagnosticsSample 的诊断材料与导出。
//                          Coordinates diagnostic records and export for GalleryDiagnosticsSample in Samples.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryDiagnosticsSample。
//                          Map view data and interaction results to GalleryDiagnosticsSample.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Gallery.Samples;

internal static class GalleryDiagnosticsSample
{
    // Call on the owning UI thread; captureContext must sample UI values before Busy starts its worker.
    internal static async Task<GalleryDiagnosticsOutcome> ExportAsync(IDfuiDialogWindow window,
        IDfuiDiagnosticsBundleService diagnostics, Func<DfuiDiagnosticsContext> captureContext,
        string title, string message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var picked = await window.PickAsync(new()
        {
            Kind = DfuiFilePickerKind.SaveFilePath, Extensions = [".zip"],
            SuggestedFileName = "dfui-gallery-support.zip", FileTypeDescription = "ZIP"
        }, cancellationToken);
        if (picked.Status != DfuiDialogStatus.Accepted) return new(picked.Status, null);
        cancellationToken.ThrowIfCancellationRequested();
        if (picked.Paths.Count != 1 || !Path.IsPathFullyQualified(picked.Paths[0])
            || !string.Equals(Path.GetExtension(picked.Paths[0]), ".zip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The picker must return one absolute ZIP path.");

        var context = captureContext();
        DfuiDiagnosticsBundleResult? committed = null;
        try
        {
            var status = await window.RunBusyAsync(new() { Title = title, Message = message }, async token =>
            {
                committed = await diagnostics.ExportAsync(picked.Paths[0], context,
                    overwrite: true, cancellationToken: token).ConfigureAwait(false);
            }, cancellationToken);
            if (status == DfuiDialogStatus.Accepted && committed is null)
                throw new InvalidOperationException("The export completed without a bundle receipt.");
            return new(status, committed);
        }
        catch (OperationCanceledException) when (committed is not null)
        {
            // The receipt follows the file commit point. Late cancellation cannot retract that ZIP.
            return new(DfuiDialogStatus.Dismissed, committed);
        }
    }
}
