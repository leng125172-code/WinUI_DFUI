using System.Text.Json;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteReAuthAuditSink(IDfuiAuditStore audit, IDfuiSqliteStore sqlite) : IDfuiReAuthAuditSink
{
    public async Task RecordAsync(DfuiReAuthAuditRecord record, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!audit.EnqueueAudit(record.Operator?.Account ?? "", record.Operator?.Role.ToString() ?? "None",
            "ReAuth." + record.Status, record.Target, JsonSerializer.Serialize(record), record.TimestampUtc))
            throw new InvalidOperationException("The review audit was not admitted to storage.");
        // Admission is not persistence. A failed batch must prevent approval from reaching the caller.
        await sqlite.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
