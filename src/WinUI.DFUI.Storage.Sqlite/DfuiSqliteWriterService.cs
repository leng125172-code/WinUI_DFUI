// ============================================================================
// 文件名称 / File Name   : DfuiSqliteWriterService.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 SqliteWriterService 中的SQLite 读写与事务。
//                          Handles SQLite access and transactions in SqliteWriterService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteWriterService 的数据边界。
//                          Coordinates data exchanged with SqliteWriterService in Storage.
// 关键约束 / Constraints : 以事务提交作为持久化边界，释放连接前结束读写。
//                          Use commit as the durability boundary and finish outstanding work before closing.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using static WinUI.DFUI.Storage.DfuiSqliteStore;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteWriterService(
    DfuiSqliteStore store,
    IOptions<DfuiSqliteOptions> options,
    TimeProvider clock,
    ILogger<DfuiSqliteWriterService> logger) : BackgroundService
{
    private const string ProtectedLinePrefix = "dpapi-v1:";
    private const string RecoveryAppendSuffix = ".append";
    private const string RecoveryBatchPrefix = ".batch-";
    private const int RecoveryAppendHeaderSize = 16;
    private const char InvalidRecoveryCharacter = '\u001f';
    private const int SqliteConstraint = 19; // SQLITE_CONSTRAINT, regardless of its extended code.
    private static readonly Encoding RecoveryUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Encoding[] RecoveryPreambleEncodings =
    [
        Encoding.UTF32, new UTF32Encoding(bigEndian: true, byteOrderMark: true),
        Encoding.UTF8, Encoding.Unicode, Encoding.BigEndianUnicode
    ];
    private readonly CancellationTokenSource _drainDeadline = new();
    private Exception? _auditDeliveryError;
    private long _recoveryBatchNumber;
    private CancellationToken _startupToken;
    private CancellationToken _deadlineToken;
    private Task _preHostCommands = Task.CompletedTask;

    /// <inheritdoc />
    /// <remarks>
    /// 进入宿主启动流程，调用方应等待初始化结果后再使用服务。
    /// <para>Starts the hosted operation. Await initialization before consuming the service.</para>
    /// </remarks>
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _startupToken = cancellationToken;
        _deadlineToken = _drainDeadline.Token;
        _preHostCommands = store.BeginHostedWrites();
        // Run the queue cleanup even if startup is cancelled before the worker is scheduled.
        return base.StartAsync(CancellationToken.None);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 发起有序停机，取消等待不表示后台工作已经结束。
    /// <para>Initiates orderly shutdown. Cancelling the wait does not establish that background work ended.</para>
    /// </remarks>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        store.CompleteQueue();
        if (ExecuteTask is not { } running)
            return;
        using var deadline = cancellationToken.Register(_drainDeadline.Cancel);
        // The deadline ends database retries. Keep the host alive while outstanding audits are spooled.
        await running.ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public override void Dispose()
    {
        base.Dispose();
        _drainDeadline.Dispose();
    }

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiSqliteWriterService 中执行 Execute，等待 ConfigureAwait 返回后再继续后续处理。
    /// <para>Coordinates execute in DfuiSqliteWriterService, awaiting ConfigureAwait before continuing.</para>
    /// </remarks>
    protected override async Task ExecuteAsync(CancellationToken hostToken)
    {
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var drain = CancellationTokenSource.CreateLinkedTokenSource(hostToken, _deadlineToken, _startupToken);
        var stoppingToken = drain.Token;
        int maxBatch = Math.Clamp(options.Value.WriteBatchMaxSize, 16, 4_096);
        TimeSpan interval = options.Value.WriteBatchFlushInterval > TimeSpan.Zero
            ? options.Value.WriteBatchFlushInterval
            : TimeSpan.FromMilliseconds(250);
        var audits = new List<QueuedWrite>(maxBatch);
        var telemetry = new List<QueuedWrite>(maxBatch);
        var registered = new List<QueuedWrite>(maxBatch);
        QueuedWrite? inFlightControl = null;
        Exception? telemetryError = null;
        Exception? registeredError = null;
        using var maintenance = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var retentionTask = Task.CompletedTask;

        try
        {
            await _preHostCommands.ConfigureAwait(false);
            await store.InitializeAsync(stoppingToken).ConfigureAwait(false);
            if (store.AuditEnabled)
                await ReplayAuditsAsync(maxBatch, stoppingToken).ConfigureAwait(false);
            if (store.TelemetryEnabled)
                retentionTask = Task.Run(() => MaintainTelemetryAsync(maintenance.Token), maintenance.Token);
            while (await store.WaitForWritesAsync(stoppingToken).ConfigureAwait(false))
            {
                store.AcknowledgeWakeup();
                var timer = Stopwatch.StartNew();
                while (audits.Count + telemetry.Count + registered.Count < maxBatch)
                {
                    if (store.TryTakeWrite(out var item))
                    {
                        if (item.FlushBarrier is not null || item.Command is not null)
                        {
                            inFlightControl = item;
                            break;
                        }
                        var target = item.Audit is not null ? audits : item.Registered is not null ? registered : telemetry;
                        target.Add(item);
                        continue;
                    }

                    if (audits.Count + telemetry.Count + registered.Count == 0)
                        break;
                    TimeSpan remaining = interval - timer.Elapsed;
                    if (remaining <= TimeSpan.Zero)
                        break;
                    using var batchWait = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                    batchWait.CancelAfter(remaining);
                    try
                    {
                        if (!await store.WaitForWritesAsync(batchWait.Token).ConfigureAwait(false))
                            break;
                        store.AcknowledgeWakeup();
                    }
                    catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }

                if (audits.Count > 0)
                {
                    await DeliverAuditsAsync(audits, stoppingToken).ConfigureAwait(false);
                    audits.Clear();
                }
                if (telemetry.Count > 0)
                {
                    try
                    {
                        await store.CommitBatchAsync(telemetry, stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception error) when (error is not OperationCanceledException)
                    {
                        telemetryError = error;
                        logger.LogError(error, "SQLite telemetry delivery failed for {Count} rows", telemetry.Count);
                    }
                    telemetry.Clear();
                }

                if (registered.Count > 0)
                {
                    try
                    {
                        await store.CommitRegisteredBatchesAsync(registered, stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception error) when (error is not OperationCanceledException)
                    {
                        registeredError = error;
                        logger.LogError(error, "SQLite registered batch delivery failed for {Count} records", registered.Count);
                    }
                    registered.Clear();
                }

                if (inFlightControl is { } control)
                {
                    if (control.Command is { } command)
                    {
                        await command.RunAsync(stoppingToken).ConfigureAwait(false);
                    }
                    else if (control.FlushBarrier is { } barrier)
                    {
                        if ((_auditDeliveryError ?? registeredError ?? telemetryError) is { } error)
                            barrier.TrySetException(error);
                        else
                            barrier.TrySetResult();
                        telemetryError = null;
                        registeredError = null;
                    }
                    inFlightControl = null;
                }

                // The queue may still contain work after a bounded batch or flush barrier.
                store.SignalPendingWrites();
            }
        }
        catch (Exception error)
        {
            store.CompleteQueue();
            inFlightControl?.FlushBarrier?.TrySetException(error);
            inFlightControl?.Command?.Fail(error);
            while (store.TryTakeWrite(out var waiting))
            {
                waiting.FlushBarrier?.TrySetException(error);
                waiting.Command?.Fail(error);
                if (waiting.Audit is not null)
                    audits.Add(waiting);
            }
            if (audits.Count > 0)
                SaveDeadLetters(audits);
            if (error is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
                throw;
            logger.LogWarning("SQLite drain ended at the shutdown deadline. Saved {Count} pending audit rows for replay.", audits.Count);
        }
        finally
        {
            store.CompleteQueue();
            maintenance.Cancel();
            try { await retentionTask.ConfigureAwait(false); }
            catch (OperationCanceledException) when (maintenance.IsCancellationRequested) { }
        }
    }

    private async Task MaintainTelemetryAsync(CancellationToken token)
    {
        var storage = options.Value;
        if (storage.TelemetryRetention is not { } retention || retention <= TimeSpan.Zero)
            return;

        using var timer = new PeriodicTimer(storage.TelemetryMaintenanceInterval, clock);
        do
        {
            try
            {
                var now = clock.GetUtcNow().UtcDateTime;
                long cutoff = new DateTimeOffset(now.AddTicks(-Math.Min(now.Ticks, retention.Ticks))).ToUnixTimeMilliseconds();
                long removed = 0;
                do
                {
                    int rows = await store.PruneTelemetryBatchAsync(cutoff, token).ConfigureAwait(false);
                    if (rows == 0)
                        break;
                    removed += rows;
                    await Task.Delay(10, token).ConfigureAwait(false);
                } while (!token.IsCancellationRequested);

                if (removed > 0)
                {
                    await store.ReclaimTelemetryPagesAsync(token).ConfigureAwait(false);
                    logger.LogInformation("DFUI telemetry retention removed {Count} expired records", removed);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                logger.LogError(error, "DFUI telemetry retention failed; the next scheduled run will retry");
            }
        } while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false));
    }

    private async Task DeliverAuditsAsync(List<QueuedWrite> audits, CancellationToken token)
    {
        try
        {
            await CommitWithRetryAsync(audits, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            string path = SaveDeadLetters(audits);
            _auditDeliveryError = new IOException("SQLite audit delivery failed. The records are retained for replay.", error);
            logger.LogError(error, "Saved {Count} undelivered audit rows to {Path}", audits.Count, path);
        }
    }

    private async Task CommitWithRetryAsync(IReadOnlyList<QueuedWrite> batch, CancellationToken token, bool retryRowRejections = true)
    {
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                await store.CommitBatchAsync(batch, token).ConfigureAwait(false);
                return;
            }
            catch (Exception error) when (error is not OperationCanceledException && attempt < 3
                && (retryRowRejections || !IsRowRejection(error)))
            {
                logger.LogWarning(error, "SQLite audit delivery failed. Retrying batch ({Attempt}/3).", attempt + 1);
                await Task.Delay(TimeSpan.FromMilliseconds(100 * (1 << attempt)), token).ConfigureAwait(false);
            }
        }
    }

    private async Task ReplayAuditsAsync(int maxBatch, CancellationToken token)
    {
        string path = store.DeadLetterPath;
        await ReplayRecoveryFileAsync(path, maxBatch, token, resumeAppend: true).ConfigureAwait(false);
        try
        {
            foreach (var batch in FindRecoveryBatches(path).OrderBy(batch => batch.Path, StringComparer.Ordinal))
            {
                await ReplayRecoveryFileAsync(batch.Path, maxBatch, token, resumeAppend: false).ConfigureAwait(false);
                if (File.Exists(batch.Path))
                    _recoveryBatchNumber = Math.Max(_recoveryBatchNumber, batch.Number);
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            RecordReplayFailure(error, path);
        }
    }

    private static IEnumerable<(string Path, long Number)> FindRecoveryBatches(string path)
    {
        string prefix = Path.GetFileName(path) + RecoveryBatchPrefix;
        foreach (string candidate in Directory.EnumerateFiles(Path.GetDirectoryName(path)!, prefix + "*.jsonl"))
        {
            string name = Path.GetFileNameWithoutExtension(candidate);
            if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                continue;
            string suffix = name[prefix.Length..];
            if (suffix.Split('-', 2) is [{ Length: 19 } number, { Length: 32 } id]
                && long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out long sequence)
                && sequence > 0 && Guid.TryParseExact(id, "N", out _))
                yield return (candidate, sequence);
        }
    }

    private async Task ReplayRecoveryFileAsync(string path, int maxBatch, CancellationToken token, bool resumeAppend)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            string pendingPath = path + RecoveryAppendSuffix;
            if (resumeAppend && File.Exists(pendingPath))
            {
                using var recovery = OpenRecoveryForAppend(path);
                CompleteRecoveryAppend(recovery, pendingPath);
            }
            if (!File.Exists(path))
                return;

            using var reader = await OpenRecoveryReaderAsync(path, token).ConfigureAwait(false);
            var batch = new List<QueuedWrite>(maxBatch);
            Exception? firstUnreadableRecord = null;
            Exception? firstRejectedRecord = null;
            long unreadableRecords = 0;
            long rejectedRecords = 0;
            while (await reader.ReadLineAsync(token).ConfigureAwait(false) is { } line)
            {
                try
                {
                    if (line.Contains(InvalidRecoveryCharacter))
                        throw new InvalidDataException("Invalid character encoding in a DFUI audit dead-letter record.");
                    var entry = DecodeAudit(line);
                    if (entry is not { Account: not null, Role: not null, Action: not null, Target: not null, Detail: not null }
                        || entry.EventId == Guid.Empty
                        || entry.TsUtcMs < DateTimeOffset.MinValue.ToUnixTimeMilliseconds()
                        || entry.TsUtcMs > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
                        throw new InvalidDataException("Invalid DFUI audit dead-letter record.");
                    batch.Add(QueuedWrite.ForAudit(entry));
                }
                catch (Exception error) when (error is JsonException or InvalidDataException or FormatException or CryptographicException)
                {
                    firstUnreadableRecord ??= error;
                    unreadableRecords++;
                    continue;
                }
                if (batch.Count >= maxBatch)
                    await CommitRecoveryBatchAsync().ConfigureAwait(false);
            }
            if (batch.Count > 0)
                await CommitRecoveryBatchAsync().ConfigureAwait(false);
            if ((firstUnreadableRecord ?? firstRejectedRecord) is { } pendingError)
                throw new InvalidDataException(
                    $"The recovery file contains {unreadableRecords} unreadable audit records and {rejectedRecords} records rejected by SQLite.", pendingError);
            reader.Dispose();
            File.Delete(path);

            async Task CommitRecoveryBatchAsync()
            {
                var (count, firstError) = await ReplayBatchAsync(batch, token).ConfigureAwait(false);
                rejectedRecords += count;
                firstRejectedRecord ??= firstError;
                batch.Clear();
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            RecordReplayFailure(error, path);
        }
    }

    private void RecordReplayFailure(Exception error, string path)
    {
        _auditDeliveryError ??= new IOException("Some DFUI audit records are still awaiting replay.", error);
        logger.LogError(error, "DFUI audit replay left {Path} pending.", path);
    }

    private static async Task<StreamReader> OpenRecoveryReaderAsync(string path, CancellationToken token)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            // Keep BOM handling without letting StreamReader replace the configured decoder.
            var header = new byte[4];
            int length = await stream.ReadAtLeastAsync(header, header.Length, false, token).ConfigureAwait(false);
            var encoding = (Encoding)DetectRecoveryEncoding(header.AsSpan(0, length)).Clone();
            // This raw control character is invalid in both JSON and DPAPI Base64.
            encoding.DecoderFallback = new DecoderReplacementFallback(InvalidRecoveryCharacter.ToString());
            stream.Position = 0;
            return new StreamReader(stream, encoding, detectEncodingFromByteOrderMarks: false);
        }
        catch
        {
            await stream.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static Encoding DetectRecoveryEncoding(ReadOnlySpan<byte> header)
    {
        foreach (var candidate in RecoveryPreambleEncodings)
        {
            if (header.StartsWith(candidate.Preamble))
                return candidate;
        }
        return RecoveryUtf8;
    }

    private static bool IsRowRejection(Exception error) =>
        error is AuditInsertRejectedException or SqliteException { SqliteErrorCode: SqliteConstraint };

    private async Task<(int Count, Exception? FirstError)> ReplayBatchAsync(IReadOnlyList<QueuedWrite> batch, CancellationToken token)
    {
        try
        {
            await CommitWithRetryAsync(batch, token, retryRowRejections: false).ConfigureAwait(false);
            return default;
        }
        catch (Exception error) when (IsRowRejection(error))
        {
            if (batch.Count == 1)
                return (1, error);

            // The failed transaction rolled back. Retry smaller ranges in file order to find rejected rows.
            var entries = batch is ArraySegment<QueuedWrite> slice ? slice : new ArraySegment<QueuedWrite>(batch.ToArray());
            int middle = entries.Count / 2;
            var left = await ReplayBatchAsync(entries.Slice(0, middle), token).ConfigureAwait(false);
            var right = await ReplayBatchAsync(entries.Slice(middle), token).ConfigureAwait(false);
            return (left.Count + right.Count, left.FirstError ?? right.FirstError);
        }
    }

    private string SaveDeadLetters(IEnumerable<QueuedWrite> writes)
    {
        string path = store.DeadLetterPath;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (_recoveryBatchNumber == 0)
            {
                try { return SavePrimaryRecoveryBatch(path, writes); }
                catch (Exception error) when (IsRecoveryFileError(error))
                {
                    logger.LogWarning(error, "DFUI will save new audit batches separately from {Path}.", path);
                }
            }

            string number = checked(++_recoveryBatchNumber).ToString("D19", CultureInfo.InvariantCulture);
            string batchPath = $"{path}{RecoveryBatchPrefix}{number}-{Guid.NewGuid():N}.jsonl";
            PublishRecoveryFile(batchPath, stream => WriteRecoveryBatch(stream, RecoveryUtf8, writes));
            return batchPath;
        }
        catch (Exception error)
        {
            logger.LogCritical(error, "Could not persist DFUI audit records to {Path}", path);
            throw;
        }
    }

    private string SavePrimaryRecoveryBatch(string path, IEnumerable<QueuedWrite> writes)
    {
        string pendingPath = path + RecoveryAppendSuffix;
        using var recovery = OpenRecoveryForAppend(path);
        if (File.Exists(pendingPath))
            CompleteRecoveryAppend(recovery, pendingPath);

        // Publish the durable batch before modifying the destination file.
        PublishRecoveryFile(pendingPath, stream =>
        {
            Span<byte> header = stackalloc byte[RecoveryAppendHeaderSize];
            "DFUIAPP1"u8.CopyTo(header);
            BinaryPrimitives.WriteInt64LittleEndian(header[8..], recovery.Length);
            stream.Write(header);
            var encoding = WriteRecoverySeparator(recovery, stream);
            WriteRecoveryBatch(stream, encoding, writes);
        });
        try
        {
            CompleteRecoveryAppend(recovery, pendingPath);
            return path;
        }
        catch (Exception error) when (IsRecoveryFileError(error))
        {
            logger.LogWarning(error, "DFUI retained the published audit batch in {Path}.", pendingPath);
            return pendingPath;
        }
    }

    private static bool IsRecoveryFileError(Exception error) =>
        error is IOException or InvalidDataException or UnauthorizedAccessException;

    private void WriteRecoveryBatch(Stream stream, Encoding encoding, IEnumerable<QueuedWrite> writes)
    {
        using var writer = new StreamWriter(stream, encoding, leaveOpen: true);
        foreach (var entry in writes)
            writer.WriteLine(EncodeAudit(entry.Audit!));
    }

    private void PublishRecoveryFile(string path, Action<FileStream> write)
    {
        string temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                write(stream);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try { File.Delete(temporary); }
                catch (IOException error) { logger.LogWarning(error, "Could not remove temporary DFUI audit file"); }
                catch (UnauthorizedAccessException error) { logger.LogWarning(error, "Could not remove temporary DFUI audit file"); }
            }
        }
    }

    private static FileStream OpenRecoveryForAppend(string path) =>
        new(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read, 4096, FileOptions.WriteThrough);

    private static void CompleteRecoveryAppend(FileStream recovery, string pendingPath)
    {
        using (var pending = File.OpenRead(pendingPath))
        {
            Span<byte> header = stackalloc byte[RecoveryAppendHeaderSize];
            pending.ReadExactly(header);
            long start = BinaryPrimitives.ReadInt64LittleEndian(header[8..]);
            long payloadLength = pending.Length - RecoveryAppendHeaderSize;
            if (!header[..8].SequenceEqual("DFUIAPP1"u8) || start < 0 || start > recovery.Length
                || payloadLength == 0 || recovery.Length - start > payloadLength)
                throw new InvalidDataException("The pending DFUI audit append does not match the recovery file.");

            recovery.Position = start;
            long existingBytes = recovery.Length - start;
            if (existingBytes > 0)
            {
                Span<byte> actual = stackalloc byte[4096];
                Span<byte> expected = stackalloc byte[4096];
                while (existingBytes > 0)
                {
                    int size = (int)Math.Min(existingBytes, actual.Length);
                    recovery.ReadExactly(actual[..size]);
                    pending.ReadExactly(expected[..size]);
                    if (!actual[..size].SequenceEqual(expected[..size]))
                        throw new InvalidDataException("The pending DFUI audit append conflicts with bytes in the recovery file.");
                    existingBytes -= size;
                }
            }
            // Both streams are positioned just after the matching prefix of this append.
            pending.CopyTo(recovery);
            recovery.Flush(flushToDisk: true);
        }
        File.Delete(pendingPath);
    }

    private static Encoding WriteRecoverySeparator(Stream previous, Stream destination)
    {
        Span<byte> buffer = stackalloc byte[4];
        previous.Position = 0;
        int headerLength = previous.ReadAtLeast(buffer, buffer.Length, false);
        var encoding = DetectRecoveryEncoding(buffer[..headerLength]);
        long contentLength = previous.Length - encoding.Preamble.Length;
        if (contentLength == 0)
            return encoding;

        int unitWidth = encoding.GetByteCount("\n");
        int partialUnitLength = (int)(contentLength % unitWidth);
        if (partialUnitLength > 0)
        {
            // Restore alignment without allowing zero padding to complete a valid JSON record.
            buffer.Clear();
            destination.Write(buffer[..(unitWidth - partialUnitLength)]);
            destination.Write(encoding.GetBytes(InvalidRecoveryCharacter + Environment.NewLine));
            return encoding;
        }

        previous.Seek(-unitWidth, SeekOrigin.End);
        var ending = buffer[..unitWidth];
        previous.ReadExactly(ending);
        if (!ending.SequenceEqual(encoding.GetBytes("\r")) && !ending.SequenceEqual(encoding.GetBytes("\n")))
            destination.Write(encoding.GetBytes(Environment.NewLine));
        return encoding;
    }

    private string EncodeAudit(AuditPayload audit)
    {
        if (!store.ProtectAuditRecovery)
            return JsonSerializer.Serialize(audit);

        byte[] plaintext = JsonSerializer.SerializeToUtf8Bytes(audit);
        try
        {
            byte[] ciphertext = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            return ProtectedLinePrefix + Convert.ToBase64String(ciphertext);
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }

    private static AuditPayload? DecodeAudit(string line)
    {
        if (!line.StartsWith(ProtectedLinePrefix, StringComparison.Ordinal))
            return JsonSerializer.Deserialize<AuditPayload>(line);

        byte[] ciphertext = Convert.FromBase64String(line[ProtectedLinePrefix.Length..]);
        byte[] plaintext = ProtectedData.Unprotect(ciphertext, null, DataProtectionScope.CurrentUser);
        try { return JsonSerializer.Deserialize<AuditPayload>(plaintext); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }
}
