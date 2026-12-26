// ============================================================================
// 文件名称 / File Name   : Program.cs
// 项目/模块 / Module      : communication-package-consumer
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-27 Codex 验证只读查询和换代 / Verify queries across reconnect
// 功能说明 / Description : 执行 communication-package-consumer 对应的工程核验。
//                          Runs the project checks defined by communication-package-consumer.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按指定输入核对执行结果，并向调用方报告差异。
//                          Evaluate results against the supplied inputs and report discrepancies.
// 关键约束 / Constraints : 仅对当前输入与运行环境作结论，错误不得被当作成功。
//                          Scope results to the supplied inputs and environment. Propagate failures.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Communication.TestKit;

if (args.Length == 4 && args[0] == "load")
{
    await CommunicationLoadProbe.RunAsync(args[1], int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), args[3]);
    return;
}
if (args.Length == 4 && args[0] == "cycles")
{
    await CommunicationLifecycleProbe.RunAsync(args[1], int.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), args[3]);
    return;
}
if (args.Length == 4 && args[0] == "pdb-check")
{
    await CommunicationPdbProbe.RunAsync(args[1], args[2], args[3]);
    return;
}
if (args.Length != 2) throw new ArgumentException("Expected architecture and result path.");
var expectedArchitecture = args[0];
Check(RuntimeInformation.ProcessArchitecture.ToString().Equals(expectedArchitecture, StringComparison.OrdinalIgnoreCase), "Native process architecture differs.");
var deadline = TimeSpan.FromSeconds(15);
CommunicationDeviceDefinition Definition(string id) => new(id, "Simulated device", SimulatorSessionFactory.CapabilityId, null, CommunicationResourceIdentity.Named("simulation", id));
var device = new SimulatorDevice("main", [new SimulatorPoint("setpoint", CommunicationValue.FromInt64(1), true),
    new SimulatorPoint("flag", CommunicationValue.FromBoolean(false), signal: SimulatorSignal.Toggle)],
    [new SimulatorFault(SimulatorOperation.Write, 2, disconnectAfterWrite: CommunicationFailureKind.TransientTransport)], allowWrites: true);
var auxiliary = new SimulatorDevice("auxiliary", [new SimulatorPoint("P", CommunicationValue.FromInt64(2))],
    [new SimulatorFault(SimulatorOperation.Open, 1, failureBefore: CommunicationFailureKind.LicenseDenied)]);
var catalog = new SimulatorCatalog([device, auxiliary]);
var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
builder.Logging.ClearProviders();
builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
builder.Services.AddSingleton(catalog);
builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
builder.Services.AddDfuiCommunication(o =>
{
    o.EnableQueries = true;
    o.AddQuery(new("main", ["point-count"]));
    o.EnableConnections = true; o.EnablePolling = true; o.EnableWrites = true;
    o.Reconnect = new(true, initialDelay: TimeSpan.FromMilliseconds(100), jitterFraction: 0);
    o.AddDevice(Definition("main")); o.AddPolling(new("main", device.ReadPlan, new(TimeSpan.FromMilliseconds(20))));
});
builder.Services.AddDfuiCommunication(o =>
{
    o.AddDevice(Definition("auxiliary")); o.AddDevicePolicy(new("auxiliary", CommunicationDeviceRequirement.Optional));
});
var host = builder.Build();
long generation = 0;
Dictionary<string, long> releasedCounts = [];
CommunicationSupervisor? runtime = null;
Exception? consumerFailure = null;
try
{
    Check(catalog.GetSnapshot("main").OpenCalls == 0, "Registration or Build opened a device.");
    await host.StartAsync();
    runtime = host.Services.GetRequiredService<CommunicationSupervisor>(); await runtime.Ready.WaitAsync(deadline);
    await Until(() => runtime.GetSnapshot().Devices.Single(d => d.DeviceId == "auxiliary").State == CommunicationManagedSessionState.Faulted);
    Check(runtime.GetSnapshot().State == CommunicationSupervisorState.Degraded, "Optional failure was hidden or globally fatal.");
    Check(runtime.GetSnapshot().Failures.Count == 0, "Optional safe failure incorrectly became global.");
    var firstSession = Current(); var oldSubscription = runtime.TrySubscribe(firstSession).Subscription ?? throw new InvalidOperationException("Subscription unavailable.");
    await ValueFrom(oldSubscription, 1);
    var count = await runtime.QueryAsync(firstSession, "point-count").WaitAsync(deadline);
    Check(count.Status == CommunicationQueryStatus.Completed && count.Payload.SequenceEqual(new byte[] { 2, 0, 0, 0 }),
        "Package query did not return both configured points.");
    Check((await runtime.QueryAsync(firstSession, "other").WaitAsync(deadline)).Status == CommunicationQueryStatus.NotAllowed,
        "Query key absent from the allowlist was accepted.");
    var acknowledged = runtime.TryEnqueue(Write(firstSession, 42));
    Check(acknowledged.Admission == CommunicationCommandAdmission.Accepted, "Healthy required device rejected a write.");
    Check((await acknowledged.Ticket.Completion.WaitAsync(deadline)).Progress["setpoint"].Stage == CommunicationWriteStage.Acknowledged, "Missing ACK evidence.");
    await ValueFrom(oldSubscription, 42); // Actual simulated read after ACK; not DFUI Applied.
    var unknownRequest = Write(firstSession, 99); var unknown = runtime.TryEnqueue(unknownRequest);
    Check((await unknown.Ticket.Completion.WaitAsync(deadline)).Progress["setpoint"].Stage == CommunicationWriteStage.Indeterminate, "Disconnect incorrectly claimed known write outcome.");
    await Until(() => Current().Generation == 2 && runtime.GetSnapshot().Devices.Single(d => d.DeviceId == "main").State == CommunicationManagedSessionState.Online);
    generation = Current().Generation;
    Check((await runtime.QueryAsync(firstSession, "point-count").WaitAsync(deadline)).Status == CommunicationQueryStatus.WrongSession,
        "A query targeted a stale connection.");
    var freshCount = await runtime.QueryAsync(Current(), "point-count").WaitAsync(deadline);
    Check(freshCount.Status == CommunicationQueryStatus.Completed && freshCount.Payload.SequenceEqual(count.Payload),
        "A new connection could not execute its own query.");
    Check(Current().ConnectionId != firstSession.ConnectionId, "Reconnect reused connection identity.");
    Check(catalog.GetSnapshot("main").WriteCalls == 2, "A command was replayed.");
    Check(runtime.TryEnqueue(unknownRequest).Admission == CommunicationCommandAdmission.WrongSession, "Old session accepted.");
    var retargeted = new CommunicationWriteRequest(Current(), unknownRequest.OperationId, unknownRequest.Actor, null, unknownRequest.Changes);
    Check(runtime.TryEnqueue(retargeted).Admission == CommunicationCommandAdmission.DuplicateOperation, "Retargeted operation ID replay accepted.");
    while (!(await oldSubscription.ReadAsync().WaitAsync(deadline)).Completed) { }
    await oldSubscription.DisposeAsync();
    await using var fresh = runtime.TrySubscribe(Current()).Subscription ?? throw new InvalidOperationException("Fresh subscription unavailable.");
    await ValueFrom(fresh, 99);
    var final = runtime.TryEnqueue(Write(Current(), 111));
    Check((await final.Ticket.Completion.WaitAsync(deadline)).Progress["setpoint"].Stage == CommunicationWriteStage.Acknowledged, "New generation write failed.");
    await ValueFrom(fresh, 111);
    await host.StopAsync().WaitAsync(deadline);
    Check(runtime.ResourcesReleased.IsCompletedSuccessfully, "Host did not prove resource release.");
    Check(host.Services.GetRequiredService<CommunicationIoBudget>().GetSnapshot().Active == 0, "IO permit leaked.");
    Check(host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding == 0, "Command capacity leaked.");
    Check(host.Services.GetRequiredService<CommunicationResourceLeases>().Count == 0, "Device lease leaked.");
    var samples = host.Services.GetRequiredService<CommunicationSampleHub>().GetSnapshot();
    Check(samples.Streams == 0 && samples.Subscriptions == 0 && samples.ReservedBufferBytes == 0, "Sample resources leaked.");
    Check(catalog.Devices.Keys.All(id => catalog.GetSnapshot(id).ActiveSession is null), "Simulator claim leaked.");
    releasedCounts = new()
    {
        ["IoActive"] = host.Services.GetRequiredService<CommunicationIoBudget>().GetSnapshot().Active,
        ["OutstandingCommands"] = host.Services.GetRequiredService<CommunicationCommandCapacity>().GetSnapshot().Outstanding,
        ["Leases"] = host.Services.GetRequiredService<CommunicationResourceLeases>().Count,
        ["Streams"] = samples.Streams, ["Subscriptions"] = samples.Subscriptions, ["ReservedBufferBytes"] = samples.ReservedBufferBytes
    };

    CommunicationSessionId Current() => runtime.GetSnapshot().Devices.Single(d => d.DeviceId == "main").Session;
}
catch (Exception ex)
{
    consumerFailure = ex;
    Console.Error.WriteLine("PACKAGE_CONSUMER_PRIMARY_FAILURE " + ex);
    if (runtime is not null)
    {
        try { Console.Error.WriteLine("PACKAGE_CONSUMER_SUPERVISOR_SNAPSHOT " + JsonSerializer.Serialize(runtime.GetSnapshot())); }
        catch (Exception diagnosticFailure) { Console.Error.WriteLine("PACKAGE_CONSUMER_SNAPSHOT_FAILURE " + diagnosticFailure); }
    }
    throw;
}
finally
{
    try { await ((IAsyncDisposable)host).DisposeAsync().AsTask().WaitAsync(deadline); }
    catch (Exception ex)
    {
        Console.Error.WriteLine("PACKAGE_CONSUMER_DISPOSAL_FAILURE " + ex);
        if (consumerFailure is null) throw;
    }
}

// Default registration is separately cold; enabling packages must not enable connections.
var coldCatalog = new SimulatorCatalog([device]);
var coldBuilder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true }); coldBuilder.Logging.ClearProviders();
coldBuilder.Services.AddSingleton(coldCatalog);
coldBuilder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory");
coldBuilder.Services.AddDfuiCommunication(o => o.AddDevice(Definition("main")));
var coldHost = coldBuilder.Build();
try
{
    await coldHost.StartAsync(); var cold = coldHost.Services.GetRequiredService<CommunicationSupervisor>(); await cold.Ready.WaitAsync(deadline);
    Check(cold.GetSnapshot().State == CommunicationSupervisorState.Disabled && coldCatalog.GetSnapshot("main").OpenCalls == 0, "Default activation was not cold.");
    await coldHost.StopAsync().WaitAsync(deadline);
}
finally { await ((IAsyncDisposable)coldHost).DisposeAsync().AsTask().WaitAsync(deadline); }

var assemblies = new[] { typeof(CommunicationValue).Assembly, typeof(CommunicationSupervisor).Assembly,
    typeof(SimulatorCatalog).Assembly, typeof(ControlledSessionLifetime).Assembly }.Select(a => new
{
    Name = a.GetName().Name!, File = Path.GetFileName(a.Location), Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(a.Location))).ToLowerInvariant(),
    LoadedFromApplicationDirectory = string.Equals(Path.GetDirectoryName(a.Location), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal),
    ModuleVersionId = a.ManifestModule.ModuleVersionId.ToString(), InformationalVersion = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
}).ToArray();
var report = new { Result = "PASS", Mode = "software_simulation_only", ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
    OsArchitecture = RuntimeInformation.OSArchitecture.ToString(), Generation = generation, Writes = catalog.GetSnapshot("main").WriteCalls,
    ResourcesReleased = true, ReleasedCounts = releasedCounts, ColdRegistration = true, OptionalFailureIsolated = true, OldOperationNotReplayed = true, QueryGenerationChecked = true, Assemblies = assemblies };
await File.WriteAllTextAsync(args[1], JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS_COMMUNICATION_PACKAGE_CONSUMER " + JsonSerializer.Serialize(report));

static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
static CommunicationWriteRequest Write(CommunicationSessionId session, long value) => new(session, Guid.NewGuid(), "package-smoke-simulation", null,
    [KeyValuePair.Create("setpoint", CommunicationValue.FromInt64(value))]);
static async Task Until(Func<bool> condition)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    while (!condition()) await Task.Delay(10, timeout.Token);
}
static async Task ValueFrom(CommunicationSampleSubscription subscription, long expected)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
    while (true)
    {
        var result = await subscription.ReadAsync(cancellationToken: timeout.Token);
        Check(!result.Completed, "Reading unexpectedly ended.");
        if (result.Samples.Any(s => s.PointId == "setpoint" && s.Quality == CommunicationQuality.Good && Equals(s.Value?.ToObject(), expected))) return;
    }
}
