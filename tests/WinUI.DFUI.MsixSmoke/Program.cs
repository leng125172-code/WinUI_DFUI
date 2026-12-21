// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : WinUI.DFUI.MsixSmoke
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 WinUI.DFUI.MsixSmoke 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for WinUI.DFUI.MsixSmoke.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将 MsixSmoke 的实际输出与场景预期比对。
//                          Compare the observed MsixSmoke output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Windows.ApplicationModel;
using Windows.Storage;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

const string ProbeKey = "MsixStorageProbe";
string identityName = Package.Current.Id.Name;
string familyName = Package.Current.Id.FamilyName;
var data = ApplicationData.Current;
string localFolder = data.LocalFolder.Path;
string localCache = data.LocalCacheFolder.Path;
string firstReport = Path.Combine(localFolder, "probe-first.json");
bool restart = File.Exists(firstReport);
string report = restart ? Path.Combine(localFolder, "probe-restart.json") : firstReport;
string runId = Guid.NewGuid().ToString("N");
string? previousRunId = null;
try
{
    if (restart)
    {
        using var first = JsonDocument.Parse(File.ReadAllText(firstReport));
        Require(first.RootElement.GetProperty("Result").GetString() == "PASS", "The first launch did not pass.");
        previousRunId = first.RootElement.GetProperty("RunId").GetString();
    }

    var defaultStorage = await VerifyStoreAsync("Default", localFolder, null);
    string explicitDirectory = Path.Combine(localCache, "Override", "..", "Explicit");
    var explicitStorage = await VerifyStoreAsync("Explicit", Path.GetFullPath(explicitDirectory), explicitDirectory);
    WriteResult(new
    {
        Result = "PASS", PackageFamily = familyName, ProcessId = Environment.ProcessId, RunId = runId, PreviousRunId = previousRunId,
        DefaultStorage = defaultStorage, ExplicitStorage = explicitStorage
    });
    return 0;
}
catch (Exception error)
{
    WriteResult(new { Result = "FAIL", Error = error.ToString() });
    return 1;
}

async Task<object> VerifyStoreAsync(string mode, string expectedDirectory, string? configuredDirectory)
{
    string appId = $"{identityName}.{mode}";
    string legacy = $"{identityName}.Legacy";
    var builder = DfuiHost.CreateApplicationBuilder(configure: options =>
    {
        options.AppId = appId;
        options.DisplayName = "MSIX 工序台存储验证";
    });
    builder.Services.ConfigureDfuiStorage(options =>
    {
        options.DataDirectory = configuredDirectory ?? "";
#pragma warning disable CS0618 // The deprecated option must not supersede the installed package's identity.
        options.ApplicationFolderName = legacy;
#pragma warning restore CS0618
    });
    builder.AddDfuiSqlite();
    builder.Services.AddDfuiSqliteAudit();
    using var host = builder.Build();
    await host.StartAsync();
    try
    {
        string resolved = host.Services.GetRequiredService<IOptions<DfuiStorageOptions>>().Value
            .ResolveApplicationDataDirectory(host.Services.GetRequiredService<IOptions<DfuiHostOptions>>().Value);
        Require(string.Equals(expectedDirectory, resolved, StringComparison.OrdinalIgnoreCase),
            $"{mode} resolved {resolved}, expected {expectedDirectory}.");

        await host.Services.GetRequiredService<IDfuiStartupRunner>().RunAsync((_, _) => { });
        var config = host.Services.GetRequiredService<IDfuiConfigStore>();
        var store = host.Services.GetRequiredService<IDfuiSqliteStore>();
        var audit = host.Services.GetRequiredService<IDfuiAuditStore>();
        string? expectedOldValue = restart ? $"{mode}:{previousRunId}" : null;
        Require(config.GetSection<string?>(ProbeKey, null) == expectedOldValue, $"{mode} read an unexpected saved preference.");
        string? expectedCacheJson = restart ? JsonSerializer.Serialize(expectedOldValue) : null;
        Require(await store.GetCacheAsync(ProbeKey) == expectedCacheJson, $"{mode} read an unexpected saved cache value.");
        if (restart)
        {
            Require((await audit.QueryRecentAuditAsync()).Any(row => row.Action == ProbeKey && row.Detail == expectedOldValue),
                $"{mode} did not recover the previous process's audit row.");
        }

        string value = $"{mode}:{runId}";
        await config.SetSectionAsync(ProbeKey, value);
        await store.SetCacheAsync(ProbeKey, JsonSerializer.Serialize(value));
        Require(audit.EnqueueAudit("Fixture", "Operator", ProbeKey, mode, value), $"{mode} audit queue rejected a record.");
        await store.FlushAsync();
        Require((await audit.QueryRecentAuditAsync()).Any(row => row.Action == ProbeKey && row.Detail == value),
            $"{mode} audit write did not reach SQLite.");
        host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(ProbeKey).LogInformation("Storage probe {Marker}", value);

        string expectedConfig = Path.Combine(expectedDirectory, "dfui-config.json");
        string expectedDatabase = Path.Combine(expectedDirectory, "dfui-local.db");
        Require(string.Equals(config.FilePath, expectedConfig, StringComparison.OrdinalIgnoreCase) &&
            File.Exists(expectedConfig), $"{mode} configuration file was not written to {expectedConfig}.");
        Require(string.Equals(store.DatabasePath, expectedDatabase, StringComparison.OrdinalIgnoreCase) &&
            File.Exists(expectedDatabase), $"{mode} database was not written to {expectedDatabase}.");
        var logLines = Directory.EnumerateFiles(Path.Combine(expectedDirectory, "logs"), $"{appId}-*.jsonl")
            .SelectMany(File.ReadLines).ToArray();
        Require(logLines.Any(line => line.Contains(value, StringComparison.Ordinal)), $"{mode} rolling log did not contain the marker.");
        if (expectedOldValue is not null)
        {
            Require(logLines.Any(line => line.Contains(expectedOldValue, StringComparison.Ordinal)),
                $"{mode} did not retain the previous process's log.");
        }
        return new { AppId = appId, RelativeDirectory = Path.GetRelativePath(Path.GetDirectoryName(localFolder)!, resolved),
            Config = true, Sqlite = true, Audit = true, Log = true, ReadAfterRestart = restart };
    }
    finally
    {
        await host.StopAsync();
    }
}

void WriteResult(object value)
{
    string pending = report + ".tmp";
    File.WriteAllText(pending, JsonSerializer.Serialize(value));
    File.Move(pending, report, overwrite: true);
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
