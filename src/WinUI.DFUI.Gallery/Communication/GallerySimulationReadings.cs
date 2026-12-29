// ============================================================================
// 文件名称 / File Name   : GallerySimulationReadings.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-29
// 修改记录 / History     : 2026-12-29 Codex 首次创建 / Initial creation
// 功能说明 / Description : 按模拟设备的连接代次区分断线请求、重试和恢复采集。
//                          Distinguish disconnect requests, retries and resumed sampling by session.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-29
// 核心职责 / Core Duty   : 对照监督状态、模拟器会话和最新温度样本生成页面状态。
//                          Compare the supervisor, simulator and latest temperature sample for the page.
// 关键约束 / Constraints : 每个宿主只保留一个点的最新样本。历史趋势和累计读取次数不能证明已重连。
//                          Keep one latest sample per Host. History and aggregate read counts cannot prove recovery.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;

namespace WinUI.DFUI.Gallery.Communication;

internal sealed class GallerySimulationReadings
{
    private readonly object _gate = new();
    private CommunicationSample? _temperature;
    private CommunicationSessionId? _observed;
    private bool _online;
    private bool _failed;
    private long _requestedGeneration;

    internal void RecordSupervisor(CommunicationSupervisorSnapshot snapshot)
    {
        var device = snapshot.Devices.SingleOrDefault(item => item.DeviceId == GalleryCommunicationSimulation.DeviceId);
        lock (_gate)
        {
            if (device is null) { _online = false; return; }
            if (_observed is not null && IsObsolete(device.Session, _observed)) return;
            _observed = device.Session;
            _online = snapshot.State == CommunicationSupervisorState.Running &&
                device.State == CommunicationManagedSessionState.Online;
        }
    }

    internal void RecordSample(CommunicationSample sample)
    {
        if (sample.Session.DeviceId != GalleryCommunicationSimulation.DeviceId ||
            sample.PointId != GalleryCommunicationSimulation.TemperaturePoint) return;
        lock (_gate)
        {
            // [AI-Note] 序号按连接重新计数。同一代的其他连接和晚到的旧样本均不能替换当前读数。
            // [AI-Note] Sequences restart on reconnect. Reject ambiguous sessions and late samples.
            if (_observed is not null && IsObsolete(sample.Session, _observed)) return;
            if (_temperature is { } previous && (IsObsolete(sample.Session, previous.Session) ||
                sample.Session == previous.Session &&
                (sample.Sequence <= previous.Sequence || sample.ReceivedAt <= previous.ReceivedAt))) return;
            _temperature = sample;
        }
    }

    internal void RecordFailure()
    {
        lock (_gate) _failed = true;
    }

    private static bool IsObsolete(CommunicationSessionId candidate, CommunicationSessionId current) =>
        candidate.Generation < current.Generation || candidate.Generation == current.Generation && candidate != current;

    internal (string Message, double? Temperature, bool DisconnectRequested) Read(
        CommunicationSupervisorSnapshot supervisor, SimulatorDeviceSnapshot simulator,
        DfuiCommunicationObservabilitySnapshot bridge, DateTimeOffset? trendTime, double? trendValue,
        DateTimeOffset now, bool requestDisconnect = false)
    {
        var device = supervisor.Devices.SingleOrDefault(item => item.DeviceId == GalleryCommunicationSimulation.DeviceId);
        lock (_gate)
        {
            if (_failed || supervisor.State == CommunicationSupervisorState.Faulted || supervisor.Failures.Count != 0 ||
                device?.State == CommunicationManagedSessionState.Faulted)
                return ("CommunicationRecoveryFailed", null, false);
            if (device is null || supervisor.State is CommunicationSupervisorState.Disabled or
                CommunicationSupervisorState.Stopped or CommunicationSupervisorState.Stopping ||
                device.State == CommunicationManagedSessionState.Stopped)
                return ("CommunicationSimulationOffline", null, false);

            var session = device.Session;
            if (device.State == CommunicationManagedSessionState.Backoff ||
                device.State == CommunicationManagedSessionState.Starting && device.RetriesUsed > 0 ||
                supervisor.State == CommunicationSupervisorState.Reconnecting)
                return ("CommunicationSimulationRetrying", null, false);
            if (session.Generation <= _requestedGeneration)
                return ("CommunicationDisconnectRequested", null, false);
            if (supervisor.State != CommunicationSupervisorState.Running ||
                device.State != CommunicationManagedSessionState.Online ||
                device.Owner is not { State: CommunicationSessionState.Online, StopRequested: false } owner ||
                owner.Session != session || simulator.ActiveSession != session || simulator.DeviceId != device.DeviceId)
                return ("CommunicationSimulationOffline", null, false);

            // [AI-Note] 趋势点没有会话标识。只接受同一时间、同一数值的当前会话样本，不能跳过缺口。
            // [AI-Note] Trend points carry no session ID. Match the current sample exactly and never skip a gap.
            if (!_online || session != _observed || bridge.SupervisorState != CommunicationSupervisorState.Running ||
                bridge.OnlineDevices != 1 || bridge.OfflineDevices != 0 || bridge.TimedOutDevices != 0 ||
                device.Polling is not { Started: true, Stopping: false, PublishedBatches: > 0 } ||
                _temperature is not { Quality: CommunicationQuality.Good, Value.Kind: CommunicationValueKind.Float64 } sample ||
                sample.Session != session || sample.ReceivedAt > now || now - sample.ReceivedAt > GalleryCommunicationSimulation.ReadTimeout ||
                trendTime != sample.ReceivedAt || trendValue is not double value || !double.IsFinite(value) ||
                value != (double)sample.Value.ToObject())
                return ("CommunicationWaitingForReading", null, false);

            if (requestDisconnect)
            {
                _requestedGeneration = session.Generation;
                return ("CommunicationDisconnectRequested", null, true);
            }
            return (device.RetriesUsed > 0 && session.Generation > 1
                ? "CommunicationSimulationRecovered" : "CommunicationSimulationReady", value, false);
        }
    }
}
