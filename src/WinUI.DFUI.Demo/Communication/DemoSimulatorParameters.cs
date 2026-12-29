// ============================================================================
// 文件名称 / File Name   : DemoSimulatorParameters.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 初始创建 / Initial creation
// 功能说明 / Description : 在参数编辑器中读取本机模拟设备的配置点数。
//                          Read the local simulator point count through the parameter editor.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 在参数编辑器中读取本机模拟设备的配置点数。
//                          Read the local simulator point count through the parameter editor.
// 关键约束 / Constraints : 只读，一次绑定仅用于同一连接，不提供写入或设备条件更新。
//                          Read only. Bind to one connection. Never expose writes or device compare-and-swap.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 仅允许查询本会话内固定不变的配置。断开后由页面丢弃此适配器。
/// <para>Expose immutable configuration for one connection. The page drops this adapter on disconnect.</para>
/// </summary>
internal sealed class DemoSimulatorParameters(
    DemoCommunicationConnectionService connection, CommunicationSessionId session, string label, string readOnlyReason)
    : IDfuiParameterAdapter
{
    internal const string PointCountKey = "configured-point-count";

    /// <inheritdoc />
    /// <remarks>
    /// 本机模拟配置在单次连接内固定，版本号零只适用于这个只读快照。
    /// <para>Revision zero describes only this immutable, session-local simulator snapshot.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">设备身份或点数不符。 / Device identity or point count mismatch.</exception>
    /// <exception cref="InvalidOperationException">会话已更换或查询未完成。 / The session changed or the query did not complete.</exception>
    /// <exception cref="OperationCanceledException">查询被取消。 / The caller cancelled the query.</exception>
    public async Task<DfuiParameterSnapshot> ReadAsync(string deviceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!string.Equals(deviceId, session.DeviceId, StringComparison.Ordinal))
            throw new InvalidDataException("The selected simulator device has changed.");
        int count = await connection.ReadPointCountAsync(session, cancellationToken).ConfigureAwait(false);
        var definition = new DfuiParameterDefinition(PointCountKey, label, DfuiParameterKind.Integer,
            minimum: count, maximum: count, step: 1, isReadOnly: true, readOnlyReason: readOnlyReason);
        return new DfuiParameterSnapshot(deviceId, 0, [definition],
            new Dictionary<string, DfuiParameterValue> { [PointCountKey] = DfuiParameterValue.Number(count) });
    }

    /// <inheritdoc />
    /// <remarks>
    /// 即使调用方跳过界面权限检查也不创建写命令。
    /// <para>Reject a direct caller even when the editor's access check was skipped.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">调用前已经取消。 / The call was already cancelled.</exception>
    public Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new DfuiParameterWriteResult(DfuiParameterWriteStatus.Rejected, message: readOnlyReason));
    }
}
