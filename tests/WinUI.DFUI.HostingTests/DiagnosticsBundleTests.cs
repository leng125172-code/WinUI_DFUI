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

[TestClass]
public sealed class DiagnosticsBundleTests
{
    private string _directory = null!;
    [TestInitialize] public void Initialize() => _directory = Path.Combine(Path.GetTempPath(), "dfui-bundle-" + Guid.NewGuid().ToString("N"));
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

    [TestMethod]
    public async Task BundleWithoutSqliteStillExportsEnvironmentAndConfig()
    {
        using var host = Builder().Build();
        await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); using var manifest = Json(zip, "manifest.json");
        Assert.AreEqual(0, manifest.RootElement.GetProperty("sources").GetArrayLength());
        Assert.AreEqual(3, zip.Entries.Count);
    }

    [TestMethod]
    public async Task CancelBeforeStartingCreatesNoOutput()
    {
        using var host = Builder().Build(); using var cancel = new CancellationTokenSource(); cancel.Cancel();
        try { await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination(), cancellationToken: cancel.Token).ConfigureAwait(false); Assert.Fail("Export ignored cancellation."); }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested) { }
        Assert.IsFalse(Directory.Exists(_directory));
    }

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

    [TestMethod]
    public async Task FailedSourcesProduceExplicitPartialStatusWithoutExceptionText()
    {
        var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(new FixtureSource("fixture", _ => throw new IOException("private-source-error")));
        using var host = builder.Build(); var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        CollectionAssert.Contains(result.Warnings.ToArray(), "source_unavailable:fixture");
        using var zip = ZipFile.OpenRead(Destination()); string manifest = Read(zip, "manifest.json");
        Assert.IsTrue(manifest.Contains("unavailable", StringComparison.Ordinal)); Assert.IsFalse(manifest.Contains("private-source-error", StringComparison.Ordinal));
    }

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

    [TestMethod]
    public async Task OversizedSourceIsLimitedWithoutPublishingItsPayload()
    {
        var builder = Builder(); builder.Services.AddSingleton<IDfuiDiagnosticsSource>(new FixtureSource("large", _ => Task.FromResult(JsonSerializer.SerializeToElement(new string('X', 2 * 1024 * 1024)))));
        using var host = builder.Build(); var result = await host.Services.GetRequiredService<IDfuiDiagnosticsBundleService>().ExportAsync(Destination()).ConfigureAwait(false);
        using var zip = ZipFile.OpenRead(Destination()); Assert.IsNull(zip.GetEntry("sources/large.json"));
        CollectionAssert.Contains(result.Warnings.ToArray(), "source_unavailable:large");
        Assert.IsTrue(result.SizeBytes < 1024 * 1024);
    }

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
    { public string Name => name; public Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default) => capture(cancellationToken); }
    private sealed class GateSource : IDfuiDiagnosticsSource
    {
        public string Name => "gate";
        public int CaptureThread { get; private set; }
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<JsonElement> CaptureAsync(CancellationToken cancellationToken = default)
        { CaptureThread = Environment.CurrentManagedThreadId; Entered.TrySetResult(); await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false); return default; }
    }
    private sealed class UnavailableAudit : IDfuiAuditStore
    {
        public bool EnqueueAudit(string account, string role, string action, string target, string detail = "", DateTimeOffset? timestampUtc = null) => false;
        public Task<IReadOnlyList<DfuiAuditRecord>> QueryRecentAuditAsync(int limit = 50, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<DfuiAuditRecord>>([]);
        public Task<DfuiAuditIntegrityReport> VerifyIntegrityAsync(CancellationToken cancellationToken = default) => Task.FromException<DfuiAuditIntegrityReport>(new IOException("private-audit-error"));
    }
}
