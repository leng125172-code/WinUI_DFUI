// ============================================================================
// 文件名称 / File Name   : DemoCommunicationState.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoCommunicationConnectionService.cs 拆分 / Extracted from DemoCommunicationConnectionService.cs
//                          2026-12-29 Codex 拒绝迟到的采集结果并清除失效读数 / Reject late observations and clear invalid readings
//                          2026-12-29 Codex 按当前会话保存可导出的计数 / Capture exportable counters for the active session
//                          2026-12-29 Codex 停机前阻止告警回调，保留未解除条件的计数 / Fence alarm updates before stopping and retain pending alarm counts
//                          2027-01-02 Codex 使用当前连接的读数有效期 / Use the active connection's age limit
// 功能说明 / Description : 为 DemoCommunicationConnectionService 提供 BeginTransition, SetObservation, Set 操作，调用范围由 DemoCommunicationState 限定。
//                          Provides BeginTransition, SetObservation, Set operations for DemoCommunicationConnectionService through DemoCommunicationState.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoCommunicationConnectionService。
//                          Map view data and interaction results to DemoCommunicationConnectionService.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

/// <summary>
/// 按宿主代数接收采集结果。界面只读取完整快照，不持有订阅或通信锁。
/// <para>Accept data for the current Host generation. The UI only reads complete snapshots.</para>
/// </summary>
internal sealed class DemoCommunicationState
{
    private readonly object _gate = new();
    private bool _accepting;
    private DemoCommunicationSnapshot _current = new(0, false, false, "Disabled", "Not created",
        null, null, null, 0, null, 0, "CommunicationStatusIdle", DateTimeOffset.UtcNow);

    internal DemoCommunicationSnapshot Current => Volatile.Read(ref _current);

    internal void BeginTransition(int generation, string status, int? remainingAlarms = null)
    {
        lock (_gate)
        {
            // [AI-Note] 每次启动使用新代数。停止时先封住旧回调，防止它们重新点亮连接标志。
            // [AI-Note] Each start advances the generation. Fence callbacks before stopping the old Host.
            _accepting = generation > Current.Generation;
            Set(new(generation, !_accepting && Current.HostActive, true,
                _accepting ? "Starting" : "Stopping", _accepting ? "Not created" : "Draining",
                null, null, null, 0, null, _accepting ? 0 : remainingAlarms ?? Current.ActiveAlarms,
                status, DateTimeOffset.UtcNow));
        }
    }

    internal void SetObservation(int generation, CommunicationSupervisorSnapshot supervisor,
        DfuiCommunicationObservabilitySnapshot observation, CommunicationSample? temperature,
        CommunicationSample? cycles, DfuiTrendSnapshot? trend, int activeAlarms, DateTimeOffset now,
        CommunicationSessionId? deliverySession = null, DemoSubscriptionDiagnostics? delivery = null,
        TimeSpan? freshness = null)
    {
        lock (_gate)
        {
            if (!_accepting || generation != Current.Generation) return;
            var device = supervisor.Devices.SingleOrDefault(item => item.DeviceId == DemoCommunicationConnectionService.DeviceId);
            var session = supervisor.State == CommunicationSupervisorState.Running &&
                device?.State == CommunicationManagedSessionState.Online ? device.Session : null;
            var ageLimit = freshness ?? DemoCommunicationConnectionService.ReadTimeout;
            var usableTemperature = CurrentReading(temperature, session, DemoCommunicationConnectionService.TemperaturePoint,
                CommunicationValueKind.Float64, now, ageLimit);
            var usableCycles = CurrentReading(cycles, session, DemoCommunicationConnectionService.CyclePoint,
                CommunicationValueKind.UInt64, now, ageLimit);
            string status = session is null ? "CommunicationStatusOffline" :
                usableTemperature is null || usableCycles is null ? "CommunicationStatusIncomplete" :
                "CommunicationStatusReading";
            Set(new(generation, true, false, supervisor.State.ToString(), device?.State.ToString() ?? "Unavailable",
                session, usableTemperature, usableCycles, observation.SamplesObserved,
                session is not null && temperature?.Session == session ? trend : null, activeAlarms, status, now)
            {
                Diagnostics = device is null ? null : DemoCommunicationDiagnostics.From(device, observation,
                    session is not null && deliverySession == session ? delivery : null)
            });
        }
    }

    // [AI-Note] 使用与轮询超时相同的有效期。坏质量、旧会话或未来的接收时间均不得显示为当前值。
    // [AI-Note] Use the polling timeout as the freshness limit. Reject bad, prior-session and future readings.
    private static CommunicationSample? CurrentReading(CommunicationSample? sample, CommunicationSessionId? session,
        string point, CommunicationValueKind kind, DateTimeOffset now, TimeSpan ageLimit) =>
        sample is not null && sample.Session == session && sample.PointId == point &&
        sample.Value?.Kind == kind && sample.IsFreshAt(now, ageLimit)
            ? sample : null;

    internal void SetDisconnected(int generation, string status) => End(generation, false, "Stopped", status);

    internal void SetStartFailed(int generation) => End(generation, false, "Faulted", "CommunicationStatusStartFailed");

    internal void SetRuntimeFailed(int generation) => End(generation, true, "Faulted", "CommunicationStatusReadFailed");

    internal void SetStopFailed(int generation, int? remainingAlarms = null) =>
        End(generation, true, "Faulted", "CommunicationStatusStopFailed", duringDrain: true, remainingAlarms: remainingAlarms);

    private void End(int generation, bool hostActive, string state, string status, bool duringDrain = false, int? remainingAlarms = null)
    {
        lock (_gate)
        {
            if (generation != Current.Generation || (hostActive && !_accepting && !duringDrain)) return;
            _accepting = false;
            Set(new(generation, hostActive, false, state, state, null, null, null,
                Current.SamplesObserved, null, hostActive ? remainingAlarms ?? Current.ActiveAlarms : 0,
                status, DateTimeOffset.UtcNow));
        }
    }

    private void Set(DemoCommunicationSnapshot value) => Volatile.Write(ref _current, value);
}
