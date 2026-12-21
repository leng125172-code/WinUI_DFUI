// ============================================================================
// 文件名称 / File Name   : DfuiSqliteReAuthAuditSink.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteReAuthAuditSink 中的身份验证和会话权限。
//                          Handles identity and session permissions in SqliteReAuthAuditSink.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteReAuthAuditSink 的数据边界。
//                          Coordinates data exchanged with SqliteReAuthAuditSink in Storage.
// 关键约束 / Constraints : 身份验证与操作授权分开判定，界面可见性不能替代权限检查。
//                          Check authorization separately from sign-in and control visibility.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteReAuthAuditSink(IDfuiAuditStore audit, IDfuiSqliteStore sqlite) : IDfuiReAuthAuditSink
{
    /// <summary>
    /// 在 DfuiSqliteReAuthAuditSink 中执行 Record，等待 FlushAsync 返回后再继续后续处理。
    /// <para>Coordinates record in DfuiSqliteReAuthAuditSink, awaiting FlushAsync before continuing.</para>
    /// </summary>
    /// <param name="record">传给 Serialize 的 DfuiReAuthAuditRecord 输入。 / DfuiReAuthAuditRecord input to Serialize.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 RecordAsync 所要求的操作。 / The current state prevents completion of record async.</exception>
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
