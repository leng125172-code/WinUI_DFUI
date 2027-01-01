// ============================================================================
// 文件名称 / File Name   : PollingPreferenceTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2027-01-02
// 修改记录 / History     : 2027-01-02 Codex 初始创建 / Initial creation
// 功能说明 / Description : 通过真实工作台存储验证采集时限的保存、迁移与重连。
//                          Verify polling persistence, migration and reconnect through the workbench store.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2027-01-02
// 核心职责 / Core Duty   : 检查默认值、隔离、错误保留以及连接世代。
//                          Check defaults, isolation, preservation of invalid input and session generations.
// 关键约束 / Constraints : 只在独立临时目录和内存模拟器上运行，不能访问现场设备。
//                          Use private temporary directories and the memory simulator only. No field devices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 用实际 JSON 存储提交编辑，再从新的工作台或模拟宿主读取。
/// <para>Commit edits in the real JSON store, then read from a fresh workbench or simulator Host.</para>
/// </summary>
[TestClass]
public sealed class PollingPreferenceTests
{
    private const string Device = DemoCommunicationConnectionService.DeviceId;
    private const string Section = "DfuiCommunicationPolling";
    private static readonly CommunicationPollingOptions Defaults =
        new(TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(2));
    private readonly string _directory = Path.Join(Path.GetTempPath(), $"dfui-poll-{Guid.NewGuid():N}");

    /// <summary>
    /// 只删除本用例的设置目录。
    /// <para>Remove only this case's settings directory.</para>
    /// </summary>
    [TestCleanup]
    public void CleanUp()
    {
        if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
    }

    /// <summary>
    /// 每次构造独立工作台，不启动图形界面。
    /// <para>Build a separate workbench without starting a UI.</para>
    /// </summary>
    /// <param name="migrate">是否加入示例应用的升级步骤。 / Include the test app's migration step.</param>
    /// <returns>独立的工作台宿主。 / An isolated workbench Host.</returns>
    private IHost Workbench(bool migrate = false)
    {
        Directory.CreateDirectory(_directory);
        var builder = DfuiHost.CreateApplicationBuilder();
        builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = _directory);
        if (migrate) builder.Services.AddDfuiConfigMigration<PollingPreferenceMigration>();
        return builder.Build();
    }

    /// <summary>
    /// 旧配置没有轮询节时不落盘默认值。不同设备的并发编辑、时间精度和清除操作互不干扰。
    /// <para>Missing settings do not persist defaults. Concurrent edits, precision and reset stay device-specific.</para>
    /// </summary>
    /// <returns>保存、重开与清除的验证任务。 / Task checking save, reopen and reset.</returns>
    [TestMethod]
    public async Task WorkbenchEditsSurviveRestartAndResetIndependently()
    {
        const string first = "line-A";
        const string second = "line-a";
        var one = new CommunicationPollingOptions(TimeSpan.FromTicks(300_001), TimeSpan.FromTicks(15_000_009));
        var two = new CommunicationPollingOptions(TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(3));
        using (var host = Workbench())
        {
            var store = host.Services.GetRequiredService<IDfuiConfigStore>();
            await File.WriteAllTextAsync(store.FilePath, """
                {"schemaVersion":1,"customSections":{"PlcGateway":{"counter":7}},"extraField":42}
                """);
            await store.LoadAsync();
            var before = store.Snapshot;
            Assert.AreSame(Defaults, before.GetCommunicationPolling(first, Defaults));
            Assert.IsFalse(before.CustomSections.ContainsKey(Section));
            await Task.WhenAll(store.UpdateAsync(s => s.SetCommunicationPolling(first, one)),
                store.UpdateAsync(s => s.SetCommunicationPolling(second, two)));
            Assert.AreSame(Defaults, before.GetCommunicationPolling(second, Defaults));
        }

        using var reopened = Workbench();
        var current = reopened.Services.GetRequiredService<IDfuiConfigStore>();
        await current.LoadAsync();
        var firstRead = current.Snapshot.GetCommunicationPolling(first, Defaults);
        Assert.AreEqual(one.Interval, firstRead.Interval);
        Assert.AreEqual(one.ReadTimeout, firstRead.ReadTimeout);
        Assert.AreEqual(two.Interval, current.Snapshot.GetCommunicationPolling(second, Defaults).Interval);
        Assert.AreEqual(42, current.Snapshot.AdditionalProperties["extraField"].GetInt32());
        Assert.AreEqual(7, current.Snapshot.CustomSections["PlcGateway"].GetProperty("counter").GetInt32());
        await current.UpdateAsync(s => s.SetCommunicationPolling(first, null));
        Assert.AreSame(Defaults, current.Snapshot.GetCommunicationPolling(first, Defaults));
        Assert.AreEqual(two.ReadTimeout, current.Snapshot.GetCommunicationPolling(second, Defaults).ReadTimeout);
        await current.UpdateAsync(s => s.SetCommunicationPolling(second, null));
        Assert.IsFalse(current.Snapshot.CustomSections.ContainsKey(Section));
    }

    /// <summary>
    /// 应用迁移后重启不重复换算周期。配置节没有端点、凭据、写入开关或点表。
    /// <para>Reopening after migration keeps the interval. The section contains no endpoints, credentials, writes or plans.</para>
    /// </summary>
    /// <returns>加载和再次打开已迁移设置的任务。 / Task reopening the migrated settings.</returns>
    [TestMethod]
    public async Task ApplicationMigrationConvertsOnceWithoutReservingRootVersion()
    {
        using (var host = Workbench(migrate: true))
        {
            var store = host.Services.GetRequiredService<IDfuiConfigStore>();
            await File.WriteAllTextAsync(store.FilePath, """
                {"schemaVersion":1,"customSections":{"SampleIntervalMs":375,"other":15}}
                """);
            var settings = await store.LoadAsync();
            Assert.AreEqual(2, settings.SchemaVersion);
            Assert.IsFalse(settings.CustomSections.ContainsKey("SampleIntervalMs"));
            Assert.AreEqual(TimeSpan.FromMilliseconds(375), store.Snapshot.GetCommunicationPolling(Device, Defaults).Interval);
            await store.SaveAsync();
        }

        using var next = Workbench(migrate: true);
        var saved = next.Services.GetRequiredService<IDfuiConfigStore>();
        await saved.LoadAsync();
        var stored = saved.Snapshot.CustomSections[Section];
        Assert.AreEqual(15, saved.Snapshot.CustomSections["other"].GetInt32());
        Assert.AreEqual(1, stored.GetProperty("version").GetInt32());
        Assert.AreEqual(2, stored.EnumerateObject().Count());
        var fields = stored.GetProperty("devices").EnumerateArray().Single();
        Assert.AreEqual(3, fields.EnumerateObject().Count());
        Assert.AreEqual(Device, fields.GetProperty("deviceId").GetString());
        Assert.AreEqual(3_750_000L, fields.GetProperty("intervalTicks").GetInt64());
        Assert.AreEqual(Defaults.ReadTimeout.Ticks, fields.GetProperty("readTimeoutTicks").GetInt64());
    }

    /// <summary>
    /// 新旧配置并存时，迁移必须保留主文件，不覆盖已存在的应用数据。
    /// <para>Keep the primary file intact if old and current sections coexist during migration.</para>
    /// </summary>
    /// <returns>核对冲突时文件原样保留的任务。 / Task checking preservation after a conflict.</returns>
    [TestMethod]
    public async Task ConflictingMigrationLeavesOriginalConfigurationIntact()
    {
        using var host = Workbench(migrate: true);
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        const string input = """
            {"schemaVersion":1,"customSections":{"SampleIntervalMs":100,"DfuiCommunicationPolling":{"version":2}}}
            """;
        await File.WriteAllTextAsync(store.FilePath, input);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => store.LoadAsync());
        Assert.AreEqual(input, await File.ReadAllTextAsync(store.FilePath));
    }

    /// <summary>
    /// 无效记录不能触发部分读取、清除或原地降级。
    /// <para>Refuse partial reads, resets and in-place downgrades of malformed records.</para>
    /// </summary>
    /// <returns>逐项拒绝无效偏好并核对原文件的任务。 / Task rejecting malformed settings and checking the original file.</returns>
    [TestMethod]
    public async Task InvalidEntriesRejectTheWholeEditAndDoNotExposeValues()
    {
        using var host = Workbench();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        await store.LoadAsync();
        const string valid = """{"deviceId":"test-unit","intervalTicks":120000,"readTimeoutTicks":200000}""";
        string[] malformed =
        [
            """{"version":2,"devices":[]}""", """{"version":1,"devices":[],"unexpected":true}""",
            """{"version":1,"version":1,"devices":[]}""", """{"version":1,"devices":"test-unit"}""",
            """{"version":1,"devices":[null]}""", """{"version":1,"devices":[{"deviceId":1}]}""",
            $$"""{"version":1,"devices":[{{valid}},{{valid}}]}""",
            $$"""{"version":1,"devices":[{{valid}},{"deviceId":"bad"}]}""",
            $$"""{"version":1,"devices":[{{valid.Replace("120000", "99999", StringComparison.Ordinal)}}]}""",
            $$"""{"version":1,"devices":[{{valid.Replace("200000", "0", StringComparison.Ordinal)}}]}""",
            $$"""{"version":1,"devices":[{{valid.Replace("120000", "1.25", StringComparison.Ordinal)}}]}"""
        ];
        foreach (string text in malformed)
        {
            await store.UpdateAsync(s => s.CustomSections[Section] = JsonSerializer.Deserialize<JsonElement>(text));
            string prior = await File.ReadAllTextAsync(store.FilePath);
            var error = Assert.ThrowsExactly<InvalidDataException>(
                () => store.Snapshot.GetCommunicationPolling(Device, Defaults));
            Assert.IsFalse(error.ToString().Contains("test-unit", StringComparison.Ordinal));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(
                () => store.UpdateAsync(s => s.SetCommunicationPolling(Device, Defaults)));
            await Assert.ThrowsExactlyAsync<InvalidDataException>(
                () => store.UpdateAsync(s => s.SetCommunicationPolling(Device, null)));
            Assert.AreEqual(prior, await File.ReadAllTextAsync(store.FilePath));
        }
    }

    /// <summary>
    /// 新版本偏好阻止创建模拟宿主。恢复有效设置后允许重新连接。
    /// <para>A future preference version prevents Host creation. Restoring valid settings permits retry.</para>
    /// </summary>
    /// <returns>核对启动拒绝和重试的任务。 / Task checking refusal and retry.</returns>
    [TestMethod]
    public async Task CorruptSectionCannotSilentlySelectFasterDefaults()
    {
        using var host = Workbench();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = limit.Token;
        await store.UpdateAsync(s => s.CustomSections[Section] =
            JsonSerializer.Deserialize<JsonElement>("""{"version":99,"devices":[]}"""), token);
        int registrations = 0;
        await using var connection = new DemoCommunicationConnectionService(
            NullLogger<DemoCommunicationConnectionService>.Instance, _ => registrations++) { Preferences = store };
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => connection.ConnectAsync(token));
        Assert.AreEqual(0, registrations);
        Assert.IsFalse(connection.Snapshot.HostActive);
        Assert.AreEqual(99, store.Snapshot.CustomSections[Section].GetProperty("version").GetInt32());
        await store.UpdateAsync(s => s.CustomSections.Remove(Section), token);
        await connection.ConnectAsync(token);
        Assert.AreEqual(1, registrations);
        await connection.DisconnectAsync(token);
    }

    /// <summary>
    /// 拒绝空白、控制符、无效编码和过长的设备标识，避免写入无法原样读回的名称。
    /// <para>Reject whitespace, control characters, broken encoding and excessive device IDs before writing.</para>
    /// </summary>
    [TestMethod]
    public void RejectsInvalidIdentitiesBeforeCreatingASection()
    {
        var settings = new DfuiAppSettings();
        foreach (string device in new[] { " ", "line ", "\tline", "a\nb", "\uD800", new string('a', 129) })
        {
            Assert.ThrowsExactly<ArgumentException>(() => settings.SetCommunicationPolling(device, Defaults));
            Assert.IsFalse(settings.CustomSections.ContainsKey(Section));
        }
    }

    /// <summary>
    /// 存储变更不重写活动配置。主动重连时使用新时限，写入权限保持禁用。
    /// <para>Active configuration stays fixed. Explicit reconnect takes new timing and keeps writes disabled.</para>
    /// </summary>
    /// <returns>启动、重连和停止两次模拟连接的任务。 / Task covering the two simulated connections and shutdown.</returns>
    [TestMethod]
    public async Task OnlyNewDemoHostUsesChangedTiming()
    {
        using var host = Workbench();
        var store = host.Services.GetRequiredService<IDfuiConfigStore>();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        var token = limit.Token;
        await store.LoadAsync(token);
        var sessions = new List<CommunicationConfiguration>();
        await using var connection = new DemoCommunicationConnectionService(
            NullLogger<DemoCommunicationConnectionService>.Instance,
            services => services.AddSingleton<IHostedService>(provider =>
            {
                sessions.Add(provider.GetRequiredService<CommunicationConfiguration>());
                var observer = new DemoStopObserver();
                observer.Release.SetResult();
                return observer;
            })) { Preferences = store };
        await connection.ConnectAsync(token);
        var initial = sessions.Single().Polling[Device].Options;
        Assert.AreEqual(Defaults.Interval, initial.Interval);
        var updated = new CommunicationPollingOptions(TimeSpan.FromMilliseconds(185), TimeSpan.FromSeconds(3));
        await store.UpdateAsync(s => s.SetCommunicationPolling(Device, updated), token);
        Assert.AreEqual(Defaults.Interval, sessions.Single().Polling[Device].Options.Interval);
        await connection.ReconnectAsync(token);
        Assert.AreEqual(2, sessions.Count);
        Assert.AreEqual(updated.Interval, sessions[1].Polling[Device].Options.Interval);
        Assert.AreEqual(updated.ReadTimeout, sessions[1].Polling[Device].Options.ReadTimeout);
        Assert.IsTrue(sessions.All(c => !c.EnableWrites && c.Devices.Count == 1 && c.EnablePolling));
        await connection.DisconnectAsync(token);
    }
}
