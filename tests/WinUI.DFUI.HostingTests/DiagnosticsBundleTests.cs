// ============================================================================
// 文件名称 / File Name   : DiagnosticsBundleTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 DiagnosticsBundle 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for DiagnosticsBundle.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对诊断材料与导出。
//                          Checks diagnostic records and export using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 DiagnosticsBundle 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for DiagnosticsBundle.</para>
/// </summary>
[TestClass]
public sealed class DiagnosticsBundleTests
{
    private string _directory = null!;
    /// <summary>
    /// 在 DiagnosticsBundleTests 中核对 Initialize 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the initialize scenario in DiagnosticsBundleTests within the supplied test conditions.</para>
    /// </summary>
    [TestInitialize] public void Initialize() => _directory = Path.Combine(Path.GetTempPath(), "dfui-bundle-" + Guid.NewGuid().ToString("N"));
    /// <summary>
    /// 在 DiagnosticsBundleTests 中核对 Cleanup 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the cleanup scenario in DiagnosticsBundleTests within the supplied test conditions.</para>
    /// </summary>
    [TestCleanup] public void Cleanup() { SqliteConnection.ClearAllPools(); if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
    private HostApplicationBuilder Builder(Action<DfuiDiagnosticsBundleOptions>? configure = null)
    {
        var builder = DfuiHost.CreateApplicationBuilder(configure: o => o.AppId = "Diagnostics.Test");
        builder.Services.ConfigureDfuiStorage(o => o.DataDirectory = Path.Combine(_directory, "data"));
        builder.Services.AddDfuiDiagnosticsBundles(configure);
        return builder;
    }
    private string Destination(string name = "support") => Path.Combine(_directory, name + ".zip");
    private static string Read(ZipArchive zip, string name) { using var reader = new StreamReader(zip.GetEntry(name)!.Open()); return reader.ReadToEnd(); }
    private static JsonDocument Json(ZipArchive zip, string name) => JsonDocument.Parse(Read(zip, name));

    /// <summary>
    /// 在 DiagnosticsBundle 场景下核对 <c>result.SizeBytes</c>，期望结果为 <c>new FileInfo(result.FilePath).Length</c>。
    /// <para>Checks that Real Config Logs And Sqlite Export Only Support Fields by comparing <c>result.SizeBytes</c> with <c>new FileInfo(result.FilePath).Length</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RealConfigLogsAndSqliteExportOnlySupportFields()
    {
        var builder = Builder(); builder.AddDfuiSqlite(o => o.EnableAuditHashChain = true);
        builder.Services.AddDfuiSqliteAudit().AddDfuiSqliteTelemetry();
        using var host = builder.Build();
        await host.StartAsync().ConfigureAwait(false);
        try
        {
        var settings = host.Services.GetRequiredService<IDfuiConfigStore>();
        await settings.UpdateAsync(s => { s.LastSignedInAccount = "private-account-sentinel";
            s.CustomSections["credentials"] = JsonSerializer.SerializeToElement(new { nested = new[] { "private-token-sentinel" }, pin = 9428476837261501L });
            s.AdditionalProperties["unexpected"] = JsonSerializer.SerializeToElement("private-extension-sentinel"); }).ConfigureAwait(false);
        host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("private-category-sentinel")
            .LogError(new InvalidOperationException("private-exception-sentinel"), "private-message-sentinel");
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await store.InitializeAsync().ConfigureAwait(false);
        Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("private-audit-sentinel", "Engineer", "Fixture", "station"));
        await store.FlushAsync().ConfigureAwait(false);
        var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination(),
            new() { RasterizationScale = 1.25, IsHighContrast = false }).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(result.FilePath);
        string all = string.Join("\n", zip.Entries.Select(e => Read(zip, e.FullName)));
        foreach (string secret in new[] { "private-account-sentinel", "private-token-sentinel", "9428476837261501", "private-extension-sentinel",
            "private-category-sentinel", "private-exception-sentinel", "private-message-sentinel", "private-audit-sentinel", store.DatabasePath })
            Assert.IsFalse(all.Contains(secret, StringComparison.Ordinal), secret);
        Assert.IsTrue(zip.Entries.Any(e => e.FullName.StartsWith("logs/", StringComparison.Ordinal)));
        using var config = Json(zip, "configuration.json"); Assert.IsTrue(config.RootElement.GetProperty("accountConfigured").GetBoolean());
        using var environment = Json(zip, "environment.json"); Assert.AreEqual(1.25, environment.RootElement.GetProperty("rasterizationScale").GetDouble());
        using var sqlite = Json(zip, "sources/sqlite.json");
        Assert.IsTrue(sqlite.RootElement.GetProperty("auditIntegrity").GetProperty("isValid").GetBoolean());
        Assert.IsTrue(sqlite.RootElement.GetProperty("auditRowCount").GetInt64() >= 1);
        using var manifest = Json(zip, "manifest.json");
        foreach (var entry in manifest.RootElement.GetProperty("files").EnumerateArray())
        {
            string content = Read(zip, entry.GetProperty("name").GetString()!);
            Assert.AreEqual(entry.GetProperty("sha256").GetString(), Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))).ToLowerInvariant());
        }
        Assert.AreEqual(zip.Entries.Count, result.EntryCount); Assert.AreEqual(new FileInfo(result.FilePath).Length, result.SizeBytes);
        }
        finally { await host.StopAsync().ConfigureAwait(false); }
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 RegistrationIsIdempotentAndDoesNotForceTheOrdinarySqlitePackage，核对触发条件和可观察结果。
    /// <para>Checks that registration Is Idempotent And Does Not Force The Ordinary Sqlite Package.</para>
    /// </summary>
    [TestMethod]
    public void RegistrationIsIdempotentAndDoesNotForceTheOrdinarySqlitePackage()
    {
        var builder = Builder(); builder.Services.AddDfuiDiagnosticsBundles().AddDfuiDiagnosticsBundles();
        builder.Services.AddDfuiSqlite().AddDfuiSqlite();
        using var host = builder.Build();
        Assert.AreSame(host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>(), host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>());
        Assert.AreEqual(1, host.Services.GetServices<IDfuiDiagnosticsSource>().Count(s => s.Name == "sqlite"));
        Assert.IsFalse(typeof(IDfuiDiagnosticsBundleService).Assembly.GetReferencedAssemblies().Any(a => a.Name == "WinUI.DFUI.Storage.Sqlite"));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 UnstartedSqliteIsReportedWithoutCreatingADatabase，核对触发条件和可观察结果。
    /// <para>Checks that unstarted Sqlite Is Reported Without Creating ADatabase.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnstartedSqliteIsReportedWithoutCreatingADatabase()
    {
        var builder = Builder(); builder.AddDfuiSqlite(); using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        Assert.IsFalse(store.IsInitialized); Assert.IsFalse(File.Exists(store.DatabasePath));
        using var zip = ZipFile.OpenRead(Destination()); using var section = Json(zip, "sources/sqlite.json");
        Assert.AreEqual("not_started", section.RootElement.GetProperty("status").GetString());
    }

    /// <summary>
    /// 在 DiagnosticsBundle 场景下核对 <c>zip.Entries.Count</c>，期望结果为 <c>3</c>。
    /// <para>Checks that Bundle Without Sqlite Still Exports Environment And Config by comparing <c>zip.Entries.Count</c> with <c>3</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task BundleWithoutSqliteStillExportsEnvironmentAndConfig()
    {
        using var host = Builder().Build();
        await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); using var manifest = Json(zip, "manifest.json");
        Assert.AreEqual(0, manifest.RootElement.GetProperty("sources").GetArrayLength());
        Assert.AreEqual(3, zip.Entries.Count);
    }

    /// <summary>
    /// 检查 DiagnosticsBundle 场景结束时 <c>Directory.Exists(_directory)</c> 为假。
    /// <para>Checks that Cancel Before Starting Creates No Output. The final condition <c>Directory.Exists(_directory)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelBeforeStartingCreatesNoOutput()
    {
        using var host = Builder().Build(); using var cancel = new CancellationTokenSource(); cancel.Cancel();
        try { await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination(), cancellationToken: cancel.Token).ConfigureAwait(false); Assert.Fail("Export ignored cancellation."); }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
        Assert.IsFalse(Directory.Exists(_directory));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 CancelDuringCapturePreservesExistingDestinationAndRemovesTemporaryZip，核对触发条件和可观察结果。
    /// <para>Checks that cancel During Capture Preserves Existing Destination And Removes Temporary Zip.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task CancelDuringCapturePreservesExistingDestinationAndRemovesTemporaryZip()
    {
        var gate = new GateSource(); var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(gate);
        using var host = builder.Build(); Directory.CreateDirectory(_directory); File.WriteAllText(Destination(), "original");
        using var cancel = new CancellationTokenSource();
        var export = host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination(), overwrite: true, cancellationToken: cancel.Token);
        await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); cancel.Cancel();
        try { await export.ConfigureAwait(false); Assert.Fail("Export ignored cancellation."); } catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
        Assert.AreEqual("original", File.ReadAllText(Destination()));
        Assert.AreEqual(0, Directory.GetFiles(_directory, ".dfui-diagnostics-*.tmp").Length);
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 FailedSourcesProduceExplicitPartialStatusWithoutExceptionText，核对触发条件和可观察结果。
    /// <para>Checks that failed Sources Produce Explicit Partial Status Without Exception Text.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.IOException">当前状态无法完成 FailedSourcesProduceExplicitPartialStatusWithoutExceptionText 所要求的操作。 / The current state prevents completion of failed sources produce explicit partial status without exception text.</exception>
    [TestMethod]
    public async Task FailedSourcesProduceExplicitPartialStatusWithoutExceptionText()
    {
        var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(new FixtureSource("fixture", _ => throw new IOException("private-source-error")));
        using var host = builder.Build(); var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        CollectionAssert.Contains(result.Warnings.ToArray(), "source_unavailable:fixture");
        using var zip = ZipFile.OpenRead(Destination()); string manifest = Read(zip, "manifest.json");
        Assert.IsTrue(manifest.Contains("unavailable", StringComparison.Ordinal)); Assert.IsFalse(manifest.Contains("private-source-error", StringComparison.Ordinal));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 ExistingOutputRequiresExplicitOverwrite，核对触发条件和可观察结果。
    /// <para>Checks that existing Output Requires Explicit Overwrite.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExistingOutputRequiresExplicitOverwrite()
    {
        using var host = Builder().Build(); Directory.CreateDirectory(_directory); File.WriteAllText(Destination(), "original");
        var service = host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>();
        await Assert.ThrowsExactlyAsync<IOException>(() => service.ExportAsync(Destination())).ConfigureAwait(false);
        Assert.AreEqual("original", File.ReadAllText(Destination()));
        await service.ExportAsync(Destination(), overwrite: true).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); Assert.IsNotNull(zip.GetEntry("manifest.json"));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 LogTextRequiresAnExplicitScrubberAndItsFailureNeverFallsBackToRawText，核对触发条件和可观察结果。
    /// <para>Checks that log Text Requires An Explicit Scrubber And Its Failure Never Falls Back To Raw Text.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.IOException">当前状态无法完成 LogTextRequiresAnExplicitScrubberAndItsFailureNeverFallsBackToRawText 所要求的操作。 / The current state prevents completion of log text requires an explicit scrubber and its failure never falls back to raw text.</exception>
    [TestMethod]
    public async Task LogTextRequiresAnExplicitScrubberAndItsFailureNeverFallsBackToRawText()
    {
        var builder = Builder(o => o.LogTextRedactor = text => text.Contains("exception", StringComparison.Ordinal) ? throw new IOException("private-redactor-error") : "scrubbed-message");
        using var host = builder.Build();
        host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("fixture").LogError(new InvalidOperationException("private-exception"), "private-message");
        var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); string logs = string.Join("\n", zip.Entries.Where(e => e.FullName.StartsWith("logs/", StringComparison.Ordinal)).Select(e => Read(zip, e.FullName)));
        Assert.IsTrue(logs.Contains("scrubbed-message", StringComparison.Ordinal)); Assert.IsFalse(logs.Contains("private-", StringComparison.Ordinal));
        CollectionAssert.Contains(result.Warnings.ToArray(), "log_redactor_failed");
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 LogCollectionBoundsRecordsAndSkipsPartialJson，核对触发条件和可观察结果。
    /// <para>Checks that log Collection Bounds Records And Skips Partial Json.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LogCollectionBoundsRecordsAndSkipsPartialJson()
    {
        using var host = Builder(o => { o.MaximumLogFileBytes = 1024; o.MaximumTotalLogBytes = 2048; o.MaximumLogFiles = 2; o.MaximumLogRecords = 3; }).Build();
        string logs = Path.Combine(_directory, "data", "logs"); Directory.CreateDirectory(logs);
        var lines = Enumerable.Range(0, 10).Select(index => JsonSerializer.Serialize(new { utc = DateTimeOffset.UtcNow, level = "Error", eventId = index, category = "fixture", message = "secret" }));
        File.WriteAllText(Path.Combine(logs, "Diagnostics.Test-fixture.jsonl"), "{broken}\n" + string.Join("\n", lines) + "\n{partial");
        var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); int count = 0; var eventIds = new List<int>();
        foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("logs/", StringComparison.Ordinal)))
        {
            Assert.IsTrue(entry.Length <= 1024);
            foreach (string line in Read(zip, entry.FullName).Split('\n', StringSplitOptions.RemoveEmptyEntries))
            { using var row = JsonDocument.Parse(line); eventIds.Add(row.RootElement.GetProperty("eventId").GetInt32()); count++; }
        }
        Assert.IsTrue(count is > 0 and <= 3); Assert.IsTrue(result.Warnings.Count > 0);
        CollectionAssert.AreEqual(new[] { 7, 8, 9 }, eventIds.ToArray());
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 AuditReadFailureRetainsStatisticsWithExplicitPartialStatus，核对触发条件和可观察结果。
    /// <para>Checks that audit Read Failure Retains Statistics With Explicit Partial Status.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task AuditReadFailureRetainsStatisticsWithExplicitPartialStatus()
    {
        var builder = Builder(); builder.AddDfuiSqlite(); builder.Services.AddSingleton<IDfuiAuditStore>(new UnavailableAudit());
        using var host = builder.Build(); await host.Services.GetRequiredService<IDfuiSqliteStore>().InitializeAsync().ConfigureAwait(false);
        var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); using var summary = Json(zip, "sources/sqlite.json");
        Assert.AreEqual("partial", summary.RootElement.GetProperty("status").GetString());
        Assert.AreEqual("unavailable", summary.RootElement.GetProperty("auditStatus").GetString());
        Assert.IsTrue(summary.RootElement.GetProperty("fileSizeBytes").GetInt64() >= 0);
        CollectionAssert.Contains(result.Warnings.ToArray(), "source_status:sqlite:partial");
        Assert.IsFalse(Read(zip, "manifest.json").Contains("private-audit-error", StringComparison.Ordinal));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 OversizedSourceIsLimitedWithoutPublishingItsPayload，核对触发条件和可观察结果。
    /// <para>Checks that oversized Source Is Limited Without Publishing Its Payload.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OversizedSourceIsLimitedWithoutPublishingItsPayload()
    {
        var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(new FixtureSource("large", _ => Task.FromResult(JsonSerializer.SerializeToElement(new string('X', 2 * 1024 * 1024)))));
        using var host = builder.Build(); var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); Assert.IsNull(zip.GetEntry("sources/large.json"));
        CollectionAssert.Contains(result.Warnings.ToArray(), "source_unavailable:large");
        Assert.IsTrue(result.SizeBytes < 1024 * 1024);
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 拒绝不符合约束的输入，预期抛出 ArgumentOutOfRangeException。
    /// <para>Checks that Unsafe Source Names And Invalid Requests Are Rejected by requiring ArgumentOutOfRangeException.</para>
    /// </summary>
    [TestMethod]
    public void UnsafeSourceNamesAndInvalidRequestsAreRejected()
    {
        var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(new FixtureSource("../escape", _ => Task.FromResult(JsonSerializer.SerializeToElement(new { count = 1 }))));
        using var host = builder.Build(); Assert.ThrowsExactly<ArgumentException>(() => host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>());
        using var clean = Builder().Build(); var service = clean.Services.GetRequiredService<IDfuiDiagnosticsBundleService>();
        Assert.ThrowsExactly<ArgumentException>(() => service.ExportAsync("relative.zip"));
        Assert.ThrowsExactly<ArgumentException>(() => service.ExportAsync(Path.Combine(_directory, "support.db")));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => service.ExportAsync(Destination(), new() { RasterizationScale = double.NaN }));
    }

    /// <summary>
    /// 验证 DiagnosticsBundleTests 的场景 ExportYieldsTheActualCallerDispatcherDuringCapture，核对触发条件和可观察结果。
    /// <para>Checks that export Yields The Actual Caller Dispatcher During Capture.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task ExportYieldsTheActualCallerDispatcherDuringCapture()
    {
        var gate = new GateSource(); var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(gate);
        using var host = builder.Build(); var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread(); dispatcher.Attach(controller.DispatcherQueue);
        using var cancel = new CancellationTokenSource(); Task<DfuiDiagnosticsBundleResult>? pending = null;
        try
        {
            int callerThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId).ConfigureAwait(false);
            pending = await dispatcher.EnqueueAsync<Task<DfuiDiagnosticsBundleResult>>(() => host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>()
                .ExportAsync(Destination(), cancellationToken: cancel.Token)).WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
            await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
            Assert.AreNotEqual(callerThread, gate.CaptureThread);
            Assert.IsTrue(await dispatcher.EnqueueAsync(() => !pending.IsCompleted).WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false));
        }
        finally
        {
            cancel.Cancel();
            try { if (pending is not null) await pending.ConfigureAwait(false); } catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
            await controller.ShutdownQueueAsync().AsTask().ConfigureAwait(false);
        }
    }

    private sealed class FixtureSource(string name, Func<CancellationToken, Task<JsonElement>> capture) : IDfuiDiagnosticsSource
    {
    /// <summary>
    /// 由当前实例的 <c>name</c> 计算，读取时以 FixtureSource 的状态为准。
    /// <para>Derived from <c>name</c> in the current FixtureSource context.</para>
    /// </summary>
    public string Name => name;
    /// <summary>
    /// 在 FixtureSource 中核对 Capture 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the capture scenario in FixtureSource within the supplied test conditions.</para>
    /// </summary>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
    public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) => capture(cancellationToken); }
    private sealed class GateSource : IDfuiDiagnosticsSource
    {
        /// <summary>
        /// 记录 GateSource 场景中的 Name，用于核对预期和实际行为。
        /// <para>Captures name for comparing expected and observed behavior in GateSource.</para>
        /// </summary>
        public string Name => "gate";
        /// <summary>
        /// 记录 GateSource 场景中的 CaptureThread，用于核对预期和实际行为。
        /// <para>Captures capture thread for comparing expected and observed behavior in GateSource.</para>
        /// </summary>
        public int CaptureThread { get; private set; }
        /// <summary>
        /// 标记测试调用已到达指定位置，供并发用例同步。
        /// <para>Signals arrival at the test checkpoint for concurrency coordination.</para>
        /// </summary>
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        /// <summary>
        /// 在 GateSource 中核对 Capture 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the capture scenario in GateSource within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 CaptureAsync 的处理结果。 / Await for the result of capture.</returns>
        public async Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
        { CaptureThread = Environment.CurrentManagedThreadId; Entered.TrySetResult(); await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false); return default; }
    }
    private sealed class UnavailableAudit : IDfuiAuditStore
    {
        /// <summary>
        /// 在 UnavailableAudit 中核对 Enqueue Audit 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the enqueue audit scenario in UnavailableAudit within the supplied test conditions.</para>
        /// </summary>
        /// <param name="account">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
        /// <param name="role">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
        /// <param name="action">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
        /// <param name="target">传给 EnqueueAudit 的 string 输入。 / string input to EnqueueAudit.</param>
        /// <param name="detail">传给 EnqueueAudit 的 string 输入。省略时为 <c>""</c>。 / string input to EnqueueAudit. Defaults to <c>""</c>.</param>
        /// <param name="timestampUtc">用于跨时区比较事件先后的 UTC 时间。省略时为 <c>null</c>。 / UTC event time for ordering records across time zones. Defaults to <c>null</c>.</param>
        /// <returns>满足 EnqueueAudit 判定条件时为真。 / True when the enqueue audit condition holds.</returns>
        public bool EnqueueAudit(string account, string role, string action, string target, string detail = "", DateTimeOffset? timestampUtc = null) => false;
        /// <summary>
        /// 在 UnavailableAudit 中核对 Query Recent Audit 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the query recent audit scenario in UnavailableAudit within the supplied test conditions.</para>
        /// </summary>
        /// <param name="limit">传给 QueryRecentAuditAsync 的 int 输入。省略时为 <c>50</c>。 / int input to QueryRecentAuditAsync. Defaults to <c>50</c>.</param>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 QueryRecentAuditAsync 的处理结果。 / Await for the result of query recent audit.</returns>
        public Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditAsync(int limit = 50, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DfuiAuditRecord>>([]);
        /// <summary>
        /// 在 UnavailableAudit 中核对 Verify Integrity 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the verify integrity scenario in UnavailableAudit within the supplied test conditions.</para>
        /// </summary>
        /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 VerifyIntegrityAsync 的处理结果。 / Await for the result of verify integrity.</returns>
        public Task<DfuiAuditIntegrityReport> VerifyIntegrityAsync(CancellationToken cancellationToken = default) => Task.FromException<DfuiAuditIntegrityReport>(new IOException("private-audit-error"));
    }
}
