// ============================================================================
// 文件名称 / File Name   : ParameterHostTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-28
// 修改记录 / History     : 2026-12-28 Codex 初始创建 / Initial creation
// 功能说明 / Description : 使用真实宿主队列和内存模拟设备核对参数提交、版本冲突及重放。
//                          Check parameter submission, revision conflicts and replay through a hosted simulator.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-28
// 核心职责 / Core Duty   : 在授权审计期间插入另一条模拟命令，核对设备端版本检查。
//                          Insert a competing simulated write at the intent audit to exercise device revision checks.
// 关键约束 / Constraints : 单一测试进程按序等待命令完成。内存检查不用于现场回读。
//                          Await every command in one test process. State inspection is for simulation only.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 每个测试单独托管一个允许版本比较的内存点位，无外部传输。
/// <para>Host one simulated point with revision checking and no external transport per test.</para>
/// </summary>
[TestClass]
public sealed class ParameterHostTests : IDfuiCommunicationParameterReadbackSource,
    IDfuiCommunicationParameterWriteAuthorization, IDfuiCommunicationParameterAuditSink
{
    private const string Device = "test-device";
    private const string Point = "speed.raw";
    private readonly SimulatorCatalog _catalog = new([new SimulatorDevice(Device,
        [new SimulatorPoint(Point, CommunicationValue.FromInt64(10), true)], allowWrites: true, supportsCompareAndSwap: true)]);
    private readonly List<DfuiCommunicationParameterAuditRecord> _records = [];
    private Func<Task>? _competingWrite;

    /// <summary>
    /// 在参数初读后改变版本时拒绝覆盖，正常写入后拒绝使用同一编号再次写入。
    /// <para>Prevent stale overwrites after the first read and reject replay after a confirmed write.</para>
    /// </summary>
    /// <param name="compete">在意图审计后完成另一条写入。 / Complete another write after recording intent.</param>
    /// <returns>等待宿主排空并释放模拟会话。 / Wait for the Host to drain and release its simulated session.</returns>
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SupervisorEnforcesRevisionAndOperationIdentity(bool compete)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddSingleton(_catalog);
        builder.Services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(
            SimulatorSessionFactory.CapabilityId, "PointClient", "SimulatedMemory",
            CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        builder.Services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = options.EnableWrites = true;
            options.AddDevice(new(Device, "Simulator", SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulation", Device)));
        });
        using var host = builder.Build();
        var supervisor = host.Services.GetRequiredService<CommunicationSupervisor>();
        await host.StartAsync(token);
        try
        {
            await supervisor.Ready.WaitAsync(token);
            var session = supervisor.GetSnapshot().Devices.Single().Session;
            var gateway = new DfuiCommunicationSupervisorCommandGateway(supervisor);
            using var adapter = new DfuiCommunicationParameterAdapter(gateway, this, this, this);
            var baseline = await adapter.ReadAsync(Device, token);
            Assert.AreEqual(0L, baseline.Revision);
            if (compete)
            {
                _competingWrite = async () =>
                {
                    var other = new CommunicationWriteRequest(session, Guid.NewGuid(), "other", baseline.Revision,
                        [KeyValuePair.Create(Point, CommunicationValue.FromInt64(30))]);
                    var reply = await gateway.SubmitAsync(other, token).WaitAsync(token);
                    Assert.AreEqual(CommunicationWriteStage.Acknowledged, reply.Progress[Point].Stage);
                };
            }
            var id = Guid.NewGuid();
            DfuiParameterWriteRequest Request(long revision, decimal value) => new(Device, revision, id, "operator",
                new Dictionary<string, DfuiParameterValue> { ["speed"] = DfuiParameterValue.Number(value) });
            var result = await adapter.WriteAsync(Request(baseline.Revision, 20), token).WaitAsync(token);
            Assert.AreEqual(compete ? DfuiParameterWriteStatus.Conflict : DfuiParameterWriteStatus.Applied, result.Status);
            Assert.AreEqual(2, _records.Count);
            Assert.IsTrue(_records.All(r => r.OperationId == id && r.ExpectedRevision == 0 && r.Actor == "operator"));
            Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Authorized, _records[0].Outcome);
            Assert.AreEqual(compete ? DfuiCommunicationParameterAuditOutcome.Conflict :
                DfuiCommunicationParameterAuditOutcome.Applied, _records[1].Outcome);

            var current = await adapter.ReadAsync(Device, token);
            Assert.AreEqual(1L, current.Revision);
            Assert.AreEqual(compete ? 30m : 20m, current.Values["speed"].NumericValue);
            var replay = await adapter.WriteAsync(Request(current.Revision, 40), token).WaitAsync(token);
            Assert.AreEqual(DfuiParameterWriteStatus.Rejected, replay.Status);
            Assert.AreEqual(DfuiCommunicationParameterAuditOutcome.Rejected, _records.Last().Outcome);
            Assert.AreEqual(1L, _catalog.GetSnapshot(Device).AppliedWrites);
            Assert.AreEqual(compete ? 30L : 20L, _catalog.GetStoredValue(Device, Point).ToObject());
        }
        finally
        {
            await host.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10));
        }
        Assert.IsTrue(supervisor.ResourcesReleased.IsCompletedSuccessfully);
        Assert.IsNull(_catalog.GetSnapshot(Device).ActiveSession);
    }

    /// <inheritdoc />
    Task<bool> IDfuiCommunicationParameterWriteAuthorization.IsAuthorizedAsync(
        DfuiParameterWriteRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(!cancellationToken.IsCancellationRequested && request.DeviceId == Device && request.Actor == "operator");

    /// <inheritdoc />
    async Task IDfuiCommunicationParameterAuditSink.RecordAsync(DfuiCommunicationParameterAuditRecord record,
        CancellationToken cancellationToken)
    {
        _records.Add(record);
        if (_records.Count == 1 && _competingWrite is not null) await _competingWrite();
    }

    /// <inheritdoc />
    Task<DfuiCommunicationParameterReadback> IDfuiCommunicationParameterReadbackSource.ReadFencedAsync(
        string deviceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // [AI-Note] 本例轮询关闭，每个写入已等待终态。只检查该模拟会话的存储值。
        // [AI-Note] Polling is disabled and each write has settled. Inspect only this simulator session.
        var state = _catalog.GetSnapshot(deviceId);
        var session = state.ActiveSession ?? throw new InvalidOperationException("Simulation is not connected.");
        var value = _catalog.GetStoredValue(deviceId, Point);
        Assert.AreEqual(state, _catalog.GetSnapshot(deviceId));
        var definition = new DfuiParameterDefinition("speed", "Speed", DfuiParameterKind.Integer, "rpm", 0, 100, 1);
        return Task.FromResult(new DfuiCommunicationParameterReadback(session, state.Revision,
            [new(definition, Point, CommunicationValueKind.Int64)],
            [new(session, Point, state.Revision, CommunicationQuality.Good, value, DateTimeOffset.UtcNow)]));
    }
}
