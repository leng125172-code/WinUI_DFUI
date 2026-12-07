using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Dialogs;

namespace WinUI.DFUI.Gallery.Samples;

internal sealed record GalleryDiagnosticsOutcome(DfuiDialogStatus Status, DfuiDiagnosticsBundleResult? Bundle);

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
