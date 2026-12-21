// ============================================================================
// 文件名称 / File Name   : HostingTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Hosting 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Hosting.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 通过独立用例核对宿主服务与生命周期。
//                          Checks host service lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;

[assembly: DoNotParallelize]

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 Hosting 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Hosting.</para>
/// </summary>
[TestClass]
public sealed class HostingTests
{
    private string testDirectory = null!;

    /// <summary>
    /// 在 HostingTests 中核对 Choose Test Directory 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the choose test directory scenario in HostingTests within the supplied test conditions.</para>
    /// </summary>
    [TestInitialize]
    public void ChooseTestDirectory() =>
        testDirectory = Path.Combine(Path.GetTempPath(), $"dfui-test-{Guid.NewGuid():N}");

    /// <summary>
    /// 在 HostingTests 中核对 Remove Test Directory 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the remove test directory scenario in HostingTests within the supplied test conditions.</para>
    /// </summary>
    [TestCleanup]
    public void RemoveTestDirectory()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(testDirectory))
            Directory.Delete(testDirectory, recursive: true);
    }

    private HostApplicationBuilder CreateTestBuilder(bool sqlite = false)
    {
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = testDirectory);
        if (sqlite)
        {
            builder.AddDfuiSqlite();
            builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        }
        return builder;
    }

    /// <summary>
    /// 验证 HostingTests 的场景 CoreServicesBindAndUseExecutableContentRoot，核对触发条件和可观察结果。
    /// <para>Checks that core Services Bind And Use Executable Content Root.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "DfuiHost registers core hosting services and ContentRootPath")]
    public Task CoreServicesBindAndUseExecutableContentRoot()
    {
        var builder = CreateTestBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Dfui:AppId"] = "Line-A.Test",
            ["Dfui:DisplayName"] = "装配线 A 测试",
            ["Dfui:ShutdownTimeout"] = "00:00:08"
        });
        using var host = builder.Build();
        var env = host.Services.GetRequiredService<IHostEnvironment>();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var runner = host.Services.GetRequiredService<IDfuiStartupRunner>();
        var theme = host.Services.GetRequiredService<IDfuiThemeService>();
        var opts = host.Services.GetRequiredService<IOptions<DfuiHostOptions>>().Value;

        Assert.IsTrue(string.Equals(env.ContentRootPath.TrimEnd('\\'), AppContext.BaseDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase),
            $"Unexpected ContentRootPath: {env.ContentRootPath}");
        Assert.IsTrue(!dispatcher.IsAttached, "Dispatcher should not be attached headlessly.");
        Assert.IsTrue(runner is not null, "Startup runner missing.");
        Assert.IsTrue(theme.CurrentMode == DfuiThemeMode.Light, $"Unexpected default theme: {theme.CurrentMode}");
        Assert.IsTrue(theme.AccentColor == DfuiAccentPresets.SignalYellow, "Default accent should be SignalYellow.");
        Windows.UI.Color? notifiedAccent = null;
        theme.AccentColorChanged += (_, c) => notifiedAccent = c;
        theme.SetTheme(DfuiThemeMode.Dark);
        theme.SetAccentColor(DfuiAccentPresets.ProtocolCyan);
        Assert.IsTrue(theme.CurrentMode == DfuiThemeMode.Dark, "SetTheme(Dark) did not update CurrentMode.");
        Assert.IsTrue(theme.AccentColor == DfuiAccentPresets.ProtocolCyan && notifiedAccent == DfuiAccentPresets.ProtocolCyan,
            "SetAccentColor did not update AccentColor or fire event.");
        var registry = host.Services.GetRequiredService<IDfuiPageRegistry>();
        var factory = host.Services.GetRequiredService<IDfuiPageFactory>();
        Assert.IsTrue(registry is not null && factory is not null, "Page registry/factory missing from DI.");
        Assert.IsTrue(opts.AppId == "Line-A.Test" && opts.DisplayName == "装配线 A 测试", "Application identity and display name did not bind.");
        Assert.IsTrue(Path.GetFileName(new DfuiStorageOptions().ResolveApplicationDataDirectory(opts)) == opts.AppId, "Unpackaged storage did not use AppId.");
        opts.DisplayName = "工作台新名称";
        Assert.IsTrue(Path.GetFileName(new DfuiStorageOptions().ResolveApplicationDataDirectory(opts)) == opts.AppId, "A localized name changed the storage path.");
        Assert.IsTrue(opts.ShutdownTimeout == TimeSpan.FromSeconds(8), $"Unexpected ShutdownTimeout: {opts.ShutdownTimeout}");
        return Task.CompletedTask;
    }

    /// <summary>
    /// 验证 HostingTests 的场景 StartupTaskIsSharedAndReportsMonotonicProgress，核对触发条件和可观察结果。
    /// <para>Checks that startup Task Is Shared And Reports Monotonic Progress.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "AddDfuiStartupTask shares singleton instance and executes in Order with monotonic progress")]
    public async Task StartupTaskIsSharedAndReportsMonotonicProgress()
    {
        var orderLog = new List<string>();
        var progressValues = new List<double>();
        var statuses = new List<string>();

        var builder = CreateTestBuilder();
        builder.Services.AddSingleton(orderLog);
        builder.Services.AddDfuiStartupTask<SecondStageTask>();
        builder.Services.AddDfuiStartupTask<FirstStageTask>();
        using var host = builder.Build();

        var firstDirect = host.Services.GetRequiredService<FirstStageTask>();
        var allTasks = host.Services.GetServices<IDfuiStartupTask>().ToArray();
        Assert.IsTrue(allTasks.Any(t => ReferenceEquals(t, firstDirect)), "AddDfuiStartupTask must share singleton instance.");

        var runner = host.Services.GetRequiredService<IDfuiStartupRunner>();
        await runner.RunAsync((value, status) =>
        {
            progressValues.Add(value);
            statuses.Add(status);
        });

        Assert.IsTrue(orderLog.SequenceEqual(["first", "second"]), $"Expected [first, second], got [{string.Join(", ", orderLog)}]");
        Assert.IsTrue(progressValues.Count >= 4, $"Expected >=4 progress updates, got {progressValues.Count}");
        for (int i = 1; i < progressValues.Count; i++)
        {
            Assert.IsTrue(progressValues[i] >= progressValues[i - 1],
                $"Progress regressed from {progressValues[i - 1]} to {progressValues[i]}");
        }
        Assert.IsTrue(progressValues.All(v => v >= 0.0 && v <= 1.0), "Progress out of [0, 1] range.");
        Assert.IsTrue(statuses.Contains("stage-1") && statuses.Contains("stage-2"), "Missing expected status messages.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FailedStartupCanBeRetried，核对触发条件和可观察结果。
    /// <para>Checks that failed Startup Can Be Retried.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "DfuiStartupRunner propagates failure and supports retry")]
    public async Task FailedStartupCanBeRetried()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiStartupTask<FlakyStageTask>();
        using var host = builder.Build();

        var runner = host.Services.GetRequiredService<IDfuiStartupRunner>();
        bool threw = false;
        try
        {
            await runner.RunAsync((_, _) => { });
        }
        catch (IOException)
        {
            threw = true;
        }
        Assert.IsTrue(threw, "Expected first run to throw IOException.");

        await runner.RunAsync((_, _) => { });
        Assert.IsTrue(host.Services.GetRequiredService<FlakyStageTask>().Attempts == 2, "Expected 2 attempts after retry.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 HostStopsBackgroundService，核对触发条件和可观察结果。
    /// <para>Checks that host Stops Background Service.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "IHost starts and gracefully stops BackgroundService")]
    public async Task HostStopsBackgroundService()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddSingleton<ProbeHostedService>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<ProbeHostedService>());
        using var host = builder.Build();

        var probe = host.Services.GetRequiredService<ProbeHostedService>();
        await host.StartAsync();
        await probe.Started.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.IsTrue(probe.IsRunning, "Hosted service should be running after StartAsync.");

        await host.StopAsync();
        Assert.IsTrue(!probe.IsRunning, "Hosted service should be stopped after StopAsync.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 UnattachedDispatcherRejectsQueuedWork，核对触发条件和可观察结果。
    /// <para>Checks that unattached Dispatcher Rejects Queued Work.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Unattached IDfuiDispatcher rejects EnqueueAsync cleanly")]
    public async Task UnattachedDispatcherRejectsQueuedWork()
    {
        var builder = CreateTestBuilder();
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        bool threw = false;
        try
        {
            await dispatcher.EnqueueAsync(() => { });
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Assert.IsTrue(threw, "Expected InvalidOperationException when unattached.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuthenticationEnforcesRolesLockAndSignOut，核对触发条件和可观察结果。
    /// <para>Checks that authentication Enforces Roles Lock And Sign Out.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "IDfuiAuthService enforces custom authenticator, role hierarchy, lock and sign out")]
    public async Task AuthenticationEnforcesRolesLockAndSignOut()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        using var host = builder.Build();

        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        Assert.IsTrue(!auth.IsAuthenticated && auth.IsLocked, "Initial auth state must be unauthenticated and locked.");
        Assert.IsTrue(!auth.HasRole(DfuiRole.Operator), "Unauthenticated user must not satisfy Operator role.");

        var bad = await auth.SignInAsync(new DfuiLoginRequest(DfuiLoginKind.Password, "OP-01", "wrong"));
        Assert.IsTrue(!bad.Succeeded && !auth.IsAuthenticated, "Wrong password must fail.");

        var op = await auth.SignInAsync(new DfuiLoginRequest(DfuiLoginKind.Password, "OP-01", "ok"));
        Assert.IsTrue(op.Succeeded && auth.IsAuthenticated && !auth.IsLocked, "Operator sign-in must succeed and unlock.");
        Assert.IsTrue(auth.HasRole(DfuiRole.Operator) && !auth.HasRole(DfuiRole.Engineer), "Operator must not have Engineer role.");

        auth.Lock();
        Assert.IsTrue(auth.IsLocked && auth.IsAuthenticated, "Lock must preserve session while locking UI.");

        var eng = await auth.SignInAsync(new DfuiLoginRequest(DfuiLoginKind.Password, "ENG-02", "ok"));
        Assert.IsTrue(eng.Succeeded && !auth.IsLocked && auth.HasRole(DfuiRole.Engineer) && !auth.HasRole(DfuiRole.Administrator),
            "Engineer sign-in must satisfy Operator/Engineer but not Administrator.");

        auth.SignOut();
        Assert.IsTrue(!auth.IsAuthenticated && auth.IsLocked && !auth.HasRole(DfuiRole.Operator), "SignOut must clear session and lock.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuthorizationGrantsAreHostLocalAndCaseSensitive，核对触发条件和可观察结果。
    /// <para>Checks that authorization Grants Are Host Local And Case Sensitive.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Named operation grants are host-local, case-sensitive, and composed with roles and lock state")]
    public async Task AuthorizationGrantsAreHostLocalAndCaseSensitive()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.Configure<DfuiAuthorizationOptions>(options =>
        {
            options.Grant(DfuiRole.Administrator, "Alarm.Ack");
            options.Grant(DfuiRole.Operator, "Alarm.Ack");
            options.Grant(DfuiRole.Engineer, "Recipe.Edit");
        });
        using var host = builder.Build();
        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        var access = host.Services.GetRequiredService<IDfuiAuthorizationService>();
        Assert.IsTrue(access.IsAuthorized() && !access.IsAuthorized(requiredPermission: "Alarm.Ack"), "Signed-out access was not denied.");
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded, "Operator sign-in failed.");
        Assert.IsTrue(access.IsAuthorized(requiredPermission: "Alarm.Ack") && !access.IsAuthorized(DfuiRole.Engineer, "Alarm.Ack")
            && !access.IsAuthorized(requiredPermission: "Recipe.Edit"), "Role and permission requirements were not both checked.");
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "ENG-02", "ok"))).Succeeded, "Engineer sign-in failed.");
        Assert.IsTrue(access.IsAuthorized(DfuiRole.Engineer, "Recipe.Edit") && access.IsAuthorized(requiredPermission: "Alarm.Ack"),
            "Successive role grants did not follow the hierarchy.");
        Assert.IsTrue(!access.IsAuthorized(requiredPermission: "recipe.edit") && !access.IsAuthorized(requiredPermission: " Recipe.Edit")
            && !access.IsAuthorized(requiredPermission: "Unknown"), "The default policy granted an unknown or malformed permission.");
        auth.Lock();
        Assert.IsTrue(!access.IsAuthorized(requiredPermission: "Recipe.Edit") && !access.IsAuthorized(DfuiRole.Operator),
            "Lock left access to a named operation or role.");
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "ENG-02", "ok"))).Succeeded
            && access.IsAuthorized(requiredPermission: "Recipe.Edit"), "Reauthentication did not restore the permission.");
        auth.SignOut();
        Assert.IsTrue(!access.IsAuthorized(requiredPermission: "Alarm.Ack"), "Sign-out left a named permission active.");

        var otherBuilder = CreateTestBuilder();
        otherBuilder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        using var other = otherBuilder.Build();
        Assert.IsTrue((await other.Services.GetRequiredService<IDfuiAuthService>()
            .SignInAsync(new(DfuiLoginKind.Password, "ENG-02", "ok"))).Succeeded, "Second host sign-in failed.");
        Assert.IsTrue(!other.Services.GetRequiredService<IDfuiAuthorizationService>().IsAuthorized(requiredPermission: "Recipe.Edit"),
            "A named grant leaked into another host.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 OperationPolicyDeniesOnFailure，核对触发条件和可观察结果。
    /// <para>Checks that operation Policy Denies On Failure.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "A custom operation policy can deny accounts and fails closed if evaluation fails")]
    public async Task OperationPolicyDeniesOnFailure()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.AddDfuiAuthorizationPolicy<TestOperationPolicy>();
        using var host = builder.Build();
        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        var access = host.Services.GetRequiredService<IDfuiAuthorizationService>();
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded, "Operator sign-in failed.");
        Assert.IsTrue(!access.IsAuthorized(requiredPermission: "Fixture.Allow"), "The custom account filter was bypassed.");
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "ENG-02", "ok"))).Succeeded, "Engineer sign-in failed.");
        Assert.IsTrue(access.IsAuthorized(requiredPermission: "Fixture.Allow") && !access.IsAuthorized(requiredPermission: "Fixture.Throw"),
            "The custom policy did not grant the matching account or deny a failed check.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 ConfigPersistsAndRecoversFromBackup，核对触发条件和可观察结果。
    /// <para>Checks that config Persists And Recovers From Backup.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "IDfuiConfigStore persists atomically, supports custom sections and recovers from backup")]
    public async Task ConfigPersistsAndRecoversFromBackup()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"dfui-cfg-{Guid.NewGuid():N}");
        try
        {
            var builder = CreateTestBuilder();
            builder.Services.ConfigureDfuiStorage(o => o.DataDirectory = tempDir);
            using (var host = builder.Build())
            {
                var store = host.Services.GetRequiredService<IDfuiConfigStore>();
                await store.LoadAsync();
                await store.UpdateAsync(s =>
                {
                    s.ThemeMode = DfuiThemeMode.Dark;
                    s.AccentColorHex = "#FF00D9F5";
                    s.IsNavigationRailPinned = true;
                });
                await store.SetSectionAsync("PlcGateway", new PlcTestConfig("192.168.10.20", 502));
                await store.SaveAsync();
                Assert.IsTrue(File.Exists(store.FilePath), "Config JSON file must exist on disk.");
                await File.WriteAllTextAsync(store.FilePath, "{invalid json");
            }

            // Reload in a brand new IHost instance
            var builder2 = CreateTestBuilder();
            builder2.Services.ConfigureDfuiStorage(o => o.DataDirectory = tempDir);
            using (var host2 = builder2.Build())
            {
                var store2 = host2.Services.GetRequiredService<IDfuiConfigStore>();
                var loaded = await store2.LoadAsync();
                Assert.IsTrue(loaded.ThemeMode == DfuiThemeMode.Dark, $"Expected Dark, got {loaded.ThemeMode}");
                Assert.IsTrue(loaded.AccentColorHex == "#FF00D9F5", $"Expected Cyan hex, got {loaded.AccentColorHex}");
                Assert.IsTrue(loaded.IsNavigationRailPinned, "Expected pinned rail flag persisted.");
                var plc = store2.GetSection("PlcGateway", new PlcTestConfig("", 0));
                Assert.IsTrue(plc.Host == "192.168.10.20" && plc.Port == 502, "Custom config section did not round-trip.");
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 SqliteInitializesWalMigratesAndBatches，核对触发条件和可观察结果。
    /// <para>Checks that sqlite Initializes Wal Migrates And Batches.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "IDfuiSqliteStore initializes WAL mode, runs custom migration, batches writes and passes 5k benchmark")]
    public async Task SqliteInitializesWalMigratesAndBatches()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), $"dfui-sql-{Guid.NewGuid():N}");
        try
        {
            var builder = CreateTestBuilder(sqlite: true);
            builder.Services.ConfigureDfuiStorage(o => o.DataDirectory = tempDir);
            builder.Services.ConfigureDfuiSqlite(o => o.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(50));
            builder.Services.AddDfuiSqliteMigration<CustomRecipeMigration>();
            using var host = builder.Build();

            await host.StartAsync();
            var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await sqlite.InitializeAsync();

            // Enqueue 100 telemetry rows + 3 audit rows via non-blocking Channel
            for (int i = 0; i < 100; i++)
                Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("ST-02", "cycle_time", 8.4 + i * 0.001, "s", "Running"), "EnqueueTelemetry failed.");
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("ENG-02", "Engineer", "Calibrate", "ST-02", "Offset +0.02mm"), "EnqueueAudit failed.");

            await sqlite.FlushAsync();

            var stats = await sqlite.GetStatsAsync();
            Assert.IsTrue(stats.JournalMode == "wal", $"Expected WAL mode, got {stats.JournalMode}");
            Assert.IsTrue(stats.TelemetryRowCount == 100, $"Expected 100 telemetry rows, got {stats.TelemetryRowCount}");
            Assert.IsTrue(stats.AuditRowCount >= 1, $"Expected >=1 audit rows, got {stats.AuditRowCount}");

            var recent = await host.Services.GetRequiredService<IDfuiTelemetryStore>().QueryRecentTelemetryAsync("ST-02", 5);
            Assert.IsTrue(recent.Count == 5 && recent[0].StationCode == "ST-02", "QueryRecentTelemetryAsync returned unexpected rows.");

            await sqlite.SetCacheAsync("recipe:active", "{\"id\":\"R-01\"}", TimeSpan.FromMinutes(10));
            string? cached = await sqlite.GetCacheAsync("recipe:active");
            Assert.IsTrue(cached == "{\"id\":\"R-01\"}", $"Unexpected cache value: {cached}");

            // Verify custom migration v2 table exists
            await using (var conn = await sqlite.OpenConnectionAsync())
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM custom_recipes;";
                long cnt = Convert.ToInt64(await cmd.ExecuteScalarAsync());
                Assert.IsTrue(cnt == 0, "Custom migration table should exist.");
            }

            // Run real 5,000-row WAL prepared transaction benchmark
            var bench = await DfuiSqliteBenchmark.RunAsync(5_000);
            Console.WriteLine($"      [SQLite Bench] {bench.RowCount:N0} rows in {bench.ElapsedMilliseconds:F2} ms ({bench.RowsPerSecond:N0} rows/s, {bench.JournalMode})");
            Assert.IsTrue(bench.RowCount == 5_000 && bench.RowsPerSecond > 10_000, $"Benchmark too slow: {bench.RowsPerSecond:N0} rows/s");
            Assert.IsTrue(bench.TotalElapsedMilliseconds >= bench.ElapsedMilliseconds, "Whole-operation timing must include setup and cleanup.");

            await host.StopAsync();
            SqliteConnection.ClearAllPools();
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); }
                catch { }
            }
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 RepeatedRegistrationInvokesComponentsOnce，核对触发条件和可观察结果。
    /// <para>Checks that repeated Registration Invokes Components Once.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Repeated module registration executes one writer, migration and startup task")]
    public async Task RepeatedRegistrationInvokesComponentsOnce()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.AddWinUiDfui();
        builder.Services.AddWinUiDfui();
        builder.AddDfuiSqlite();
        builder.Services.AddDfuiSqliteTelemetry().AddDfuiSqliteAudit();
        builder.Services.AddSingleton(new List<string>());
        builder.Services.AddDfuiStartupTask<FirstStageTask>();
        builder.Services.AddDfuiStartupTask<FirstStageTask>();
        builder.Services.AddDfuiSqliteMigration<CustomRecipeMigration>();
        builder.Services.AddDfuiSqliteMigration<CustomRecipeMigration>();
        using var host = builder.Build();
        var hosted = host.Services.GetServices<IHostedService>().ToArray();
        Assert.IsTrue(hosted.Count(service => service.GetType().Name == "DfuiSqliteWriterService") == 1
            && hosted.Count(service => service.GetType().Name == "DfuiStorageStartupTask") == 1,
            "Repeated module registration duplicated a background service.");
        Assert.IsTrue(host.Services.GetServices<IDfuiSqliteMigration>().Select(m => m.Version).SequenceEqual([1, 2]), "Duplicate migration registration.");
        Assert.IsTrue(host.Services.GetServices<IDfuiStartupTask>().Count() == 4, "Duplicate startup task registration.");
        await host.StartAsync();
        await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OP", "Operator", "ModuleRegistration", "Host"), "Audit enqueue rejected.");
        await sqlite.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue((await sqlite.GetStatsAsync()).AuditRowCount == 1, "Repeated registration did not deliver the audit exactly once.");
        Assert.IsTrue(host.Services.GetRequiredService<List<string>>().SequenceEqual(["first"]), "Task ran more than once.");
        await host.StopAsync();
    }

    /// <summary>
    /// 验证 HostingTests 的场景 DuplicateMigrationVersionsFailBeforeExecution，核对触发条件和可观察结果。
    /// <para>Checks that duplicate Migration Versions Fail Before Execution.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 DuplicateMigrationVersionsFailBeforeExecution 所要求的操作。 / The current state prevents completion of duplicate migration versions fail before execution.</exception>
    [TestMethod(DisplayName = "Duplicate schema versions identify conflicting modules before invoking them")]
    public async Task DuplicateMigrationVersionsFailBeforeExecution()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiSqliteMigration<CustomRecipeMigration>();
        builder.Services.AddDfuiSqliteMigration<ConflictingRecipeMigration>();
        using var host = builder.Build();
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        try
        {
            await sqlite.InitializeAsync();
            throw new Exception("Duplicate schema versions should fail.");
        }
        catch (InvalidOperationException error)
        {
            Assert.IsTrue(error.Message.Contains("version 2") && error.Message.Contains("CustomRecipes") &&
                error.Message.Contains("Conflict"), $"Missing migration diagnostics: {error.Message}");
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 MigrationRollsBackAndCanBeRetried，核对触发条件和可观察结果。
    /// <para>Checks that migration Rolls Back And Can Be Retried.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 MigrationRollsBackAndCanBeRetried 所要求的操作。 / The current state prevents completion of migration rolls back and can be retried.</exception>
    [TestMethod(DisplayName = "Failed migration rolls back its DDL and version record and can be retried")]
    public async Task MigrationRollsBackAndCanBeRetried()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiSqliteMigration<RecoverableMigration>();
        using var host = builder.Build();
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        try
        {
            await sqlite.InitializeAsync();
            throw new Exception("The first migration must fail.");
        }
        catch (IOException error) when (error.Message == "simulated migration failure")
        {
            Assert.IsTrue(!sqlite.IsInitialized, "The failed store reported itself initialized.");
        }
        using (var connection = new SqliteConnection($"Data Source={sqlite.DatabasePath}"))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name = 'recoverable_table';";
            Assert.IsTrue((long)command.ExecuteScalar()! == 0, "Failed migration left partial DDL.");
            command.CommandText = "SELECT COUNT(*) FROM _dfui_migrations WHERE version = 3;";
            Assert.IsTrue((long)command.ExecuteScalar()! == 0, "Failed migration was marked applied.");
        }
        await sqlite.InitializeAsync();
        Assert.IsTrue(sqlite.IsInitialized, "Migration could not be retried.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 SqliteInitializationDoesNotBlockDispatcher，核对触发条件和可观察结果。
    /// <para>Checks that sqlite Initialization Does Not Block Dispatcher.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "SQLite public initialize yields the UI dispatcher during synchronous provider work")]
    public async Task SqliteInitializationDoesNotBlockDispatcher()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiSqliteMigration<SynchronousProbeMigration>();
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        try
        {
            var probe = host.Services.GetServices<IDfuiSqliteMigration>().OfType<SynchronousProbeMigration>().Single();
            var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
            int uiThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            Task initialization = await dispatcher.EnqueueAsync<Task>(() => sqlite.InitializeAsync()).WaitAsync(TimeSpan.FromSeconds(3));
            try
            {
                int providerThread = await probe.Entered.Task.WaitAsync(TimeSpan.FromSeconds(3));
                Assert.IsTrue(providerThread != uiThread && !initialization.IsCompleted, "SQLite provider ran inline or probe ended early.");
                int heartbeat = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId).WaitAsync(TimeSpan.FromSeconds(2));
                Assert.IsTrue(heartbeat == uiThread, "The UI dispatcher could not process a callback during SQLite work.");
            }
            finally
            {
                probe.Release.Set();
            }
            await initialization;
        }
        finally
        {
            await controller.ShutdownQueueAsync();
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 NetworkLoginAndSettingsEventsMarshalToDispatcher，核对触发条件和可观察结果。
    /// <para>Checks that network Login And Settings Events Marshal To Dispatcher.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Real HTTP sign-in, session events and settings events marshal to the attached Windows dispatcher")]
    public async Task NetworkLoginAndSettingsEventsMarshalToDispatcher()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var network = new HttpClient(new SocketsHttpHandler { UseProxy = false });
        var endpoint = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/auth");
        var requestReached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var serverCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var respond = RespondToLoginAsync(listener, requestReached, release.Task, serverCancellation.Token);
        var builder = CreateTestBuilder();
        builder.Services.AddSingleton<IDfuiAuthenticator>(new NetworkAuthenticator(network, endpoint));
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        try
        {
            var auth = host.Services.GetRequiredService<IDfuiAuthService>();
            var config = host.Services.GetRequiredService<IDfuiConfigStore>();
            int uiThread = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            var signedIn = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var signedOut = new TaskCompletionSource<(int, DfuiSessionChangedEventArgs)>(TaskCreationOptions.RunContinuationsAsynchronously);
            var locked = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var saved = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            auth.SessionChanged += (_, session) =>
            {
                if (session is not null)
                    signedIn.TrySetResult(Environment.CurrentManagedThreadId);
            };
            ((IDfuiSessionTransitions)auth).SessionTransitioned += (_, transition) =>
            {
                if (transition.Reason == DfuiSessionChangeReason.SignOut)
                    signedOut.TrySetResult((Environment.CurrentManagedThreadId, transition));
            };
            auth.LockStateChanged += (_, state) =>
            {
                if (state)
                    locked.TrySetResult(Environment.CurrentManagedThreadId);
            };
            config.SettingsChanged += (_, _) => saved.TrySetResult(Environment.CurrentManagedThreadId);

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var result = Task.Run(() => auth.SignInAsync(new(DfuiLoginKind.Password, "NET-01", "fixture"), timeout.Token));
            await requestReached.Task.WaitAsync(timeout.Token);
            Assert.IsTrue(!result.IsCompleted, "Sign-in completed before the HTTP response.");
            var overlapping = await auth.SignInAsync(new(DfuiLoginKind.Password, "OTHER", "fixture"), timeout.Token);
            Assert.IsTrue(!overlapping.Succeeded, "Concurrent submissions bypassed the authentication gate.");
            release.TrySetResult();
            Assert.IsTrue((await result.WaitAsync(timeout.Token)).Succeeded, "HTTP-backed login failed.");
            await respond;
            Assert.IsTrue(await signedIn.Task.WaitAsync(timeout.Token) == uiThread, "SessionChanged did not run on the dispatcher.");
            await Task.Run(() => config.UpdateAsync(s => s.ThemeMode = DfuiThemeMode.Dark, timeout.Token));
            Assert.IsTrue(await saved.Task.WaitAsync(timeout.Token) == uiThread, "SettingsChanged did not run on the dispatcher.");
            await Task.Run(auth.Lock);
            Assert.IsTrue(await locked.Task.WaitAsync(timeout.Token) == uiThread && !auth.HasRole(DfuiRole.Operator), "Lock was not applied on UI.");
            await Task.Run(auth.SignOut);
            var transition = await signedOut.Task.WaitAsync(timeout.Token);
            Assert.IsTrue(transition.Item1 == uiThread && transition.Item2.Previous?.Account == "NET-01" && transition.Item2.Current is null,
                "SignOut lost its prior account or ran off the dispatcher.");
        }
        finally
        {
            serverCancellation.Cancel();
            listener.Stop();
            try { await respond; }
            catch (OperationCanceledException) when (serverCancellation.IsCancellationRequested) { }
            catch (SocketException error) when (error.SocketErrorCode == SocketError.OperationAborted && serverCancellation.IsCancellationRequested) { }
            finally { await controller.ShutdownQueueAsync(); }
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 DefaultAuthDeniesAndStaleLoginCannotRestoreSession，核对触发条件和可观察结果。
    /// <para>Checks that default Auth Denies And Stale Login Cannot Restore Session.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Default authentication fails closed and delayed credentials cannot reverse SignOut")]
    public async Task DefaultAuthDeniesAndStaleLoginCannotRestoreSession()
    {
        var fallback = CreateTestBuilder();
        using (var host = fallback.Build())
        {
            var auth = host.Services.GetRequiredService<IDfuiAuthService>();
            foreach (var kind in Enum.GetValues<DfuiLoginKind>())
                Assert.IsTrue(!(await auth.SignInAsync(new(kind, "guest", "anything"))).Succeeded, $"{kind} allowed unconfigured login.");
            Assert.IsTrue(!auth.IsAuthenticated && auth.IsLocked, "Default service exposed an authenticated session.");
        }

        var builder = CreateTestBuilder();
        var delayed = new DelayedAuthenticator();
        builder.Services.AddSingleton<IDfuiAuthenticator>(delayed);
        using (var host = builder.Build())
        {
            var auth = host.Services.GetRequiredService<IDfuiAuthService>();
            var pending = auth.SignInAsync(new(DfuiLoginKind.QrScan, "OP-01", "fixture"));
            auth.SignOut();
            delayed.Release.TrySetResult();
            Assert.IsTrue(!(await pending.WaitAsync(TimeSpan.FromSeconds(3))).Succeeded && !auth.IsAuthenticated,
                "Delayed authentication restored a signed-out session.");
        }
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> 为真。
    /// <para>Checks that Authentication Publishes Reentrant Revocation In Order. The final condition <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> must be true.</para>
    /// </summary>
    /// <param name="useDispatcher">传给 AuthenticationPublishesReentrantRevocationInOrder 的 bool 输入。 / bool input to AuthenticationPublishesReentrantRevocationInOrder.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Reentrant sign-out immediately revokes access and preserves audit order")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AuthenticationPublishesReentrantRevocationInOrder(bool useDispatcher)
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = useDispatcher ? DispatcherQueueController.CreateOnDedicatedThread() : null;
        if (controller is not null)
            dispatcher.Attach(controller.DispatcherQueue);

        try
        {
            var auth = host.Services.GetRequiredService<IDfuiAuthService>();
            var changes = new List<DfuiUserSession?>();
            var locks = new List<bool>();
            var transitions = new List<DfuiSessionChangeReason>();
            bool revokedImmediately = false;
            bool notificationsOnUi = true;
            var sessionEvents = (IDfuiSessionTransitions)auth;
            sessionEvents.SessionTransitioned += (_, change) =>
            {
                if (change.Reason == DfuiSessionChangeReason.SignIn)
                {
                    auth.SignOut();
                    revokedImmediately = auth.CurrentSession is null && auth.IsLocked && !auth.HasRole(DfuiRole.Operator);
                }
            };
            sessionEvents.SessionTransitioned += (_, change) =>
            {
                notificationsOnUi &= !useDispatcher || dispatcher.HasThreadAccess;
                transitions.Add(change.Reason);
            };
            auth.SessionChanged += (_, session) => changes.Add(session);
            auth.LockStateChanged += (_, locked) => locks.Add(locked);

            await host.StartAsync();
            try
            {
                await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
                var result = await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"));
                Assert.IsFalse(result.Succeeded);
                Assert.IsTrue(revokedImmediately && notificationsOnUi);
                CollectionAssert.AreEqual(new[] { DfuiSessionChangeReason.SignIn, DfuiSessionChangeReason.SignOut }, transitions);
                Assert.IsTrue(changes.SequenceEqual([null]) && locks.SequenceEqual([true]));

                await host.Services.GetRequiredService<IDfuiSqliteStore>().FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
                var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
                var rows = await audit.QueryRecentAuditAsync();
                Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => (row.Action, row.Account))
                    .SequenceEqual([("SignIn", "OP-01"), ("SignOut", "OP-01")]));
                Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
            }
            finally { await host.StopAsync(); }
        }
        finally
        {
            if (controller is not null)
                await controller.ShutdownQueueAsync();
        }
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>observed.SequenceEqual([DfuiSessionChangeReason.Expired])</c> 为真。
    /// <para>Checks that Authentication Honors Revocation During Expiry. The final condition <c>observed.SequenceEqual([DfuiSessionChangeReason.Expired])</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "An expiry observer can cancel the pending replacement sign-in")]
    public async Task AuthenticationHonorsRevocationDuringExpiry()
    {
        var builder = CreateTestBuilder();
        var clock = new TestSessionClock();
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.Configure<DfuiAuthOptions>(options => options.SessionLifetime = TimeSpan.FromSeconds(2));
        using var host = builder.Build();
        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        var request = new DfuiLoginRequest(DfuiLoginKind.Password, "OP-01", "ok");
        Assert.IsTrue((await auth.SignInAsync(request)).Succeeded);
        clock.Advance(TimeSpan.FromSeconds(3), fireTimers: false);

        var observed = new List<DfuiSessionChangeReason>();
        ((IDfuiSessionTransitions)auth).SessionTransitioned += (_, change) =>
        {
            observed.Add(change.Reason);
            if (change.Reason == DfuiSessionChangeReason.Expired)
                auth.SignOut();
        };
        Assert.IsFalse((await auth.SignInAsync(request)).Succeeded);
        Assert.IsTrue(auth.IsLocked && auth.CurrentSession is null);
        Assert.IsTrue(observed.SequenceEqual([DfuiSessionChangeReason.Expired]));
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> 为真。
    /// <para>Checks that Reentrant Host Shutdown Drains Authentication Audit. The final condition <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Closing from a session observer drains the deferred audit notifications")]
    public async Task ReentrantHostShutdownDrainsAuthenticationAudit()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
        await using (var lifecycle = new DfuiHostLifecycle(builder.Build()))
        {
            var auth = lifecycle.GetRequiredService<IDfuiAuthService>();
            Task? closing = null;
            ((IDfuiSessionTransitions)auth).SessionTransitioned += (_, change) =>
            {
                if (change.Reason == DfuiSessionChangeReason.SignIn)
                    closing = lifecycle.CloseAsync();
            };
            await lifecycle.Host.StartAsync();
            await lifecycle.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
            Assert.IsFalse((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded);
            Assert.IsNotNull(closing);
            await closing.WaitAsync(TimeSpan.FromSeconds(10));
        }

        using var reopened = CreateTestBuilder(sqlite: true).Build();
        var audit = reopened.Services.GetRequiredService<IDfuiAuditStore>();
        var rows = await audit.QueryRecentAuditAsync();
        Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => (row.Action, row.Account))
            .SequenceEqual([("SignIn", "OP-01"), ("SignOut", "OP-01")]));
        Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> 为真。
    /// <para>Checks that Shutdown Continues After Cancellation Callback Failure. The final condition <c>await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ShutdownContinuesAfterCancellationCallbackFailure 所要求的操作。 / The current state prevents completion of shutdown continues after cancellation callback failure.</exception>
    [TestMethod(DisplayName = "A fault in a shutdown cancellation callback is logged without skipping host stop or audit drain")]
    public async Task ShutdownContinuesAfterCancellationCallbackFailure()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
        await using (var lifecycle = new DfuiHostLifecycle(builder.Build()))
        {
            var auth = lifecycle.GetRequiredService<IDfuiAuthService>();
            var stopped = lifecycle.GetRequiredService<IHostApplicationLifetime>().ApplicationStopped;
            bool remainingCallbackRan = false;
            using var remainingCallback = lifecycle.ShutdownToken.Register(() => remainingCallbackRan = true);
            using var failingCallback = lifecycle.ShutdownToken.Register(() => throw new InvalidOperationException("DFUI cancellation regression fixture"));
            await lifecycle.Host.StartAsync();
            await lifecycle.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
            Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded);
            await lifecycle.CloseAsync().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.IsTrue(remainingCallbackRan && stopped.IsCancellationRequested, "A callback fault interrupted host shutdown.");
        }

        using var reopened = CreateTestBuilder(sqlite: true).Build();
        var audit = reopened.Services.GetRequiredService<IDfuiAuditStore>();
        var rows = await audit.QueryRecentAuditAsync();
        Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => (row.Action, row.Account))
            .SequenceEqual([("SignIn", "OP-01"), ("SignOut", "OP-01")]));
        Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
        Assert.IsTrue(ReadLogMessages(Path.Combine(testDirectory, "logs")).Any(line =>
            line.Contains("DfuiHostLifecycle.ShutdownCancellation", StringComparison.Ordinal) &&
            line.Contains("DFUI cancellation regression fixture", StringComparison.Ordinal)));
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuthThrottlesAndExpiresAcrossSignInModes，核对触发条件和可观察结果。
    /// <para>Checks that auth Throttles And Expires Across Sign In Modes.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Auth limits throttle across methods, lock on idle, and expire the prior account")]
    public async Task AuthThrottlesAndExpiresAcrossSignInModes()
    {
        var builder = CreateTestBuilder();
        var clock = new TestSessionClock();
        builder.Services.AddSingleton<TimeProvider>(clock);
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        builder.Services.Configure<DfuiAuthOptions>(options =>
        {
            options.MaxFailedAttempts = 2;
            options.LockoutDuration = TimeSpan.FromSeconds(10);
            options.IdleLockTimeout = TimeSpan.FromSeconds(5);
            options.SessionLifetime = TimeSpan.FromSeconds(12);
        });
        using var host = builder.Build();
        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        DfuiSessionChangedEventArgs? last = null;
        ((IDfuiSessionTransitions)auth).SessionTransitioned += (_, transition) => last = transition;
        var request = new DfuiLoginRequest(DfuiLoginKind.Password, "OP-01", "ok");
        Assert.IsTrue(!(await auth.SignInAsync(request with { SecretOrCode = "wrong" })).Succeeded, "Wrong secret accepted.");
        Assert.IsTrue(!(await auth.SignInAsync(request with { Kind = DfuiLoginKind.VerificationCode, SecretOrCode = "wrong" })).Succeeded, "Wrong code accepted.");
        Assert.IsTrue(!(await auth.SignInAsync(request with { Kind = DfuiLoginKind.QrScan })).Succeeded, "Switching login modes bypassed lockout.");
        clock.Advance(TimeSpan.FromSeconds(10));
        Assert.IsTrue((await auth.SignInAsync(request)).Succeeded, "Sign-in did not recover after the lockout.");
        var revisions = (IDfuiSessionRevision)auth;
        long signedInRevision = revisions.Revision;
        clock.Advance(TimeSpan.FromSeconds(4));
        ((IDfuiSessionActivity)auth).RecordActivity();
        clock.Advance(TimeSpan.FromSeconds(4));
        Assert.IsTrue(auth.HasRole(DfuiRole.Operator), "Recent operator input did not postpone inactivity lock.");
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.IsTrue(auth.IsLocked && auth.IsAuthenticated && !auth.HasRole(DfuiRole.Operator), "Idle lock did not preserve identity and remove privileges.");
        Assert.IsTrue(revisions.Revision > signedInRevision, "The applied idle lock did not invalidate outstanding reviews.");
        long lockedRevision = revisions.Revision;
        clock.Advance(TimeSpan.FromSeconds(3));
        Assert.IsTrue(!auth.IsAuthenticated && last is { Previous.Account: "OP-01", Reason: DfuiSessionChangeReason.Expired },
            "Expiry did not report the prior account.");
        Assert.IsTrue(revisions.Revision > lockedRevision, "Session expiry did not invalidate outstanding reviews.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 TelemetryPressurePreservesAuditAndFlushControls，核对触发条件和可观察结果。
    /// <para>Checks that telemetry Pressure Preserves Audit And Flush Controls.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Telemetry pressure drops only telemetry; flush controls and shutdown audits survive")]
    public async Task TelemetryPressurePreservesAuditAndFlushControls()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.ConfigureDfuiSqlite(options =>
        {
            options.WriteQueueCapacity = 8;
            options.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(10);
        });
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        using var host = builder.Build();
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await sqlite.InitializeAsync();
        await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });

        await Parallel.ForEachAsync(Enumerable.Range(0, 300), (row, _) =>
        {
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("ST-01", "cycle", row), "Telemetry enqueue failed.");
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OPS", "Operator", "Burst", row.ToString()), "Audit was dropped under pressure.");
            return ValueTask.CompletedTask;
        });
        Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().DroppedTelemetryCount == 292, $"Unexpected drop count: {host.Services.GetRequiredService<IDfuiTelemetryStore>().DroppedTelemetryCount}");
        var flush = sqlite.FlushAsync();
        for (int row = 0; row < 40; row++)
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("ST-01", "post-flush", row), "Telemetry enqueue failed after barrier.");
        await host.StartAsync();
        await flush.WaitAsync(TimeSpan.FromSeconds(5));

        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded, "Fixture login failed.");
        auth.SignOut();
        await host.StopAsync();
        var stats = await sqlite.GetStatsAsync();
        var audits = await host.Services.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync(500);
        Assert.IsTrue(stats.TelemetryRowCount == 8 && stats.DroppedTelemetryCount == 332, "Telemetry drop statistics do not match the burst.");
        Assert.IsTrue(audits.Count == 302 && audits.Where(a => a.Action == "Burst").Select(a => a.Target).Distinct().Count() == 300,
            $"Expected all unique burst records plus sign-in/sign-out, found {audits.Count} records.");
        Assert.IsTrue(audits.Single(a => a.Action == "SignOut").Account == "OP-01", "Drained SignOut audit lost the prior account.");
        Assert.IsTrue(!host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OPS", "Operator", "TooLate", "Shutdown"), "Closed queue did not report rejection.");
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>File.Exists(recovery)</c> 为假。
    /// <para>Checks that Durable Audit Sync Does Not Change Telemetry Sync. The final condition <c>File.Exists(recovery)</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "SQLite uses FULL for queued and replayed audits and NORMAL for telemetry")]
    public async Task DurableAuditSyncDoesNotChangeTelemetrySync()
    {
        using var host = CreateTestBuilder(sqlite: true).Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
        var telemetry = host.Services.GetRequiredService<IDfuiTelemetryStore>();
        await store.InitializeAsync();
        Assert.AreEqual("wal", (await store.GetStatsAsync()).JournalMode);
        await RunSqlAsync(store, """
            CREATE TRIGGER require_audit_full BEFORE INSERT ON dfui_audit_log
            WHEN (SELECT synchronous FROM pragma_synchronous) <> 2
            BEGIN SELECT RAISE(ABORT, 'audit requires FULL'); END;
            CREATE TRIGGER require_telemetry_normal BEFORE INSERT ON dfui_telemetry_log
            WHEN (SELECT synchronous FROM pragma_synchronous) <> 1
            BEGIN SELECT RAISE(ABORT, 'telemetry requires NORMAL'); END;
            """);
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        await File.WriteAllLinesAsync(recovery, [MakeAuditRecoveryRecord("replayed")]);

        await host.StartAsync();
        try
        {
            Assert.IsTrue(telemetry.EnqueueTelemetry("ST-01", "after-replay", 1));
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(8));
            Assert.IsTrue(audit.EnqueueAudit("OPS", "Operator", "Review", "queued"));
            Assert.IsTrue(telemetry.EnqueueTelemetry("ST-01", "after-queued-audit", 2));
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(8));
            var audits = await audit.QueryRecentAuditAsync();
            Assert.IsTrue(audits.Select(row => row.Target).Order().SequenceEqual(["queued", "replayed"]));
            Assert.AreEqual(2L, (await store.GetStatsAsync()).TelemetryRowCount);
            Assert.IsFalse(File.Exists(recovery));
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FailedAuditFlushRecoversWithoutDuplicateRecords，核对触发条件和可观察结果。
    /// <para>Checks that failed Audit Flush Recovers Without Duplicate Records.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 FailedAuditFlushRecoversWithoutDuplicateRecords 所要求的操作。 / The current state prevents completion of failed audit flush recovers without duplicate records.</exception>
    [TestMethod(DisplayName = "Permanent audit write failure faults flush and durable replay inserts each record once")]
    public async Task FailedAuditFlushRecoversWithoutDuplicateRecords()
    {
        var deadLetter = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        byte[] pending;
        using (var host = CreateTestBuilder(sqlite: true).Build())
        {
            var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await RunSqlAsync(sqlite, "CREATE TRIGGER reject_test_audit BEFORE INSERT ON dfui_audit_log BEGIN SELECT RAISE(ABORT, 'simulated audit rejection'); END;");
            await host.StartAsync();
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OP", "Operator", "Replay", "A"), "Audit rejected before writer execution.");
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OP", "Operator", "Replay", "B"), "Audit rejected before writer execution.");
            try
            {
                await sqlite.FlushAsync().WaitAsync(TimeSpan.FromSeconds(7));
                throw new Exception("Flush reported success after a failed audit transaction.");
            }
            catch (IOException error)
            {
                Assert.IsTrue(error.InnerException is SqliteException, $"Unexpected audit failure: {error}");
            }
            pending = await File.ReadAllBytesAsync(deadLetter);
            Assert.IsTrue(File.ReadLines(deadLetter).Count() == 2, "The durable recovery file did not include both accepted audit rows.");
            Assert.IsTrue((await sqlite.GetStatsAsync()).AuditRowCount == 0, "A permanently failed batch was partially committed.");
            await host.StopAsync();
            await RunSqlAsync(sqlite, "DROP TRIGGER reject_test_audit;");
        }

        for (int replay = 0; replay < 2; replay++)
        {
            // Re-create the fallback after success to model a crash between commit and spool removal.
            if (replay == 1)
                await File.WriteAllBytesAsync(deadLetter, pending);
            using var host = CreateTestBuilder(sqlite: true).Build();
            var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await host.StartAsync();
            await sqlite.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
            var recovered = await host.Services.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync();
            Assert.IsTrue(recovered.Select(x => x.Target).Order().SequenceEqual(["A", "B"]), "Audit replay lost or duplicated records.");
            Assert.IsTrue(!File.Exists(deadLetter), "Replay did not remove the completed recovery file.");
            await host.StopAsync();
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuditReplayRecoversValidRowsAroundMalformedLines，核对触发条件和可观察结果。
    /// <para>Checks that audit Replay Recovers Valid Rows Around Malformed Lines.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Malformed audit recovery lines preserve evidence while valid records replay once")]
    public async Task AuditReplayRecoversValidRowsAroundMalformedLines()
    {
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        string before = MakeAuditRecoveryRecord("before");
        string after = MakeAuditRecoveryRecord("after");
        Directory.CreateDirectory(testDirectory);
        await File.WriteAllLinesAsync(recovery,
            [before, "{\"EventId\":", JsonSerializer.Serialize(new { EventId = Guid.NewGuid() }), "dpapi-v1:%%%", after, after]);
        byte[] original = await File.ReadAllBytesAsync(recovery);

        for (int restart = 0; restart < 2; restart++)
        {
            var builder = CreateTestBuilder(sqlite: true);
            builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
            using var host = builder.Build();
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            await host.StartAsync();
            try
            {
                var error = await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(8)));
                Assert.Contains("3 unreadable audit records", error.InnerException?.Message ?? "");
                var records = await audit.QueryRecentAuditAsync();
                Assert.IsTrue(records.OrderBy(record => record.Id).Select(record => record.Target).SequenceEqual(["before", "after"]));
                Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
                CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(recovery), "The unreadable original must stay available for recovery.");
            }
            finally { await host.StopAsync(); }
        }
    }

    /// <summary>
    /// 在 Hosting 场景下核对 <c>await File.ReadAllBytesAsync(recovery)</c>，期望结果为 <c>original</c>。
    /// <para>Checks that Audit Replay Rejects Invalid Encoded Rows by comparing <c>await File.ReadAllBytesAsync(recovery)</c> with <c>original</c>.</para>
    /// </summary>
    /// <param name="codePage">传给 GetEncoding 的 int 输入。 / int input to GetEncoding.</param>
    /// <param name="emitPreamble">传给 AuditReplayRejectsInvalidEncodedRows 的 bool 输入。 / bool input to AuditReplayRejectsInvalidEncodedRows.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentOutOfRangeException">AuditReplayRejectsInvalidEncodedRows 的输入不符合范围或格式要求。 / Invalid input range or format for AuditReplayRejectsInvalidEncodedRows.</exception>
    [TestMethod(DisplayName = "Audit recovery preserves original bytes and never seals silently repaired text")]
    [DataRow(65001, false)]
    [DataRow(65001, true)]
    [DataRow(1200, true)]
    [DataRow(1201, true)]
    [DataRow(12000, true)]
    [DataRow(12001, true)]
    public async Task AuditReplayRejectsInvalidEncodedRows(int codePage, bool emitPreamble)
    {
        var encoding = Encoding.GetEncoding(codePage);
        byte[] malformedUnit = codePage switch
        {
            65001 => [0xff],
            1200 => [0x00, 0xdc],
            1201 => [0xdc, 0x00],
            12000 => [0x00, 0x00, 0x11, 0x00],
            12001 => [0x00, 0x11, 0x00, 0x00],
            _ => throw new ArgumentOutOfRangeException(nameof(codePage))
        };
        const string beforeTarget = "before-\ufffd-\u001f";
        string afterTarget = "after-" + new string('中', 1_100);
        string before = MakeAuditRecoveryRecord(beforeTarget).Replace("\\uFFFD", "\ufffd", StringComparison.OrdinalIgnoreCase);
        string after = MakeAuditRecoveryRecord(afterTarget).Replace("\\u4E2D", "中", StringComparison.OrdinalIgnoreCase);
        var malformed = encoding.GetBytes(MakeAuditRecoveryRecord("damaged-~target"));
        int offset = malformed.AsSpan().IndexOf(encoding.GetBytes("~"));
        Assert.IsTrue(offset >= 0);
        malformedUnit.CopyTo(malformed, offset);
        byte[] preamble = emitPreamble ? encoding.GetPreamble() : [];
        byte[] original = [
            .. preamble,
            .. encoding.GetBytes(before + "\r\n"),
            .. malformed,
            .. encoding.GetBytes("\r" + after + "\n" + after)
        ];
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        Directory.CreateDirectory(testDirectory);
        await File.WriteAllBytesAsync(recovery, original);

        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
        using var host = builder.Build();
        await host.StartAsync();
        try
        {
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            var error = await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Contains("1 unreadable audit records", error.InnerException?.Message ?? "");
            var records = await audit.QueryRecentAuditAsync();
            Assert.IsTrue(records.OrderBy(record => record.Id).Select(record => record.Target).SequenceEqual([beforeTarget, afterTarget]));
            Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
            CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(recovery));
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 在 Hosting 场景下核对 <c>integrity.TailHash</c>，期望结果为 <c>previousTail</c>。
    /// <para>Checks that Audit Replay Isolates Rejected And Skipped Inserts by comparing <c>integrity.TailHash</c> with <c>previousTail</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Audit recovery isolates SQLite rejections, preserves its evidence, and resumes without duplicates")]
    public async Task AuditReplayIsolatesRejectedAndSkippedInserts()
    {
        const string rejected = "event-02";
        const string skipped = "event-06";
        string[] targets = Enumerable.Range(0, 20).Select(index => $"event-{index:D2}").ToArray();
        var healthyTargets = targets.Where(target => target is not (rejected or skipped)).ToArray();
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        Directory.CreateDirectory(testDirectory);
        await File.WriteAllLinesAsync(recovery, targets.Select(MakeAuditRecoveryRecord));
        byte[] original = await File.ReadAllBytesAsync(recovery);

        string? previousTail = null;
        for (int run = 0; run < 3; run++)
        {
            var builder = CreateTestBuilder(sqlite: true);
            builder.Services.ConfigureDfuiSqlite(options =>
            {
                options.EnableAuditHashChain = true;
                options.WriteBatchMaxSize = 16;
            });
            using var host = builder.Build();
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            if (run == 0)
                await RunSqlAsync(store, """
                    CREATE TRIGGER reject_recovery_row BEFORE INSERT ON dfui_audit_log
                    WHEN NEW.target = 'event-02' BEGIN SELECT RAISE(ABORT, 'rejected fixture row'); END;
                    CREATE TRIGGER skip_recovery_row BEFORE INSERT ON dfui_audit_log
                    WHEN NEW.target = 'event-06' BEGIN SELECT RAISE(IGNORE); END;
                    """);
            if (run == 2)
                await RunSqlAsync(store, "DROP TRIGGER reject_recovery_row; DROP TRIGGER skip_recovery_row;");
            await host.StartAsync();
            try
            {
                if (run < 2)
                {
                    var error = await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
                    Assert.Contains("2 records rejected by SQLite", error.InnerException?.Message ?? "");
                    CollectionAssert.AreEqual(original, await File.ReadAllBytesAsync(recovery));
                }
                else
                {
                    await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10));
                    Assert.IsFalse(File.Exists(recovery));
                }

                var records = await audit.QueryRecentAuditAsync();
                var expected = run < 2 ? healthyTargets : healthyTargets.Concat([rejected, skipped]);
                Assert.IsTrue(records.OrderBy(record => record.Id).Select(record => record.Target).SequenceEqual(expected));
                var integrity = await audit.VerifyIntegrityAsync();
                Assert.IsTrue(integrity.IsValid is true && integrity.VerifiedRows == records.Count);
                if (run == 1)
                    Assert.AreEqual(previousTail, integrity.TailHash);
                previousTail = integrity.TailHash;
            }
            finally { await host.StopAsync(); }
        }
    }

    private static string MakeAuditRecoveryRecord(string target) => JsonSerializer.Serialize(new
    {
        EventId = Guid.NewGuid(), TsUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        Account = "auditor", Role = "Operator", Action = "Replay", Target = target, Detail = "现场交接记录"
    });

    /// <summary>
    /// 验证 HostingTests 的场景 AuditRecoveryAppendSeparatesIncompleteTail，核对触发条件和可观察结果。
    /// <para>Checks that audit Recovery Append Separates Incomplete Tail.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "An incomplete audit recovery tail never absorbs a later failed record")]
    public async Task AuditRecoveryAppendSeparatesIncompleteTail()
    {
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        const string fragment = "{\"EventId\":";
        Directory.CreateDirectory(testDirectory);
        await File.WriteAllTextAsync(recovery, fragment);

        using var host = CreateTestBuilder(sqlite: true).Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await RunSqlAsync(store, "CREATE TRIGGER reject_recovery_append BEFORE INSERT ON dfui_audit_log BEGIN SELECT RAISE(ABORT, 'fixture unavailable'); END;");
        await host.StartAsync();
        try
        {
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            Assert.IsTrue(audit.EnqueueAudit("OP", "Operator", "Recovery", "future"));
            await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(8)));
            string[] lines = await File.ReadAllLinesAsync(recovery);
            Assert.HasCount(2, lines);
            Assert.AreEqual(fragment, lines[0]);
            using var entry = JsonDocument.Parse(lines[1]);
            Assert.AreEqual("future", entry.RootElement.GetProperty("Target").GetString());
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>await recoveredAudit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> 为真。
    /// <para>Checks that Audit Recovery Append Preserves Encoding And Alignment. The final condition <c>await recoveredAudit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 }</c> must be true.</para>
    /// </summary>
    /// <param name="codePage">传给 GetEncoding 的 int 输入。 / int input to GetEncoding.</param>
    /// <param name="emitPreamble">传给 AuditRecoveryAppendPreservesEncodingAndAlignment 的 bool 输入。 / bool input to AuditRecoveryAppendPreservesEncodingAndAlignment.</param>
    /// <param name="delimiter">传给 AuditRecoveryAppendPreservesEncodingAndAlignment 的 string 输入。 / string input to AuditRecoveryAppendPreservesEncodingAndAlignment.</param>
    /// <param name="partialUnit">传给 AuditRecoveryAppendPreservesEncodingAndAlignment 的 bool 输入。 / bool input to AuditRecoveryAppendPreservesEncodingAndAlignment.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Audit append retains the source encoding and isolates incomplete code units")]
    [DataRow(65001, false, "\r\n", false)]
    [DataRow(65001, true, "\r", false)]
    [DataRow(1200, true, "\r\n", false)]
    [DataRow(1201, true, "", false)]
    [DataRow(12000, true, "\n", false)]
    [DataRow(12001, true, "\r", false)]
    [DataRow(1200, true, "\n", true)]
    [DataRow(12000, true, "\r\n", true)]
    public async Task AuditRecoveryAppendPreservesEncodingAndAlignment(int codePage, bool emitPreamble, string delimiter, bool partialUnit)
    {
        var encoding = Encoding.GetEncoding(codePage);
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        Directory.CreateDirectory(testDirectory);
        byte[] preamble = emitPreamble ? encoding.GetPreamble() : [];
        byte[] before = [.. preamble, .. encoding.GetBytes(MakeAuditRecoveryRecord("Legacy") + delimiter)];
        byte[] original = before;
        if (partialUnit)
        {
            byte[] torn = encoding.GetBytes(MakeAuditRecoveryRecord("Torn"));
            // Zero padding alone could turn the incomplete closing brace into valid JSON.
            original = [.. before, .. torn.AsSpan(0, torn.Length - encoding.GetByteCount("}") + 1)];
        }
        await File.WriteAllBytesAsync(recovery, original);

        using (var unavailable = BuildRecoveryHost())
        {
            using var observer = new FileStream(recovery, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var store = unavailable.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = unavailable.Services.GetRequiredService<IDfuiAuditStore>();
            await RunSqlAsync(store, """
                CREATE TRIGGER reject_encoded_recovery BEFORE INSERT ON dfui_audit_log
                BEGIN SELECT RAISE(ABORT, 'fixture unavailable'); END;
                """);
            await unavailable.StartAsync();
            try
            {
                Assert.IsTrue(audit.EnqueueAudit("OP", "Operator", "Recovery", "New"));
                await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.IsTrue(observer.Length > original.Length, "The already-open recovery file must receive the append.");
            }
            finally { await unavailable.StopAsync(); }
        }

        byte[] appended = await File.ReadAllBytesAsync(recovery);
        Assert.IsTrue(appended.Length > original.Length && appended.AsSpan().StartsWith(original));
        Assert.IsFalse(File.Exists(recovery + ".append"));
        using var recovered = BuildRecoveryHost();
        var recoveredStore = recovered.Services.GetRequiredService<IDfuiSqliteStore>();
        var recoveredAudit = recovered.Services.GetRequiredService<IDfuiAuditStore>();
        await RunSqlAsync(recoveredStore, "DROP TRIGGER reject_encoded_recovery;");
        await recovered.StartAsync();
        try
        {
            if (partialUnit)
            {
                var error = await Assert.ThrowsExactlyAsync<IOException>(() => recoveredStore.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.Contains("1 unreadable audit records", error.InnerException?.Message ?? "");
                CollectionAssert.AreEqual(appended, await File.ReadAllBytesAsync(recovery));
            }
            else
            {
                await recoveredStore.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10));
                Assert.IsFalse(File.Exists(recovery));
            }
            var records = await recoveredAudit.QueryRecentAuditAsync();
            Assert.IsTrue(records.OrderBy(record => record.Id).Select(record => record.Target).SequenceEqual(["Legacy", "New"]));
            Assert.IsTrue(await recoveredAudit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
        }
        finally { await recovered.StopAsync(); }

        IHost BuildRecoveryHost()
        {
            var builder = CreateTestBuilder(sqlite: true);
            builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
            return builder.Build();
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuditRecoveryResumesPendingAppend，核对触发条件和可观察结果。
    /// <para>Checks that audit Recovery Resumes Pending Append.</para>
    /// </summary>
    /// <param name="halvesWritten">传给 AuditRecoveryResumesPendingAppend 的 int 输入。 / int input to AuditRecoveryResumesPendingAppend.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Audit recovery resumes a staged append at any matching write boundary")]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    public async Task AuditRecoveryResumesPendingAppend(int halvesWritten)
    {
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        Directory.CreateDirectory(testDirectory);
        byte[] prefix = Encoding.Unicode.GetBytes(MakeAuditRecoveryRecord("Legacy") + "\r\n");
        byte[] original = [.. Encoding.Unicode.GetPreamble(), .. prefix];
        byte[] payload = Encoding.Unicode.GetBytes(MakeAuditRecoveryRecord("Pending") + "\r\n");
        int appendedLength = payload.Length * halvesWritten / 2;
        await File.WriteAllBytesAsync(recovery, [.. original, .. payload.AsSpan(0, appendedLength)]);
        await File.WriteAllBytesAsync(recovery + ".append", CreatePendingRecoveryAppend(original.Length, payload));

        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
        await host.StartAsync();
        try
        {
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10));
            var rows = await audit.QueryRecentAuditAsync();
            Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => row.Target).SequenceEqual(["Legacy", "Pending"]));
            Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
            Assert.IsFalse(File.Exists(recovery));
            Assert.IsFalse(File.Exists(recovery + ".append"));
        }
        finally { await host.StopAsync(); }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuditRecoveryPreservesConflictingAppend，核对触发条件和可观察结果。
    /// <para>Checks that audit Recovery Preserves Conflicting Append.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Conflicting audit append bytes preserve both recovery files and fault flush")]
    public async Task AuditRecoveryPreservesConflictingAppend()
    {
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        Directory.CreateDirectory(testDirectory);
        byte[] original = Encoding.UTF8.GetBytes(MakeAuditRecoveryRecord("Legacy") + "\r\n");
        byte[] payload = Encoding.UTF8.GetBytes(MakeAuditRecoveryRecord("Pending") + "\r\n");
        byte[] current = [.. original, 0xff];
        byte[] journal = CreatePendingRecoveryAppend(original.Length, payload);
        await File.WriteAllBytesAsync(recovery, current);
        await File.WriteAllBytesAsync(recovery + ".append", journal);

        using var host = CreateTestBuilder(sqlite: true).Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await host.StartAsync();
        try
        {
            var error = await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
            Assert.Contains("conflicts with bytes", error.InnerException?.Message ?? "");
            CollectionAssert.AreEqual(current, await File.ReadAllBytesAsync(recovery));
            CollectionAssert.AreEqual(journal, await File.ReadAllBytesAsync(recovery + ".append"));
        }
        finally { await host.StopAsync(); }
    }

    private static byte[] CreatePendingRecoveryAppend(long offset, byte[] payload)
    {
        var header = new byte[16];
        "DFUIAPP1"u8.CopyTo(header);
        BinaryPrimitives.WriteInt64LittleEndian(header.AsSpan(8), offset);
        return [.. header, .. payload];
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>File.Exists(batches[0])</c> 为假。
    /// <para>Checks that Audit Recovery Isolates New Batches From Append Conflict. The final condition <c>File.Exists(batches[0])</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Conflicting recovery files leave later failed audit batches independently recoverable")]
    public async Task AuditRecoveryIsolatesNewBatchesFromAppendConflict()
    {
        string recovery = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        string pending = recovery + ".append";
        Directory.CreateDirectory(testDirectory);
        byte[] prefix = Encoding.UTF8.GetBytes(MakeAuditRecoveryRecord("Old") + "\r\n");
        byte[] payload = Encoding.UTF8.GetBytes(MakeAuditRecoveryRecord("Blocked") + "\r\n");
        byte[] mainConflict = [.. prefix, 0xff];
        byte[] pendingConflict = CreatePendingRecoveryAppend(prefix.Length, payload);
        await File.WriteAllBytesAsync(recovery, mainConflict);
        await File.WriteAllBytesAsync(pending, pendingConflict);

        using (var unavailable = BuildRecoveryHost())
        {
            var store = unavailable.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = unavailable.Services.GetRequiredService<IDfuiAuditStore>();
            await RunSqlAsync(store, """
                CREATE TRIGGER reject_next_audit BEFORE INSERT ON dfui_audit_log
                BEGIN SELECT RAISE(ABORT, 'fixture unavailable'); END;
                """);
            await unavailable.StartAsync();
            try
            {
                foreach (var target in new[] { "First", "Second" })
                {
                    Assert.IsTrue(audit.EnqueueAudit("OP", "Operator", "Recovery", target));
                    await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
                }
            }
            finally { await unavailable.StopAsync(); }
        }

        string[] batches = Directory.GetFiles(testDirectory, "dfui-deadletter.jsonl.batch-*.jsonl").Order(StringComparer.Ordinal).ToArray();
        Assert.HasCount(2, batches);
        byte[] firstBatch = await File.ReadAllBytesAsync(batches[0]);
        await File.AppendAllLinesAsync(batches[0], ["{\"EventId\":"]);
        byte[] damagedBatch = await File.ReadAllBytesAsync(batches[0]);

        using (var recovering = BuildRecoveryHost())
        {
            var store = recovering.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = recovering.Services.GetRequiredService<IDfuiAuditStore>();
            await RunSqlAsync(store, "DROP TRIGGER reject_next_audit;");
            await recovering.StartAsync();
            try
            {
                var error = await Assert.ThrowsExactlyAsync<IOException>(() => store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(10)));
                Assert.Contains("conflicts with bytes", error.InnerException?.Message ?? "");
                var rows = await audit.QueryRecentAuditAsync();
                Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => row.Target).SequenceEqual(["First", "Second"]));
                Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 2 });
                CollectionAssert.AreEqual(mainConflict, await File.ReadAllBytesAsync(recovery));
                CollectionAssert.AreEqual(pendingConflict, await File.ReadAllBytesAsync(pending));
                CollectionAssert.AreEqual(damagedBatch, await File.ReadAllBytesAsync(batches[0]));
                Assert.IsFalse(File.Exists(batches[1]));
            }
            finally { await recovering.StopAsync(); }
        }

        // Model repairing the two fixture files after their original bytes were checked.
        await File.WriteAllBytesAsync(recovery, prefix);
        await File.WriteAllBytesAsync(batches[0], firstBatch);
        using var repaired = BuildRecoveryHost();
        await repaired.StartAsync();
        try
        {
            await repaired.Services.GetRequiredService<IDfuiSqliteStore>().FlushAsync().WaitAsync(TimeSpan.FromSeconds(10));
            var audit = repaired.Services.GetRequiredService<IDfuiAuditStore>();
            var rows = await audit.QueryRecentAuditAsync();
            Assert.IsTrue(rows.OrderBy(row => row.Id).Select(row => row.Target).SequenceEqual(["First", "Second", "Old", "Blocked"]));
            Assert.IsTrue(await audit.VerifyIntegrityAsync() is { IsValid: true, VerifiedRows: 4 });
            Assert.IsFalse(File.Exists(recovery));
            Assert.IsFalse(File.Exists(pending));
            Assert.IsFalse(File.Exists(batches[0]));
        }
        finally { await repaired.StopAsync(); }

        IHost BuildRecoveryHost()
        {
            var builder = CreateTestBuilder(sqlite: true);
            builder.Services.ConfigureDfuiSqlite(options => options.EnableAuditHashChain = true);
            return builder.Build();
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 ShutdownPersistsAuditRetriesAtDeadline，核对触发条件和可观察结果。
    /// <para>Checks that shutdown Persists Audit Retries At Deadline.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Shutdown deadline spills pending audit retries before the host returns")]
    public async Task ShutdownPersistsAuditRetriesAtDeadline()
    {
        var deadLetter = Path.Combine(testDirectory, "dfui-deadletter.jsonl");
        using var host = CreateTestBuilder(sqlite: true).Build();
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await RunSqlAsync(sqlite, "CREATE TRIGGER reject_shutdown_audit BEFORE INSERT ON dfui_audit_log BEGIN SELECT RAISE(ABORT, 'simulated shutdown rejection'); END;");
        await host.StartAsync();
        for (int row = 0; row < 50; row++)
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OP", "Operator", "Shutdown", row.ToString()), "Fixture audit admission failed.");
        using var deadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
        try { await host.StopAsync(deadline.Token).WaitAsync(TimeSpan.FromSeconds(6)); }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested) { }
        Assert.IsTrue(File.Exists(deadLetter) && File.ReadLines(deadLetter).Count() == 50,
            "The host returned before writing all pending audit records to its fallback.");
        Assert.IsTrue((await sqlite.GetStatsAsync()).AuditRowCount == 0, "Rejected shutdown batch partially committed.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 LocalizedDisplayNamesUseAStableAppFolder，核对触发条件和可观察结果。
    /// <para>Checks that localized Display Names Use AStable App Folder.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 LocalizedDisplayNamesUseAStableAppFolder 所要求的操作。 / The current state prevents completion of localized display names use astable app folder.</exception>
    [TestMethod(DisplayName = "Localized display names keep a stable app folder and explicit data directories retain precedence")]
    public Task LocalizedDisplayNamesUseAStableAppFolder()
    {
        var storage = new DfuiStorageOptions { DataDirectory = testDirectory };
        var host = new DfuiHostOptions { AppId = "Factory.Workbench", DisplayName = "工序台" };
        Assert.IsTrue(storage.ResolveApplicationDataDirectory(host) == testDirectory, "An explicitly configured data directory was ignored.");
        foreach (var invalid in new[] { "工序台", "../line", "NUL.settings", "ends." })
        {
            try
            {
                host.AppId = invalid;
                throw new InvalidOperationException($"An invalid ASCII app ID was accepted: {invalid}");
            }
            catch (ArgumentException) { }
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 验证 HostingTests 的场景 ConfigMigratesAndPreservesAnImmutableSnapshot，核对触发条件和可观察结果。
    /// <para>Checks that config Migrates And Preserves An Immutable Snapshot.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Config migrates legacy JSON, protects snapshots, and preserves its backup across repeated recovery")]
    public async Task ConfigMigratesAndPreservesAnImmutableSnapshot()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiConfigMigration<RecipePreferencesMigration>();
        builder.Services.ConfigureDfuiStorage(options => options.RememberLastSignedInAccount = false);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        const string legacy = """
            {
              "themeMode": "Dark",
              "accentColorHex": "#FF00D9F5",
              "lastSignedInAccount": "OLD-FIXTURE",
              "customSections": { "ControlLine": { "LegacyCounter": 42 } },
              "unrelatedHostPreference": true
            }
            """;
        await File.WriteAllTextAsync(store.FilePath, legacy);
        await File.WriteAllTextAsync(store.FilePath + ".bak", legacy);
        var loaded = await store.LoadAsync();
        Assert.IsTrue(loaded.SchemaVersion == 2 && store.Snapshot.SchemaVersion == 2, "Custom migration did not advance the version.");
        Assert.IsTrue(store.GetSection("controlline", new RecipePreferences(-1)).Counter == 42, "Migrated section was lost or became case-sensitive.");
        Assert.IsTrue(loaded.LastSignedInAccount is null, "Previous account remained visible with account persistence disabled.");
        Assert.IsTrue(!File.ReadAllText(store.FilePath).Contains("OLD-FIXTURE") && !File.ReadAllText(store.FilePath + ".bak").Contains("OLD-FIXTURE"),
            "Old account was retained in the active file or backup.");
        Assert.IsTrue(store.Snapshot.AdditionalProperties["unrelatedHostPreference"].GetBoolean(), "Migration dropped an unrelated preference.");

        loaded.CustomSections.Clear();
        store.Current.ThemeMode = DfuiThemeMode.Light;
        Assert.IsTrue(store.Snapshot.ThemeMode == DfuiThemeMode.Dark && store.Snapshot.CustomSections.Count == 1,
            "A detached settings object mutated the committed snapshot.");
        var previous = store.Snapshot;
        await store.UpdateAsync(_ => { });
        Assert.IsTrue(ReferenceEquals(previous, store.Snapshot), "An unchanged update replaced the committed revision.");
        await store.UpdateAsync(settings => settings.IsNavigationRailPinned = true);
        Assert.IsTrue(store.Snapshot.IsNavigationRailPinned && !previous.IsNavigationRailPinned, "A later write mutated its preceding revision.");

        for (int corruption = 0; corruption < 2; corruption++)
        {
            await File.WriteAllTextAsync(store.FilePath, "{malformed");
            Assert.IsTrue((await store.LoadAsync()).ThemeMode == DfuiThemeMode.Dark, "Repeated recovery overwrote the valid backup.");
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FutureConfigSchemaIsPreserved，核对触发条件和可观察结果。
    /// <para>Checks that future Config Schema Is Preserved.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 FutureConfigSchemaIsPreserved 所要求的操作。 / The current state prevents completion of future config schema is preserved.</exception>
    [TestMethod(DisplayName = "Unrecognized future config schemas are preserved")]
    public async Task FutureConfigSchemaIsPreserved()
    {
        using var host = CreateTestBuilder().Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        const string future = "{\"schemaVersion\":999,\"themeMode\":\"Dark\"}";
        await File.WriteAllTextAsync(store.FilePath, future);
        try
        {
            await store.UpdateAsync(settings => settings.IsNavigationRailPinned = true);
            throw new Exception("The store should reject writes to an unrecognized schema.");
        }
        catch (InvalidDataException error) when (error.Message.Contains("999"))
        {
            Assert.IsTrue(File.ReadAllText(store.FilePath) == future, "An unsupported settings file was overwritten.");
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 InvalidMigrationOutputPreservesFiles，核对触发条件和可观察结果。
    /// <para>Checks that invalid Migration Output Preserves Files.</para>
    /// </summary>
    /// <param name="recoverFromBackup">传给 InvalidMigrationOutputPreservesFiles 的 bool 输入。 / bool input to InvalidMigrationOutputPreservesFiles.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Invalid migration output preserves configuration files and a corrected retry retains preferences")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task InvalidMigrationOutputPreservesFiles(bool recoverFromBackup)
    {
        var builder = CreateTestBuilder();
        var migration = new ConfigOutputProbeMigration();
        builder.Services.AddSingleton<IDfuiConfigMigration>(migration);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        const string valid = """{"schemaVersion":1,"themeMode":"Dark","customSections":{"FieldCounter":37},"foreignPreference":true}""";
        const string older = """{"schemaVersion":1,"themeMode":"Light","customSections":{"FieldCounter":29}}""";
        string primary = recoverFromBackup ? "{truncated" : valid;
        string backup = recoverFromBackup ? valid : older;
        await File.WriteAllTextAsync(store.FilePath, primary);
        await File.WriteAllTextAsync(store.FilePath + ".bak", backup);
        var before = store.Snapshot;

        var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.LoadAsync());
        Assert.IsTrue(error.Message.Contains("produced invalid settings", StringComparison.Ordinal));
        Assert.IsInstanceOfType<JsonException>(error.InnerException);
        Assert.AreEqual(primary, await File.ReadAllTextAsync(store.FilePath));
        Assert.AreEqual(backup, await File.ReadAllTextAsync(store.FilePath + ".bak"));
        Assert.AreSame(before, store.Snapshot);

        migration.Broken = false;
        var retried = await store.LoadAsync();
        Assert.AreEqual(2, retried.SchemaVersion);
        Assert.AreEqual(DfuiThemeMode.Dark, retried.ThemeMode);
        Assert.AreEqual(37, store.GetSection("counter", -1));
        Assert.IsTrue(retried.AdditionalProperties["foreignPreference"].GetBoolean());
        Assert.AreEqual(valid, await File.ReadAllTextAsync(store.FilePath + ".bak"));
    }

    /// <summary>
    /// 验证 HostingTests 的场景 DuplicateConfigVersionFailsClosed，核对触发条件和可观察结果。
    /// <para>Checks that duplicate Config Version Fails Closed.</para>
    /// </summary>
    /// <param name="duplicateProperty">传给 DuplicateConfigVersionFailsClosed 的 string 输入。 / string input to DuplicateConfigVersionFailsClosed.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Duplicate schema versions cannot downgrade or overwrite the preferences file")]
    [DataRow("schemaVersion")]
    [DataRow("SchemaVersion")]
    public async Task DuplicateConfigVersionFailsClosed(string duplicateProperty)
    {
        using var host = CreateTestBuilder().Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        string ambiguous = $$"""{"schemaVersion":1,"{{duplicateProperty}}":999,"themeMode":"Dark"}""";
        const string backup = """{"schemaVersion":1,"themeMode":"Light"}""";
        await File.WriteAllTextAsync(store.FilePath, ambiguous);
        await File.WriteAllTextAsync(store.FilePath + ".bak", backup);

        var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(
            () => store.UpdateAsync(settings => settings.IsNavigationRailPinned = true));
        Assert.IsTrue(error.Message.Contains("multiple schemaVersion properties", StringComparison.Ordinal));
        Assert.AreEqual(ambiguous, await File.ReadAllTextAsync(store.FilePath));
        Assert.AreEqual(backup, await File.ReadAllTextAsync(store.FilePath + ".bak"));
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AccountCleanupPreservesFilesWhenRetainedBackupIsRejected，核对触发条件和可观察结果。
    /// <para>Checks that account Cleanup Preserves Files When Retained Backup Is Rejected.</para>
    /// </summary>
    /// <param name="invalidBackup">传给 AreEqual 的 string 输入。 / string input to AreEqual.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Account cleanup validates the retained backup before replacing the primary")]
    [DataRow("""{"schemaVersion":999,"themeMode":"Light"}""")]
    [DataRow("""{"schemaVersion":1,"SchemaVersion":999,"themeMode":"Light"}""")]
    public async Task AccountCleanupPreservesFilesWhenRetainedBackupIsRejected(string invalidBackup)
    {
        var builder = CreateTestBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.RememberLastSignedInAccount = false);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        const string primary = """{"schemaVersion":1,"themeMode":"Dark","lastSignedInAccount":"MAIN-TEST","customSections":{"Counter":42}}""";
        const string backup = """{"schemaVersion":1,"themeMode":"Light","lastSignedInAccount":"BACKUP-TEST","customSections":{"Counter":26}}""";
        string backupPath = store.FilePath + ".bak";
        await File.WriteAllTextAsync(store.FilePath, primary);
        await File.WriteAllTextAsync(backupPath, invalidBackup);
        var previous = store.Snapshot;

        var error = await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.LoadAsync());
        StringAssert.Contains(error.Message, backupPath);
        Assert.AreEqual(primary, await File.ReadAllTextAsync(store.FilePath));
        Assert.AreEqual(invalidBackup, await File.ReadAllTextAsync(backupPath));
        Assert.AreSame(previous, store.Snapshot);

        await File.WriteAllTextAsync(backupPath, backup);
        var loaded = await store.LoadAsync();
        Assert.AreEqual(DfuiThemeMode.Dark, loaded.ThemeMode);
        Assert.AreEqual(42, store.GetSection("Counter", -1));
        Assert.IsNull(loaded.LastSignedInAccount);
        Assert.IsFalse((await File.ReadAllTextAsync(store.FilePath)).Contains("MAIN-TEST", StringComparison.Ordinal));
        using var recoveredBackup = JsonDocument.Parse(await File.ReadAllTextAsync(backupPath));
        Assert.IsFalse(recoveredBackup.RootElement.TryGetProperty("lastSignedInAccount", out _));
        Assert.AreEqual(26, recoveredBackup.RootElement.GetProperty("customSections").GetProperty("Counter").GetInt32());
    }

    /// <summary>
    /// 在 Hosting 场景下核对 <c>backup</c>，期望结果为 <c>cleanBackup</c>。
    /// <para>Checks that Account Cleanup Sees Original Json Even When Migration Removes Account by comparing <c>backup</c> with <c>cleanBackup</c>.</para>
    /// </summary>
    /// <param name="recoverFromBackup">传给 WriteAllTextAsync 的 bool 输入。 / bool input to WriteAllTextAsync.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Migration cannot hide a stored account from backup cleanup")]
    [DataRow(false)]
    [DataRow(true)]
    public async Task AccountCleanupSeesOriginalJsonEvenWhenMigrationRemovesAccount(bool recoverFromBackup)
    {
        var builder = CreateTestBuilder();
        var migration = new RemoveLegacyAccountMigration();
        builder.Services.AddSingleton<IDfuiConfigMigration>(migration);
        builder.Services.ConfigureDfuiStorage(options => options.RememberLastSignedInAccount = false);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        Directory.CreateDirectory(testDirectory);
        const string legacy = """{"schemaVersion":1,"themeMode":"Dark","LastSignedInAccount":"RAW-MIGRATION-TEST","customSections":{"Counter":42}}""";
        const string cleanBackup = """{"schemaVersion":2,"themeMode":"Light","customSections":{"Counter":26}}""";
        string backupPath = store.FilePath + ".bak";
        await File.WriteAllTextAsync(store.FilePath, recoverFromBackup ? "{truncated" : legacy);
        await File.WriteAllTextAsync(backupPath, recoverFromBackup ? legacy : cleanBackup);

        var loaded = await store.LoadAsync();
        Assert.AreEqual(2, loaded.SchemaVersion);
        Assert.AreEqual(DfuiThemeMode.Dark, loaded.ThemeMode);
        Assert.AreEqual(42, store.GetSection("Counter", -1));
        Assert.IsNull(loaded.LastSignedInAccount);
        Assert.AreEqual(1, migration.Calls);
        Assert.IsFalse((await File.ReadAllTextAsync(store.FilePath)).Contains("RAW-MIGRATION-TEST", StringComparison.Ordinal));
        string backup = await File.ReadAllTextAsync(backupPath);
        if (recoverFromBackup)
        {
            Assert.IsFalse(backup.Contains("RAW-MIGRATION-TEST", StringComparison.Ordinal));
            using var recoveredBackup = JsonDocument.Parse(backup);
            Assert.AreEqual(42, recoveredBackup.RootElement.GetProperty("customSections").GetProperty("Counter").GetInt32());
        }
        else
        {
            Assert.AreEqual(cleanBackup, backup);
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 ConfigExtensionDataRejectsReservedNames，核对触发条件和可观察结果。
    /// <para>Checks that config Extension Data Rejects Reserved Names.</para>
    /// </summary>
    /// <param name="name">传给 GetSection 的 string 输入。 / string input to GetSection.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Extension data cannot overwrite framework settings or bypass account privacy")]
    [DataRow("schemaVersion")]
    [DataRow("SCHEMAVERSION")]
    [DataRow("themeMode")]
    [DataRow("lastSignedInAccount")]
    [DataRow("LASTSIGNEDINACCOUNT")]
    public async Task ConfigExtensionDataRejectsReservedNames(string name)
    {
        var builder = CreateTestBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.RememberLastSignedInAccount = false);
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        await store.LoadAsync();
        await store.UpdateAsync(settings =>
        {
            settings.ThemeMode = DfuiThemeMode.Dark;
            settings.AdditionalProperties["hostExtension"] = JsonSerializer.SerializeToElement(42);
        });
        var previous = store.Snapshot;
        var primary = await File.ReadAllBytesAsync(store.FilePath);
        var backup = await File.ReadAllBytesAsync(store.FilePath + ".bak");
        int notifications = 0;
        store.SettingsChanged += (_, _) => notifications++;

        var error = await Assert.ThrowsExactlyAsync<ArgumentException>(() => store.UpdateAsync(settings =>
            settings.AdditionalProperties[name] = JsonSerializer.SerializeToElement("RESERVED-FIXTURE")));
        StringAssert.Contains(error.Message, name);
        CollectionAssert.AreEqual(primary, await File.ReadAllBytesAsync(store.FilePath));
        CollectionAssert.AreEqual(backup, await File.ReadAllBytesAsync(store.FilePath + ".bak"));
        Assert.AreSame(previous, store.Snapshot);
        Assert.AreEqual(0, notifications);

        await store.SetSectionAsync(name, 26);
        var loaded = await store.LoadAsync();
        Assert.AreEqual(DfuiThemeMode.Dark, loaded.ThemeMode);
        Assert.IsNull(loaded.LastSignedInAccount);
        Assert.AreEqual(42, loaded.AdditionalProperties["hostExtension"].GetInt32());
        Assert.AreEqual(26, store.GetSection(name, -1));
    }

    /// <summary>
    /// 验证 HostingTests 的场景 RapidThemeUpdatesCommitOnce，核对触发条件和可观察结果。
    /// <para>Checks that rapid Theme Updates Commit Once.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Rapid theme and accent changes commit one final preferences revision")]
    public async Task RapidThemeUpdatesCommitOnce()
    {
        using var host = CreateTestBuilder().Build();
        var config = host.Services.GetRequiredService<IDfuiConfigStore>();
        var theme = host.Services.GetRequiredService<IDfuiThemeService>();
        await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
        int writes = 0;
        var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        config.SettingsChanged += (_, settings) =>
        {
            Interlocked.Increment(ref writes);
            if (settings.ThemeMode == DfuiThemeMode.Dark && settings.AccentColorHex == DfuiAppSettings.ToHex(DfuiAccentPresets.ProtocolCyan))
                saved.TrySetResult();
        };

        theme.SetAccentColor(DfuiAccentPresets.SafetyOrange);
        theme.SetTheme(DfuiThemeMode.Dark);
        theme.SetAccentColor(DfuiAccentPresets.ProtocolCyan);
        await saved.Task.WaitAsync(TimeSpan.FromSeconds(4));
        Assert.IsTrue(writes == 1, $"Expected one coalesced settings revision, received {writes}.");
        Assert.IsTrue(config.Snapshot.ThemeMode == DfuiThemeMode.Dark && config.Snapshot.AccentColorHex == DfuiAppSettings.ToHex(DfuiAccentPresets.ProtocolCyan),
            "Debounce did not persist the final theme and accent together.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FileLoggingCapturesUnobservedTaskFailures，核对触发条件和可观察结果。
    /// <para>Checks that file Logging Captures Unobserved Task Failures.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Rolling file logger keeps bounded JSON records and records TaskScheduler faults")]
    public async Task FileLoggingCapturesUnobservedTaskFailures()
    {
        var builder = CreateTestBuilder();
        builder.Services.Configure<DfuiFileLoggingOptions>(options =>
        {
            options.MaximumFileBytes = 1_024;
            options.RetainedFiles = 3;
        });
        await using var lifecycle = new DfuiHostLifecycle(builder.Build());
        var logger = lifecycle.GetRequiredService<ILoggerFactory>().CreateLogger("FileLoggingFixture");
        for (int message = 0; message < 9; message++)
            logger.LogInformation("Rolling fixture {Number}: {Content}", message, new string('x', 850));

        string directory = Path.Combine(testDirectory, "logs");
        var segments = Directory.GetFiles(directory, "*.jsonl");
        Assert.IsTrue(segments.Length == 3, $"Expected 3 retained segments, observed {segments.Length}.");
        Assert.IsTrue(ReadLogMessages(directory).Any(line => line.Contains("Rolling fixture 8", StringComparison.Ordinal)), "Rolling removed the newest record.");
        var task = DropFaultedTask();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
        while (!ReadLogMessages(directory).Any(line => line.Contains("TaskScheduler.UnobservedTaskException")))
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(20, timeout.Token);
        }
        Assert.IsTrue(!task.IsAlive, "Faulted Task was not released.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FileLoggingRecordsFinalHostDisposalFaults，核对触发条件和可观察结果。
    /// <para>Checks that file Logging Records Final Host Disposal Faults.</para>
    /// </summary>
    /// <param name="fileLogsEnabled">用于初始化 Enabled 的 bool 值。 / bool value used to initialize Enabled.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "A shutdown disposal failure uses the configured rolling file diagnostics")]
    [DataRow(true)]
    [DataRow(false)]
    public async Task FileLoggingRecordsFinalHostDisposalFaults(bool fileLogsEnabled)
    {
        var builder = CreateTestBuilder();
        builder.Services.Configure<DfuiFileLoggingOptions>(options =>
        {
            options.Enabled = fileLogsEnabled;
            options.MinimumLevel = LogLevel.Critical;
        });
        builder.Services.AddSingleton<ShutdownLoggingDisposer>();
        await using var lifecycle = new DfuiHostLifecycle(builder.Build());
        var probe = lifecycle.GetRequiredService<ShutdownLoggingDisposer>();
        string directory = Path.Combine(testDirectory, "logs");
        Assert.IsFalse(Directory.Exists(directory), "The disposal fault must be the first rolling file record.");

        await lifecycle.CloseAsync();
        Assert.AreEqual(1, probe.DisposeCalls);
        Assert.AreEqual(fileLogsEnabled, Directory.Exists(directory));
        var records = Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "*.jsonl").SelectMany(File.ReadLines).Where(line =>
                line.Contains("DfuiHostLifecycle.HostDisposal", StringComparison.Ordinal) &&
                line.Contains(ShutdownLoggingDisposer.ErrorMessage, StringComparison.Ordinal)).ToArray()
            : [];
        Assert.AreEqual(fileLogsEnabled ? 1 : 0, records.Length);
        if (fileLogsEnabled)
        {
            using var record = JsonDocument.Parse(records[0]);
            Assert.AreEqual("Critical", record.RootElement.GetProperty("level").GetString());
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 FatalAppDomainErrorReachesDisk，核对触发条件和可观察结果。
    /// <para>Checks that fatal App Domain Error Reaches Disk.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 FatalAppDomainErrorReachesDisk 所要求的操作。 / The current state prevents completion of fatal app domain error reaches disk.</exception>
    [TestMethod(DisplayName = "A terminating AppDomain exception is written to disk before process exit")]
    public async Task FatalAppDomainErrorReachesDisk()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Test process has no executable path.");
        var info = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        if (Path.GetFileNameWithoutExtension(executable).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            info.ArgumentList.Add(typeof(TestRoleAuthenticator).Assembly.Location);
        info.ArgumentList.Add("--inject-fatal-domain-error");
        info.ArgumentList.Add(testDirectory);
        using var child = Process.Start(info) ?? throw new InvalidOperationException("Could not start the crash fixture.");
        var errorOutput = child.StandardError.ReadToEndAsync();
        await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.IsTrue(child.ExitCode != 0, "Fatal fixture reported success.");
        Assert.IsTrue(ReadLogMessages(Path.Combine(testDirectory, "logs")).Any(line =>
            line.Contains("AppDomain.UnhandledException.Terminating") && line.Contains("DFUI fatal domain logging fixture")),
            $"Fatal exception did not reach disk. Child stderr: {await errorOutput}");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 RetentionPrunesOnlyTelemetryAndIsolatesBenchmarks，核对触发条件和可观察结果。
    /// <para>Checks that retention Prunes Only Telemetry And Isolates Benchmarks.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Telemetry retention prunes only expired telemetry and leaves the diagnostic sandbox isolated")]
    public async Task RetentionPrunesOnlyTelemetryAndIsolatesBenchmarks()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.ConfigureDfuiSqlite(options =>
        {
            options.TelemetryRetention = TimeSpan.FromDays(30);
            options.TelemetryMaintenanceInterval = TimeSpan.FromMilliseconds(40);
            options.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(10);
        });
        using var host = builder.Build();
        var sqlite = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var now = DateTimeOffset.UtcNow;
        await host.StartAsync();
        for (int row = 0; row < 4_120; row++)
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("Old", "pressure", row, timestampUtc: now.AddDays(-31)), "Fixture enqueue failed.");
        Assert.IsTrue(host.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("New", "pressure", 1, timestampUtc: now.AddDays(-29)), "Recent telemetry fixture enqueue failed.");
        Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("Operator", "Operator", "Archive", "Plant", timestampUtc: now.AddDays(-90)), "Old audit fixture enqueue failed.");
        await sqlite.FlushAsync().WaitAsync(TimeSpan.FromSeconds(8));

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        while ((await sqlite.GetStatsAsync(timeout.Token)).TelemetryRowCount != 1)
            await Task.Delay(20, timeout.Token);
        Assert.IsTrue((await host.Services.GetRequiredService<IDfuiTelemetryStore>().QueryRecentTelemetryAsync()).Single().StationCode == "New", "Retention removed recent telemetry.");
        Assert.IsTrue((await host.Services.GetRequiredService<IDfuiAuditStore>().QueryRecentAuditAsync()).Single().Action == "Archive", "Retention removed an audit row.");

        var benchmark = await DfuiSqliteBenchmark.RunAsync();
        using var connection = await sqlite.OpenConnectionAsync();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('_dfui_bench', 'benchmark');";
        Assert.IsTrue((long)command.ExecuteScalar()! == 0L && benchmark.JournalMode == "wal", "Benchmark used the production schema.");
        command.CommandText = "PRAGMA auto_vacuum;";
        Assert.IsTrue((long)command.ExecuteScalar()! == 2L, "Fresh database did not enable incremental vacuum.");
        await host.StopAsync();
    }

    private static IEnumerable<string> ReadLogMessages(string directory)
    {
        foreach (var file in Directory.EnumerateFiles(directory, "*.jsonl"))
        {
            foreach (var line in File.ReadLines(file))
            {
                using var json = JsonDocument.Parse(line);
                var payload = json.RootElement;
                yield return payload.GetProperty("message").GetString() + " " + payload.GetProperty("exception").GetString();
            }
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference DropFaultedTask()
    {
        var completion = new TaskCompletionSource();
        completion.SetException(new InvalidOperationException("Unobserved task logging fixture"));
        return new WeakReference(completion.Task);
    }

    /// <summary>
    /// 验证 HostingTests 的场景 WritableOptionsUpdateConfiguration，核对触发条件和可观察结果。
    /// <para>Checks that writable Options Update Configuration.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Writable options overlay application defaults and publish committed edits to IOptionsMonitor")]
    public async Task WritableOptionsUpdateConfiguration()
    {
        HostApplicationBuilder ConfigureBuilder()
        {
            var configured = CreateTestBuilder();
            configured.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["PlcGateway:Host"] = "factory.example",
                ["PlcGateway:Port"] = "502",
                ["PlcGateway:Counter"] = "0"
            });
            configured.AddDfuiWritableOptions<WritableGateway>("PlcGateway");
            configured.AddDfuiWritableOptions<WritableGateway>("plcgateway");
            return configured;
        }

        var builder = ConfigureBuilder();
        using (var host = builder.Build())
        {
            var config = host.Services.GetRequiredService<IDfuiConfigStore>();
            var options = host.Services.GetRequiredService<IDfuiWritableOptions<WritableGateway>>();
            var monitor = host.Services.GetRequiredService<IOptionsMonitor<WritableGateway>>();
            Assert.IsTrue(options.Value.Host == "factory.example" && monitor.CurrentValue.Port == 502, "Application defaults were not bound.");
            Directory.CreateDirectory(testDirectory);
            await File.WriteAllTextAsync(config.FilePath,
                """{"schemaVersion":1,"customSections":{"PlcGateway":{"port":1502,"counter":7}}}""");
            await config.LoadAsync();
            Assert.IsTrue(monitor.CurrentValue.Port == 1502 && monitor.CurrentValue.Host == "factory.example", "Stored values did not overlay defaults.");

            int changes = 0;
            using var registration = monitor.OnChange((_, _) => Interlocked.Increment(ref changes));
            await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => options.UpdateAsync(value => value.Counter++)));
            Assert.IsTrue(options.Value.Counter == 17 && monitor.CurrentValue.Counter == 17, "Concurrent preference edits lost a committed increment.");
            Assert.IsTrue(changes >= 1, "Writable options skipped monitor reload.");
            options.Value.Counter = 99;
            Assert.IsTrue(options.Value.Counter == 17, "A caller mutated persistent state through its Value object.");
        }
        using var reloaded = ConfigureBuilder().Build();
        await reloaded.Services.GetRequiredService<IDfuiConfigStore>().LoadAsync();
        Assert.IsTrue(reloaded.Services.GetRequiredService<IDfuiWritableOptions<WritableGateway>>().Value.Counter == 17,
            "Writable options were not persisted across a restarted host.");
    }

    /// <summary>
    /// 验证 HostingTests 的场景 StartupHonorsDispatcherAffinityWeightsAndPrerequisites，核对触发条件和可观察结果。
    /// <para>Checks that startup Honors Dispatcher Affinity Weights And Prerequisites.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Startup runs synchronous work off the dispatcher and honors weights and prerequisites")]
    public async Task StartupHonorsDispatcherAffinityWeightsAndPrerequisites()
    {
        var builder = CreateTestBuilder();
        var backgroundStage = new BlockingStartupStage();
        var controlStage = new UiStartupStage();
        builder.Services.AddSingleton<IDfuiStartupTask>(controlStage);
        builder.Services.AddSingleton<IDfuiStartupTask>(backgroundStage);
        using var host = builder.Build();
        var dispatcher = host.Services.GetRequiredService<IDfuiDispatcher>();
        var controller = DispatcherQueueController.CreateOnDedicatedThread();
        dispatcher.Attach(controller.DispatcherQueue);
        try
        {
            int ui = await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId);
            var frames = new List<(double Value, string Status, int Thread)>();
            var runner = host.Services.GetRequiredService<IDfuiStartupRunner>();
            Task run = await dispatcher.EnqueueAsync<Task>(() => runner.RunAsync((value, status) =>
                frames.Add((value, status, Environment.CurrentManagedThreadId))));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(6));
            try
            {
                int worker = await backgroundStage.Entered.Task.WaitAsync(timeout.Token);
                Assert.IsTrue(worker != ui, "Synchronous stage ran on the UI dispatcher.");
                Assert.IsTrue(!controlStage.Entered.Task.IsCompleted, "Dependent stage started before its prerequisite.");
                Assert.IsTrue(await dispatcher.EnqueueAsync(() => Environment.CurrentManagedThreadId).WaitAsync(timeout.Token) == ui,
                    "UI dispatcher stalled during a startup stage.");
            }
            finally
            {
                backgroundStage.Release.Set();
            }
            await run.WaitAsync(timeout.Token);
            Assert.IsTrue(await controlStage.Entered.Task.WaitAsync(timeout.Token) == ui, "The opted-in stage did not run on UI.");
            var observed = await dispatcher.EnqueueAsync(() => frames.ToArray());
            Assert.IsTrue(observed.All(frame => frame.Thread == ui), "Startup progress escaped the attached dispatcher.");
            Assert.IsTrue(observed.Zip(observed.Skip(1)).All(pair => pair.First.Value <= pair.Second.Value), "Weighted progress regressed.");
            var progress = observed.Where(frame => frame.Status == "blocking-half").Select(frame => frame.Value).ToArray();
            // DFUI storage has weight 1; the blocking stage has weight 3; the UI stage has weight 1.
            Assert.IsTrue(progress.Length == 2 && Math.Abs(progress[0] - .5) < .001 && Math.Abs(progress[1] - .8) < .001
                && observed[^1].Value == 1, "Weighted startup progress did not report the midpoint, completion and final frame.");
        }
        finally
        {
            backgroundStage.Release.Dispose();
            await controller.ShutdownQueueAsync();
        }
    }

    /// <summary>
    /// 验证 HostingTests 的场景 MissingStartupDependenciesPreventExecution，核对触发条件和可观察结果。
    /// <para>Checks that missing Startup Dependencies Prevent Execution.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="Exception">当前状态无法完成 MissingStartupDependenciesPreventExecution 所要求的操作。 / The current state prevents completion of missing startup dependencies prevent execution.</exception>
    [TestMethod(DisplayName = "Missing startup dependencies fail before any stage executes")]
    public Task MissingStartupDependenciesPreventExecution()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddSingleton<IDfuiStartupTask>(new UiStartupStage());
        using var host = builder.Build();
        try
        {
            _ = host.Services.GetRequiredService<IDfuiStartupRunner>();
            throw new Exception("A missing prerequisite should be rejected.");
        }
        catch (InvalidOperationException error) when (error.Message.Contains("missing stage 'BootProbe'"))
        {
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// 验证 HostingTests 的场景 CoreHostStartsWithoutSqlite，核对触发条件和可观察结果。
    /// <para>Checks that core Host Starts Without Sqlite.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Host preferences and authentication start without a SQLite service or data file")]
    public async Task CoreHostStartsWithoutSqlite()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiAuthenticator<TestRoleAuthenticator>();
        using var host = builder.Build();
        await host.StartAsync();
        await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
        Assert.IsTrue(host.Services.GetService<IDfuiSqliteStore>() is null && !Directory.GetFiles(testDirectory, "*.db").Any(),
            "The default host depended on a SQLite database.");
        Assert.IsTrue(File.Exists(host.Services.GetRequiredService<IDfuiConfigStore>().FilePath), "Preference storage should work without SQLite.");
        var auth = host.Services.GetRequiredService<IDfuiAuthService>();
        Assert.IsTrue((await auth.SignInAsync(new(DfuiLoginKind.Password, "OP-01", "ok"))).Succeeded, "Core sign-in did not work.");
        await host.StopAsync();
        var prefs = host.Services.GetRequiredService<IDfuiConfigStore>();
        Assert.IsTrue(File.ReadAllText(prefs.FilePath).Contains("OP-01", StringComparison.Ordinal),
            "Generic Host stopped before flushing the remembered account.");
    }

    /// <summary>
    /// 检查 Hosting 场景结束时 <c>store.IsInitialized</c> 为假。
    /// <para>Checks that Default Sqlite Rejects Encryption Before Creating AFile. The final condition <c>store.IsInitialized</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "Default SQLite fails closed when configured to require encryption")]
    public async Task DefaultSqliteRejectsEncryptionBeforeCreatingAFile()
    {
        var builder = CreateTestBuilder();
        builder.Services.AddDfuiSqliteEncryption(_ => "test-only-passphrase");
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var error = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => store.InitializeAsync());
        Assert.Contains("SQLCipher provider", error.Message);
        Assert.IsFalse(File.Exists(store.DatabasePath));
        Assert.IsFalse(store.IsInitialized);
    }

    /// <summary>
    /// 验证 HostingTests 的场景 SqliteBatchingSupportsCustomData，核对触发条件和可观察结果。
    /// <para>Checks that sqlite Batching Supports Custom Data.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "SQLite core batches custom records without installing telemetry or audit tables")]
    public async Task SqliteBatchingSupportsCustomData()
    {
        var builder = CreateTestBuilder();
        builder.AddDfuiSqlite(o => o.WriteBatchFlushInterval = TimeSpan.FromMilliseconds(15));
        builder.Services.AddDfuiSqliteMigration<StructuredValueMigration>();
        builder.Services.AddSingleton<StructuredValueWriter>();
        builder.Services.AddSingleton<IDfuiBatchWriter<StructuredValue>>(services => services.GetRequiredService<StructuredValueWriter>());
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        await store.InitializeAsync();
        Assert.IsTrue(host.Services.GetService<IDfuiTelemetryStore>() is null && host.Services.GetService<IDfuiAuditStore>() is null,
            "SQLite core unexpectedly registered built-in data modules.");

        for (int row = 1; row <= 19; row++)
            Assert.IsTrue(await store.EnqueueAsync(new StructuredValue(row, [row, row + 1], "Fixture")), "Typed queue did not admit a record.");

        await host.StartAsync();
        await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
        var writer = host.Services.GetRequiredService<StructuredValueWriter>();
        Assert.IsTrue(writer.LargestBatch == 19, $"Expected one homogeneous batch, observed {writer.LargestBatch}.");
        await store.SetCacheAsync("fixture", "yes");
        Assert.IsTrue(await store.GetCacheAsync("fixture") == "yes", "SQLite core key-value cache unavailable.");

        using var conn = await store.OpenConnectionAsync();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name LIKE 'dfui_telemetry_%' OR name LIKE 'dfui_audit_%';";
        Assert.IsTrue((long)cmd.ExecuteScalar()! == 0, "The unselected modules provisioned domain tables.");
        cmd.CommandText = "SELECT payload FROM structured_values WHERE id = 19;";
        Assert.IsTrue((string)cmd.ExecuteScalar()! == "[19,20]", "Typed writer lost the numeric array.");
        await host.StopAsync();
    }

    /// <summary>
    /// 验证 HostingTests 拒绝不符合约束的输入，预期抛出 InvalidOperationException。
    /// <para>Checks that Sqlite Commands Transfer To Hosted Writer And Drain In Order by requiring InvalidOperationException.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "SQLite cache and checkpoint preserve the order and drain of earlier queued writes")]
    public async Task SqliteCommandsTransferToHostedWriterAndDrainInOrder()
    {
        var builder = CreateTestBuilder(sqlite: true);
        builder.Services.AddDfuiSqliteMigration<SynchronousProbeMigration>();
        builder.Services.ConfigureDfuiSqlite(options => options.WriteBatchFlushInterval = TimeSpan.FromSeconds(30));
        using var host = builder.Build();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var telemetry = host.Services.GetRequiredService<IDfuiTelemetryStore>();
        var migration = host.Services.GetServices<IDfuiSqliteMigration>().OfType<SynchronousProbeMigration>().Single();
        var timeout = TimeSpan.FromSeconds(4);

        Task beforeStart = store.SetCacheAsync("state", "before start");
        Task afterStart;
        try
        {
            await migration.Entered.Task.WaitAsync(timeout);
            await host.StartAsync().WaitAsync(timeout);
            Assert.IsTrue(telemetry.EnqueueTelemetry("ST-01", "first", 1));

            using var callerCancellation = new CancellationTokenSource();
            Task cancelled = store.SetCacheAsync("cancelled", "do not commit", cancellationToken: callerCancellation.Token);
            callerCancellation.Cancel();
            await Assert.ThrowsAsync<OperationCanceledException>(() => cancelled.WaitAsync(timeout));

            afterStart = store.SetCacheAsync("state", "after start");
            Assert.IsFalse(beforeStart.IsCompleted || afterStart.IsCompleted, "A cache write bypassed the blocked startup handoff.");
        }
        finally { migration.Release.Set(); }

        await Task.WhenAll(beforeStart, afterStart).WaitAsync(timeout);
        Assert.AreEqual("after start", await store.GetCacheAsync("state"));
        Assert.IsNull(await store.GetCacheAsync("cancelled"));
        Assert.AreEqual(1L, (await store.GetStatsAsync()).TelemetryRowCount);

        Assert.IsTrue(telemetry.EnqueueTelemetry("ST-01", "second", 2));
        await store.CheckpointAsync().WaitAsync(timeout);
        Assert.AreEqual(2L, (await store.GetStatsAsync()).TelemetryRowCount);

        Task accepted = store.SetCacheAsync("shutdown", "committed");
        await host.StopAsync().WaitAsync(timeout);
        await accepted.WaitAsync(timeout);
        Assert.AreEqual("committed", await store.GetCacheAsync("shutdown"));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => store.SetCacheAsync("late", "rejected"));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => store.CheckpointAsync());
    }

    /// <summary>
    /// 验证 HostingTests 的场景 ExistingSqliteCanEnableModulesIndependently，核对触发条件和可观察结果。
    /// <para>Checks that existing Sqlite Can Enable Modules Independently.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod(DisplayName = "An existing SQLite database can enable audit and telemetry in independent later starts")]
    public async Task ExistingSqliteCanEnableModulesIndependently()
    {
        var core = CreateTestBuilder();
        core.AddDfuiSqlite();
        using (var host = core.Build())
        {
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await store.SetCacheAsync("before-module", "preserved");
        }

        var auditOnly = CreateTestBuilder();
        auditOnly.AddDfuiSqlite();
        auditOnly.Services.AddDfuiSqliteAudit();
        using (var host = auditOnly.Build())
        {
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            await host.StartAsync();
            Assert.IsTrue(host.Services.GetService<IDfuiTelemetryStore>() is null, "Audit registration enabled telemetry.");
            Assert.IsTrue(host.Services.GetRequiredService<IDfuiAuditStore>().EnqueueAudit("OP", "Operator", "ModuleUpgrade", "Fixture"), "Audit write was rejected.");
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.IsTrue((await store.GetStatsAsync()) is { AuditRowCount: 1, TelemetryRowCount: 0 }, "Audit-only modules reported unexpected rows.");
            await host.StopAsync();
        }

        var both = CreateTestBuilder(sqlite: true);
        using var upgraded = both.Build();
        var sqlite = upgraded.Services.GetRequiredService<IDfuiSqliteStore>();
        await upgraded.StartAsync();
        Assert.IsTrue(upgraded.Services.GetRequiredService<IDfuiTelemetryStore>().EnqueueTelemetry("Station", "Cycle", 1), "Telemetry write was rejected.");
        await sqlite.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsTrue((await sqlite.GetStatsAsync()) is { AuditRowCount: 1, TelemetryRowCount: 1 }, "Module enabling lost the existing audit rows.");
        Assert.IsTrue(await sqlite.GetCacheAsync("before-module") == "preserved", "Module enabling lost existing core data.");
        await upgraded.StopAsync();
    }

    /// <summary>
    /// 验证 HostingTests 的场景 AuditIntegrityDetectsChangedRows，核对触发条件和可观察结果。
    /// <para>Checks that audit Integrity Detects Changed Rows.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 AuditIntegrityDetectsChangedRows 所要求的操作。 / The current state prevents completion of audit integrity detects changed rows.</exception>
    [TestMethod(DisplayName = "Opt-in audit hash chain backfills legacy records, prevents SQL updates, and detects changed content")]
    public async Task AuditIntegrityDetectsChangedRows()
    {
        var existing = CreateTestBuilder(sqlite: true);
        using (var host = existing.Build())
        {
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            await host.StartAsync();
            Assert.IsTrue(audit.EnqueueAudit("Original", "Operator", "PreProtection", "Fixture", "legacy detail"), "Legacy audit enqueue failed.");
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
            Assert.IsTrue((await audit.VerifyIntegrityAsync()) is { Enabled: false, IsValid: null }, "Integrity was enabled without opt-in.");
            await host.StopAsync();
        }

        string protectedTail;
        var protectedBuilder = CreateTestBuilder(sqlite: true);
        protectedBuilder.Services.ConfigureDfuiSqlite(o => o.EnableAuditHashChain = true);
        using (var host = protectedBuilder.Build())
        {
            var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
            var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
            await host.StartAsync();
            var backfilled = await audit.VerifyIntegrityAsync();
            Assert.IsTrue(backfilled is { IsValid: true, VerifiedRows: 1, GuardsPresent: true }, "Legacy audit was not backfilled.");
            Assert.IsTrue(audit.EnqueueAudit("Current", "Engineer", "Append", "Fixture", "厂内审计"), "Protected audit enqueue failed.");
            await store.FlushAsync().WaitAsync(TimeSpan.FromSeconds(5));
            var appended = await audit.VerifyIntegrityAsync();
            Assert.IsTrue(appended is { IsValid: true, VerifiedRows: 2, TailHash.Length: 64 } && appended.TailHash != backfilled.TailHash,
                "The new audit did not extend the chain.");
            protectedTail = appended.TailHash!;
            foreach (string change in new[] {
                "UPDATE dfui_audit_log SET detail='outside change' WHERE id=1;",
                "DELETE FROM dfui_audit_log WHERE id=1;" })
            {
                try
                {
                    await RunSqlAsync(store, change);
                    throw new InvalidOperationException("A direct audit mutation was accepted.");
                }
                catch (SqliteException error) when (error.Message.Contains("append-only")) { }
            }
            await host.StopAsync();
        }

        using var reopened = CreateTestBuilder(sqlite: true).Build();
        var sqlite = reopened.Services.GetRequiredService<IDfuiSqliteStore>();
        var reopenedAudit = reopened.Services.GetRequiredService<IDfuiAuditStore>();
        var intact = await reopenedAudit.VerifyIntegrityAsync();
        Assert.IsTrue(intact is { IsValid: true, VerifiedRows: 2 } && intact.TailHash == protectedTail,
            "Protection or the previous chain digest changed on reopening.");
        // This fixture simulates a database writer that can remove the guard before changing a stored row.
        await RunSqlAsync(sqlite, "DROP TRIGGER dfui_audit_append_only_update; UPDATE dfui_audit_log SET detail='corrupt fixture' WHERE id=2;");
        Assert.IsTrue((await reopenedAudit.VerifyIntegrityAsync()) is { IsValid: false, FirstInvalidRowId: 2, GuardsPresent: false },
            "Integrity verification did not identify the changed row.");
    }

    private static async Task RunSqlAsync(IDfuiSqliteStore sqlite, string statement)
    {
        using var connection = await sqlite.OpenConnectionAsync();
        using var command = connection.CreateCommand();
        command.CommandText = statement;
        command.ExecuteNonQuery();
    }

    private static async Task RespondToLoginAsync(TcpListener listener, TaskCompletionSource arrived, Task release, CancellationToken token)
    {
        using var connection = await listener.AcceptTcpClientAsync(token);
        using var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        while (await reader.ReadLineAsync(token) is { Length: > 0 })
        {
        }
        arrived.TrySetResult();
        await release.WaitAsync(token);
        await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"u8.ToArray(), token);
    }
}
