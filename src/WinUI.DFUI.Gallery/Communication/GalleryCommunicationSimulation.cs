// ============================================================================
// 文件名称 / File Name   : GalleryCommunicationSimulation.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-11
// 修改记录 / History     : 2026-12-11 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 关联宿主内的模拟设备读数 / Share session readings within one simulation Host
//                          2026-12-30 Codex 供告警登记和界面翻译共用原有标识 / Share existing alarm keys with the localized view
// 功能说明 / Description : 在 Communication 中组织 GalleryCommunicationSimulation 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GalleryCommunicationSimulation in Communication.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-11
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryCommunicationSimulation。
//                          Map view data and interaction results to GalleryCommunicationSimulation.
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

namespace WinUI.DFUI.Gallery.Communication;

internal static class GalleryCommunicationSimulation
{
    internal static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(2);
    internal const string DeviceId = "gallery-simulated-line";
    internal const string TemperaturePoint = "temperature";
    internal const string CyclePoint = "cycle-count";
    internal const string TemperatureTrend = "gallery.communication.temperature";
    internal const string TemperatureUncertain = "gallery.communication.temperature.uncertain";
    internal const string TemperatureBad = "gallery.communication.temperature.bad";
    internal const string TemperatureStale = "gallery.communication.temperature.stale";
    internal const string DeviceOffline = "gallery.communication.device.offline";
    internal const string DeviceTimeout = "gallery.communication.device.timeout";

    internal static IServiceCollection AddGalleryCommunicationSimulation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var temperature = new SimulatorPoint(TemperaturePoint, CommunicationValue.FromFloat64(21.5),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 12);
        var cycles = new SimulatorPoint(CyclePoint, CommunicationValue.FromUInt64(1000),
            signal: SimulatorSignal.Counter, step: 1, cycleLength: 1000);
        services.AddSingleton(new SimulatorCatalog([new SimulatorDevice(DeviceId, [temperature, cycles], allowWrites: false)]));
        services.AddDfuiCommunicationSessionFactory<SimulatorSessionFactory>(SimulatorSessionFactory.CapabilityId,
            "explicit-simulation", "managed-memory", CommunicationIoKind.Asynchronous, CommunicationIoKind.Asynchronous);
        services.AddDfuiCommunication(options =>
        {
            options.EnableConnections = true;
            options.EnablePolling = true;
            options.EnableWrites = false;
            options.Reconnect = new(true, maximumRetries: 8, initialDelay: TimeSpan.FromSeconds(1),
                maximumDelay: TimeSpan.FromSeconds(1), jitterFraction: 0);
            options.AddDevice(new CommunicationDeviceDefinition(DeviceId, "Gallery simulated line",
                SimulatorSessionFactory.CapabilityId, null,
                CommunicationResourceIdentity.Named("simulator", DeviceId)));
            options.AddPolling(new CommunicationPollingDefinition(DeviceId,
                new CommunicationReadPlan([temperature.Schema, cycles.Schema]),
                new CommunicationPollingOptions(TimeSpan.FromMilliseconds(500), ReadTimeout)));
        });
        services.AddDfuiCommunicationObservability(options =>
        {
            options.QualityDebounceObservations = 1;
            options.AvailabilityDebounceSnapshots = 1;
            options.NotificationQueueCapacity = 16;
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, TemperaturePoint,
                CommunicationValueKind.Float64,
                new DfuiTrendDefinition(TemperatureTrend, "Simulated temperature", "°C"),
                [
                    new(CommunicationQuality.Uncertain,
                        new DfuiAlarmDefinition(TemperatureUncertain, "Simulated quality uncertain", "Gallery simulation", DfuiAlarmSeverity.Warning)),
                    new(CommunicationQuality.Bad,
                        new DfuiAlarmDefinition(TemperatureBad, "Simulated quality bad", "Gallery simulation", DfuiAlarmSeverity.Error)),
                    new(CommunicationQuality.Stale,
                        new DfuiAlarmDefinition(TemperatureStale, "Simulated quality stale", "Gallery simulation", DfuiAlarmSeverity.Warning))
                ]));
            options.Points.Add(new DfuiCommunicationPointObservationBinding(DeviceId, CyclePoint,
                CommunicationValueKind.UInt64));
            options.Devices.Add(new DfuiCommunicationDeviceObservationBinding(DeviceId,
                new DfuiAlarmDefinition(DeviceOffline, "Simulated device offline", "Gallery simulation", DfuiAlarmSeverity.Error),
                new DfuiAlarmDefinition(DeviceTimeout, "Simulated device timeout", "Gallery simulation", DfuiAlarmSeverity.Warning)));
        });
        services.AddSingleton<GallerySimulationReadings>();
        services.AddHostedService<GalleryCommunicationSimulationPump>();
        return services;
    }
}
