// ============================================================================
// 文件名称 / File Name   : DemoSimulatorParameterTests.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridgeTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 验证模拟点数查询的会话边界、只读约束与编码。
//                          Verify session identity, read-only access and the simulator query format.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 验证模拟点数查询的会话边界、只读约束与编码。
//                          Verify session identity, read-only access and the simulator query format.
// 关键约束 / Constraints : 只使用进程内模拟器，写入请求必须在适配器内被拒绝。
//                          Use only the in-process simulator. The adapter must reject all writes locally.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Demo.Communication;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridgeTests;

/// <summary>
/// 连接真实模拟宿主，通过查询通道读取已配置点数。
/// <para>Use the running in-process Host to read the configured point count over the query channel.</para>
/// </summary>
[TestClass]
public sealed class DemoSimulatorParameterTests
{
    private const string Device = DemoCommunicationConnectionService.DeviceId;
    private const string Key = DemoSimulatorParameters.PointCountKey;
    private const string Reason = "Read-only simulator configuration.";

    private static async Task<CommunicationSessionId> OnlineAsync(DemoCommunicationConnectionService service,
        CancellationToken token)
    {
        while (true)
        {
            if (service.Snapshot.OnlineSession is { } session) return session;
            Assert.AreNotEqual("Faulted", service.Snapshot.SupervisorState);
            await Task.Delay(15, token);
        }
    }

    /// <summary>
    /// 拒绝跨设备和已失效会话的点数查询，重连后仅新会话能读到参数。
    /// <para>Reject another device and a superseded session. Only the current connection may read the count.</para>
    /// </summary>
    /// <returns>等待查询和重连检查结束。 / Completes after querying both connection generations.</returns>
    [TestMethod]
    public async Task ReadUsesTheActiveSessionAndCannotCrossReconnect()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var token = deadline.Token;
        await using var service = new DemoCommunicationConnectionService(NullLogger<DemoCommunicationConnectionService>.Instance);
        await service.ConnectAsync(token);
        var original = await OnlineAsync(service, token);
        IDfuiParameterAdapter reader = new DemoSimulatorParameters(service, original, "Point count", Reason);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => reader.ReadAsync("unknown", token));
        var snapshot = await reader.ReadAsync(Device, token);
        Assert.AreEqual(Device, snapshot.DeviceId);
        Assert.AreEqual(0L, snapshot.Revision);
        Assert.AreEqual(2m, snapshot.Values[Key].NumericValue);
        var definition = snapshot.Definitions.Single();
        Assert.IsTrue(definition.IsReadOnly);
        Assert.AreEqual(Reason, definition.ReadOnlyReason);
        await service.ReconnectAsync(token);
        var current = await OnlineAsync(service, token);
        Assert.AreNotEqual(original, current);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => reader.ReadAsync(Device, token));
        var replacement = new DemoSimulatorParameters(service, current, "Point count", Reason);
        Assert.AreEqual(2m, (await replacement.ReadAsync(Device, token)).Values[Key].NumericValue);
        await service.DisconnectAsync(token);
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => replacement.ReadAsync(Device, token));
    }

    /// <summary>
    /// 直接调用写方法也不能创建宿主。取消查询不得当作有效的零点数。
    /// <para>A direct write must not start a Host. Cancellation cannot produce a zero count.</para>
    /// </summary>
    /// <returns>等待读写拒绝与取消检查完成。 / Completes after verifying denial and cancellation.</returns>
    [TestMethod]
    public async Task DirectWriteAndCancelledReadCannotStartTheHost()
    {
        await using var service = new DemoCommunicationConnectionService(NullLogger<DemoCommunicationConnectionService>.Instance);
        var session = new CommunicationSessionId(Device, 9, Guid.NewGuid());
        var adapter = new DemoSimulatorParameters(service, session, "Point count", Reason);
        var request = new DfuiParameterWriteRequest(Device, 0, Guid.NewGuid(), "test",
            new Dictionary<string, DfuiParameterValue> { [Key] = DfuiParameterValue.Number(3) });
        var result = await adapter.WriteAsync(request, CancellationToken.None);
        Assert.AreEqual(DfuiParameterWriteStatus.Rejected, result.Status);
        Assert.AreEqual(Reason, result.Message);
        Assert.IsNull(result.Snapshot);
        await Assert.ThrowsAsync<OperationCanceledException>(() => adapter.ReadAsync(Device, new CancellationToken(true)));
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => adapter.ReadAsync(Device, CancellationToken.None));
        Assert.AreEqual(0, service.Snapshot.Generation);
        Assert.IsFalse(service.Snapshot.HostActive);
    }

    /// <summary>
    /// 只接受恰好四字节、按小端解析且与本机配置相符的正整数。
    /// <para>Accept exactly four little-endian bytes matching the configured positive count.</para>
    /// </summary>
    [TestMethod]
    public void RejectsTruncatedExtendedWrongOrderAndUnconfiguredCounts()
    {
        Assert.AreEqual(258, DemoCommunicationConnectionService.ValidatePointCount([2, 1, 0, 0], 258));
        foreach (byte[] payload in new byte[][] { [], [2], [2, 0, 0], [2, 0, 0, 0, 0], [0, 0, 0, 2],
                     [0, 0, 0, 0], [3, 0, 0, 0], [255, 255, 255, 255] })
            Assert.ThrowsExactly<InvalidDataException>(() => DemoCommunicationConnectionService.ValidatePointCount(payload, 2));
        Assert.ThrowsExactly<InvalidDataException>(() => DemoCommunicationConnectionService.ValidatePointCount([0, 0, 0, 0], 0));
    }
}
