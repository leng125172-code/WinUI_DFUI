// ============================================================================
// 文件名称 / File Name   : SqliteRetentionSoak.cs
// 项目/模块 / Module      : WinUI.DFUI.Soak
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 SqliteRetentionSoak 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for SqliteRetentionSoak.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对SQLite 读写与事务。
//                          Checks SQLite access and transactions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Soak;

internal static class SqliteRetentionSoak
{
    internal static async Task<SqliteSoakResult> RunAsync(string directory, CancellationToken token = default)
    {
        const int rounds = 12, telemetryPerRound = 4_120, auditsPerRound = 16;
        var clock = new SoakClock();
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
        builder.AddDfuiSqlite(options =>
        {
            options.EnableAuditHashChain = true;
            options.TelemetryRetention = TimeSpan.FromHours(12);
            options.TelemetryMaintenanceInterval = TimeSpan.FromMilliseconds(40);
            options.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(10);
            options.WriteQueueCapacity = 8_192;
            options.SqliteCacheSizeKiB = 4_096;
            options.SqliteMmapSizeBytes = 0;
        });
        builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var telemetry = host.Services.GetRequiredService<IDfuiTelemetryStore>();
        var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
        var samples = new List<SqliteSoakSample>();
        var initial = clock.GetUtcNow();
        await host.StartAsync(token).ConfigureAwait(false);
        try
        {
            // Deliberately future-dated fixture marker survives all twelve simulated days.
            Check(telemetry.EnqueueTelemetry("sentinel", "pressure", 42, timestampUtc: initial.AddDays(100)), "Sentinel admission failed.");
            for (int round = 0; round < rounds; round++)
            {
                for (int row = 0; row < telemetryPerRound; row++)
                    Check(telemetry.EnqueueTelemetry("burst", "pressure", row, "kPa",
                        new string((char)('A' + round), 1_024), clock.GetUtcNow()), "Telemetry admission failed.");
                for (int row = 0; row < auditsPerRound; row++)
                    Check(audit.EnqueueAudit("operator", "Operator", "soak", $"round-{round}",
                        $"row-{row}:" + new string('Q', 256), initial.AddDays(-90)), "Audit admission failed.");
                await store.FlushAsync(token).ConfigureAwait(false);
                var before = await store.GetStatsAsync(token).ConfigureAwait(false);
                Check(before.TelemetryRowCount == telemetryPerRound + 1 && before.AuditRowCount == (round + 1) * auditsPerRound,
                    $"Round {round} did not commit the complete pre-expiry batch: {before}");
                Check(before.DroppedTelemetryCount == 0, "Telemetry was dropped under the configured in-bound workload.");
                Check(string.Equals(before.JournalMode, "wal", StringComparison.OrdinalIgnoreCase), "Production storage left WAL mode.");
                await store.CheckpointAsync(token).ConfigureAwait(false);
                var peak = await ReadPages(store, token).ConfigureAwait(false);
                if (samples.Count > 0 && samples[^1].FreePages > 128)
                    Check(peak.FreePages < samples[^1].FreePages, "The next equal telemetry burst did not reuse available free pages.");
                clock.Advance(TimeSpan.FromDays(1));
                await WaitForRetention(store, token).ConfigureAwait(false);
                // Row deletion can precede the maintenance task's incremental vacuum.
                await Task.Delay(80, token).ConfigureAwait(false);
                Pages after = peak;
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    await store.CheckpointAsync(token).ConfigureAwait(false);
                    after = await ReadPages(store, token).ConfigureAwait(false);
                    if (after.WalBytes == 0) break;
                    await Task.Delay(20, token).ConfigureAwait(false);
                }
                Check(after.WalBytes == 0, $"Round {round} WAL did not truncate: {after}");
                Check(after.AutoVacuum == 2 && after.FreePages >= 0 && after.FreePages <= after.PageCount, "Invalid incremental-vacuum page accounting.");
                var settled = await store.GetStatsAsync(token).ConfigureAwait(false);
                Check(settled.TelemetryRowCount == 1 && settled.AuditRowCount == (round + 1) * auditsPerRound && settled.DroppedTelemetryCount == 0,
                    $"Round {round} retention lost an audit or kept expired telemetry: {settled}");
                Check(settled.TotalQueuedRowsWritten == (round + 1) * (telemetryPerRound + auditsPerRound) + 1L, "Committed write accounting differs from accepted records.");
                var marker = await telemetry.QueryRecentTelemetryAsync("sentinel", cancellationToken: token).ConfigureAwait(false);
                Check(marker.Count == 1 && marker[0].MetricValue == 42, "Retention removed the sentinel.");
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                using var process = Process.GetCurrentProcess(); process.Refresh();
                samples.Add(new(round + 1, peak.PageCount, after.PageCount, after.FreePages, after.PageSize,
                    after.DatabaseBytes, after.WalBytes, after.ShmBytes, GC.GetTotalMemory(false), process.PrivateMemorySize64, process.HandleCount,
                    settled.AuditRowCount));
            }
            var warm = samples[2];
            foreach (var sample in samples.Skip(3))
            {
                // Audit rows and their integrity/index/delivery metadata intentionally persist.
                long allowedPages = warm.PeakPages + 128 + 8 * (sample.Round - warm.Round);
                Check(sample.PeakPages <= allowedPages && sample.SettledPages <= allowedPages,
                    $"Telemetry allocation grew beyond warmup plus audit allowance: {sample}; warm={warm}; limitPages={allowedPages}");
                Check(sample.ManagedBytes <= warm.ManagedBytes + 16L * 1024 * 1024,
                    $"Managed live memory exceeded the post-warmup envelope: {sample}; warm={warm}");
                Check(sample.PrivateBytes <= warm.PrivateBytes + 32L * 1024 * 1024 && sample.Handles <= warm.Handles + 32,
                    $"Native/process resource growth exceeded the post-warmup envelope: {sample}; warm={warm}");
            }
            var records = await audit.QueryRecentAuditAsync(rounds * auditsPerRound, token).ConfigureAwait(false);
            Check(records.Count == rounds * auditsPerRound && records.GroupBy(x => x.Target).Count() == rounds &&
                records.GroupBy(x => x.Target).All(x => x.Count() == auditsPerRound), "Audit round identities were lost during telemetry retention.");
            var integrity = await audit.VerifyIntegrityAsync(token).ConfigureAwait(false);
            Check(integrity.Enabled && integrity.IsValid == true && integrity.VerifiedRows == rounds * auditsPerRound && integrity.GuardsPresent,
                $"Audit integrity failed after repeated telemetry cleanup: {integrity}");
            return new("PASS", rounds, rounds * telemetryPerRound, records.Count, 1, 0, samples);
        }
        finally { await host.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(15)).ConfigureAwait(false); }
    }

    private static async Task WaitForRetention(IDfuiSqliteStore store, CancellationToken token)
    {
        // [AI-Note] 合并调用方与生命周期取消信号，操作结束后解除关联。
        // [AI-Note] Link caller and lifetime cancellation only for the duration of this operation.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        while ((await store.GetStatsAsync(timeout.Token).ConfigureAwait(false)).TelemetryRowCount != 1)
            await Task.Delay(20, timeout.Token).ConfigureAwait(false);
    }

    private static Task<Pages> ReadPages(IDfuiSqliteStore store, CancellationToken token) => Task.Run(async () =>
    {
        using var connection = await store.OpenConnectionAsync(token).ConfigureAwait(false);
        using var command = connection.CreateCommand();
        long Scalar(string sql) { command.CommandText = sql; return (long)command.ExecuteScalar()!; }
        long count = Scalar("PRAGMA page_count;"), free = Scalar("PRAGMA freelist_count;"), size = Scalar("PRAGMA page_size;"), vacuum = Scalar("PRAGMA auto_vacuum;");
        long Length(string suffix) => File.Exists(store.DatabasePath + suffix) ? new FileInfo(store.DatabasePath + suffix).Length : 0;
        return new Pages(count, free, size, vacuum, Length(""), Length("-wal"), Length("-shm"));
    }, token);

    private static void Check(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    private sealed class SoakClock : TimeProvider
    {
        private long _ticks = DateTimeOffset.UtcNow.Ticks;
        /// <inheritdoc />
        /// <remarks>
        /// 提供当前时钟的 UTC 基准，比较时间间隔时应使用同一时钟。
        /// <para>Supplies UTC from this clock. Use the same clock when comparing elapsed intervals.</para>
        /// </remarks>
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        /// <summary>
        /// SoakClock 处理 Advance 时使用 Add，结果受本次调用上下文约束。
        /// <para>Uses Add in the SoakClock path for advance.</para>
        /// </summary>
        /// <param name="duration">本次处理的 duration 字节区间，不得超出可用长度。 / Byte range for duration, bounded by the available length.</param>
        public void Advance(TimeSpan duration) => Interlocked.Add(ref _ticks, duration.Ticks);
    }
    private sealed record Pages(long PageCount, long FreePages, long PageSize, long AutoVacuum, long DatabaseBytes, long WalBytes, long ShmBytes);
}
