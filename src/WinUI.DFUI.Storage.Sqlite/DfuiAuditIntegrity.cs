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
