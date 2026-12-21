// ============================================================================
// 文件名称 / File Name   : DfuiAuditIntegrity.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 AuditIntegrity 中的审计记录与完整性校验。
//                          Handles audit records and integrity checks in AuditIntegrity.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 AuditIntegrity 的数据边界。
//                          Coordinates data exchanged with AuditIntegrity in Storage.
// 关键约束 / Constraints : 保留原始记录和时间顺序，不以缺项推断成功。
//                          Preserve evidence and event order. Missing records cannot establish success.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;

namespace WinUI.DFUI.Storage;

internal static class DfuiAuditIntegrity
{
    internal static readonly string Genesis = new('0', 64);

    private const string InstallGuards = """
        CREATE TRIGGER IF NOT EXISTS dfui_audit_append_only_update
        BEFORE UPDATE ON dfui_audit_log
        BEGIN SELECT RAISE(ABORT, 'DFUI audit records are append-only'); END;
        CREATE TRIGGER IF NOT EXISTS dfui_audit_append_only_delete
        BEFORE DELETE ON dfui_audit_log
        BEGIN SELECT RAISE(ABORT, 'DFUI audit records are append-only'); END;
        CREATE TRIGGER IF NOT EXISTS dfui_audit_append_only_insert
        BEFORE INSERT ON dfui_audit_log
        WHEN NEW.id <= COALESCE((SELECT MAX(id) FROM dfui_audit_log), 0)
            OR NEW.prev_hash IS NULL OR NEW.row_hash IS NULL
            OR length(NEW.prev_hash) <> 64 OR length(NEW.row_hash) <> 64
            OR NEW.prev_hash <> COALESCE((SELECT row_hash FROM dfui_audit_log ORDER BY id DESC LIMIT 1),
                                         '0000000000000000000000000000000000000000000000000000000000000000')
        BEGIN SELECT RAISE(ABORT, 'DFUI audit rows must extend the integrity chain'); END;
        """;

    /// <summary>
    /// 在 DfuiAuditIntegrity 中执行 Ensure，等待 ExecuteScalarAsync 返回后再继续后续处理。
    /// <para>Coordinates ensure in DfuiAuditIntegrity, awaiting ExecuteScalarAsync before continuing.</para>
    /// </summary>
    /// <param name="connection">传给 BackfillAsync 的 SqliteConnection 输入。 / SqliteConnection input to BackfillAsync.</param>
    /// <param name="transaction">用于初始化 Transaction 的 SqliteTransaction 值。 / SqliteTransaction value used to initialize Transaction.</param>
    /// <param name="requested">本次调用的 requested 输入，按 bool 约定处理。 / bool input for requested in this operation.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 EnsureAsync 的处理结果。 / Await for the result of ensure.</returns>
    public static async Task<bool> EnsureAsync(SqliteConnection connection, SqliteTransaction transaction,
        bool requested, CancellationToken token)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name='_dfui_audit_chain_v1';";
        bool enabled = await command.ExecuteScalarAsync(token).ConfigureAwait(false) is not null;
        if (!enabled && !requested)
            return false;

        if (!enabled)
        {
            command.CommandText = """
                ALTER TABLE dfui_audit_log ADD COLUMN prev_hash TEXT;
                ALTER TABLE dfui_audit_log ADD COLUMN row_hash TEXT;
                CREATE TABLE _dfui_audit_chain_v1 (enabled INTEGER PRIMARY KEY CHECK(enabled = 1));
                INSERT INTO _dfui_audit_chain_v1 VALUES (1);
                """;
            await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            await BackfillAsync(connection, transaction, token).ConfigureAwait(false);
        }

        command.CommandText = InstallGuards;
        await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// DfuiAuditIntegrity 处理 Read Tail 时使用 static，结果受本次调用上下文约束。
    /// <para>Uses static in the DfuiAuditIntegrity path for read tail.</para>
    /// </summary>
    /// <param name="connection">传给 ReadTail 的 SqliteConnection 输入。 / SqliteConnection input to ReadTail.</param>
    /// <param name="transaction">用于初始化 Transaction 的 SqliteTransaction 值。 / SqliteTransaction value used to initialize Transaction.</param>
    /// <returns>供调用方继续处理的 (long LastId, string Hash) 结果。 / (long LastId, string Hash) result for the caller of read tail.</returns>
    public static (long LastId, string Hash) ReadTail(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT id,row_hash FROM dfui_audit_log ORDER BY id DESC LIMIT 1;";
        using var reader = command.ExecuteReader();
        return reader.Read() ? (reader.GetInt64(0), reader.GetString(1)) : (0, Genesis);
    }

    private static async Task BackfillAsync(SqliteConnection connection, SqliteTransaction transaction, CancellationToken token)
    {
        using var scan = connection.CreateCommand();
        scan.Transaction = transaction;
        scan.CommandText = """
            SELECT id,ts_utc_ms,account,role,action,target,detail FROM dfui_audit_log
            WHERE $last IS NULL OR id > $last ORDER BY id LIMIT 512;
            """;
        var last = scan.Parameters.Add("$last", SqliteType.Integer);
        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = "UPDATE dfui_audit_log SET prev_hash=$previous,row_hash=$hash WHERE id=$id;";
        var previousParameter = update.Parameters.Add("$previous", SqliteType.Text);
        var hashParameter = update.Parameters.Add("$hash", SqliteType.Text);
        var idParameter = update.Parameters.Add("$id", SqliteType.Integer);
        update.Prepare();

        string previous = Genesis;
        long? id = null;
        var batch = new List<(long Id, DfuiSqliteStore.AuditPayload Payload)>(512);
        do
        {
            batch.Clear();
            last.Value = id is { } previousId ? previousId : DBNull.Value;
            using (var reader = await scan.ExecuteReaderAsync(token).ConfigureAwait(false))
            {
                while (await reader.ReadAsync(token).ConfigureAwait(false))
                {
                    batch.Add((reader.GetInt64(0), ReadPayload(reader)));
                }
            }
            foreach (var row in batch)
            {
                token.ThrowIfCancellationRequested();
                id = row.Id;
                var hash = Hash(row.Id, previous, row.Payload);
                previousParameter.Value = previous;
                hashParameter.Value = hash;
                idParameter.Value = row.Id;
                update.ExecuteNonQuery();
                previous = hash;
            }
        } while (batch.Count > 0);
    }

    /// <summary>
    /// DfuiAuditIntegrity 处理 Verify 时使用 BeginTransaction，结果受本次调用上下文约束。
    /// <para>Uses BeginTransaction in the DfuiAuditIntegrity path for verify.</para>
    /// </summary>
    /// <param name="connection">传给 Verify 的 SqliteConnection 输入。 / SqliteConnection input to Verify.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>供调用方继续处理的 DfuiAuditIntegrityReport 结果。 / DfuiAuditIntegrityReport result for the caller of verify.</returns>
    public static DfuiAuditIntegrityReport Verify(SqliteConnection connection, CancellationToken token)
    {
        using var transaction = connection.BeginTransaction(deferred: true);
        using var guardCheck = connection.CreateCommand();
        guardCheck.Transaction = transaction;
        guardCheck.CommandText = """
            SELECT COUNT(*) FROM sqlite_master WHERE type='trigger'
            AND name IN ('dfui_audit_append_only_insert','dfui_audit_append_only_update','dfui_audit_append_only_delete');
            """;
        bool guardsPresent = (long)guardCheck.ExecuteScalar()! == 3;
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT id,ts_utc_ms,account,role,action,target,detail,prev_hash,row_hash FROM dfui_audit_log ORDER BY id;
            """;
        using var reader = command.ExecuteReader();
        string previous = Genesis;
        long verified = 0;
        while (reader.Read())
        {
            token.ThrowIfCancellationRequested();
            long id = reader.GetInt64(0);
            string expected = Hash(id, previous, ReadPayload(reader));
            if (reader.IsDBNull(7) || reader.IsDBNull(8) || reader.GetString(7) != previous || reader.GetString(8) != expected)
                return new(true, false, verified, id, previous, guardsPresent);
            verified++;
            previous = expected;
        }
        return new(true, guardsPresent, verified, null, previous, guardsPresent);
    }

    private static DfuiSqliteStore.AuditPayload ReadPayload(SqliteDataReader reader) =>
        new(Guid.Empty, reader.GetInt64(1), reader.GetString(2), reader.GetString(3),
            reader.GetString(4), reader.GetString(5), reader.GetString(6));

    /// <summary>
    /// DfuiAuditIntegrity 处理 Hash 时使用 MemoryStream，结果受本次调用上下文约束。
    /// <para>Uses MemoryStream in the DfuiAuditIntegrity path for hash.</para>
    /// </summary>
    /// <param name="id">传给 Write 的 long 输入。 / long input to Write.</param>
    /// <param name="previous">传给 Write 的 string 输入。 / string input to Write.</param>
    /// <param name="payload">本次处理的数据，按调用约定解释。 / Data interpreted in the context of this operation.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of hash.</returns>
    public static string Hash(long id, string previous, DfuiSqliteStore.AuditPayload payload)
    {
        using var buffer = new MemoryStream();
        using var writer = new BinaryWriter(buffer, new UTF8Encoding(false, true), leaveOpen: true);
        writer.Write("DFUI/audit/v1");
        writer.Write(id);
        writer.Write(previous);
        writer.Write(payload.TsUtcMs);
        writer.Write(payload.Account);
        writer.Write(payload.Role);
        writer.Write(payload.Action);
        writer.Write(payload.Target);
        writer.Write(payload.Detail);
        writer.Flush();
        return Convert.ToHexStringLower(SHA256.HashData(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)));
    }
}
