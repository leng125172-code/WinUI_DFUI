// ============================================================================
// 文件名称 / File Name   : DemoCommunicationState.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoCommunicationConnectionService.cs 拆分 / Extracted from DemoCommunicationConnectionService.cs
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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Communication.DfuiBridge;
using WinUI.DFUI.Communication.Simulator;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo.Communication;

internal sealed class DemoCommunicationState
{
    private DemoCommunicationSnapshot _current = new(0, false, false, "Disabled", "Not created", null, null,
        0, 0, 0, "CommunicationStatusIdle", DateTimeOffset.UtcNow);

    internal DemoCommunicationSnapshot Current => Volatile.Read(ref _current);

    internal void BeginTransition(int generation, string status) => Set(Current with
    {
        Generation = generation,
        Transitioning = true,
        Status = status,
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetObservation(int generation, CommunicationSupervisorSnapshot supervisor,
        DfuiCommunicationObservabilitySnapshot observation, double? temperature, ulong? cycles,
        int trendPoints, int activeAlarms)
    {
        var device = supervisor.Devices.SingleOrDefault(item => item.DeviceId == DemoCommunicationConnectionService.DeviceId);
        Set(new(generation, true, false, supervisor.State.ToString(), device?.State.ToString() ?? "Unavailable",
            temperature, cycles, observation.SamplesObserved, trendPoints, activeAlarms,
            "CommunicationStatusReading", DateTimeOffset.UtcNow));
    }

    internal void SetDisconnected(int generation, string status) => Set(Current with
    {
        Generation = generation,
        Connected = false,
        Transitioning = false,
        SupervisorState = "Stopped",
        DeviceState = "Stopped",
        Status = status,
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetStartFailed(int generation) => Set(Current with
    {
        Generation = generation,
        Connected = false,
        Transitioning = false,
        SupervisorState = "Faulted",
        DeviceState = "Faulted",
        Status = "CommunicationStatusStartFailed",
        UpdatedAt = DateTimeOffset.UtcNow
    });

    internal void SetRuntimeFailed(int generation) => Set(Current with
    {
        Generation = generation,
        Connected = true,
        Transitioning = false,
        SupervisorState = "Faulted",
        DeviceState = "Faulted",
        Status = "CommunicationStatusReadFailed",
        UpdatedAt = DateTimeOffset.UtcNow
    });

    private void Set(DemoCommunicationSnapshot value) => Volatile.Write(ref _current, value);
}
