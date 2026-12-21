// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationDeviceObservationBinding.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationObservabilityContracts 提供 ArgumentException 操作，调用范围由 DfuiCommunicationDeviceObservationBinding 限定。
//                          Provides ArgumentException operations for DfuiCommunicationObservabilityContracts through DfuiCommunicationDeviceObservationBinding.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationObservabilityContracts 的数据边界。
//                          Coordinates data exchanged with CommunicationObservabilityContracts in DfuiBridge.
// 关键约束 / Constraints : 超时和坏质量分开处理，不能补造有效读数。
//                          Distinguish timeouts from bad quality without fabricating readings.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Alarms;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 在 CommunicationObservabilityContracts 中隔离 DfuiCommunicationDeviceObservationBinding 的通讯健康状态与告警。
/// <para>Maps sanitized supervisor state to separate offline and timeout alarms.</para>
/// </summary>
public sealed class DfuiCommunicationDeviceObservationBinding
{
    /// <summary>
    /// 为 DfuiCommunicationDeviceObservationBinding 绑定本次使用的依赖与初始条件（deviceId, offlineAlarm, timeoutAlarm）。
    /// <para>Initializes DfuiCommunicationDeviceObservationBinding with the supplied deviceId, offlineAlarm, timeoutAlarm context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="offlineAlarm">用于初始化 OfflineAlarm 的 DfuiAlarmDefinition 值。不可为空。 / DfuiAlarmDefinition value used to initialize OfflineAlarm. Required.</param>
    /// <param name="timeoutAlarm">用于初始化 TimeoutAlarm 的 DfuiAlarmDefinition 值。不可为空。 / DfuiAlarmDefinition value used to initialize TimeoutAlarm. Required.</param>
    /// <exception cref="ArgumentException">DfuiCommunicationDeviceObservationBinding 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiCommunicationDeviceObservationBinding.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationDeviceObservationBinding(string deviceId, DfuiAlarmDefinition offlineAlarm,
        DfuiAlarmDefinition timeoutAlarm)
    {
        DfuiCommunicationPointObservationBinding.ValidateIdentity(deviceId, 128, nameof(deviceId));
        ArgumentNullException.ThrowIfNull(offlineAlarm);
        ArgumentNullException.ThrowIfNull(timeoutAlarm);
        if (offlineAlarm.Key == timeoutAlarm.Key)
            throw new ArgumentException("Offline and timeout alarms require distinct keys.", nameof(timeoutAlarm));
        DeviceId = deviceId;
        OfflineAlarm = offlineAlarm;
        TimeoutAlarm = timeoutAlarm;
    }

    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供 DfuiCommunicationDeviceObservationBinding 处理通讯健康状态与告警时使用的 OfflineAlarm，按 DfuiAlarmDefinition 契约传递。
    /// <para>Carries offline alarm as DfuiAlarmDefinition for communication health and alarms in DfuiCommunicationDeviceObservationBinding.</para>
    /// </summary>
    public DfuiAlarmDefinition OfflineAlarm { get; }
    /// <summary>
    /// 供 DfuiCommunicationDeviceObservationBinding 处理通讯健康状态与告警时使用的 TimeoutAlarm，按 DfuiAlarmDefinition 契约传递。
    /// <para>Carries timeout alarm as DfuiAlarmDefinition for communication health and alarms in DfuiCommunicationDeviceObservationBinding.</para>
    /// </summary>
    public DfuiAlarmDefinition TimeoutAlarm { get; }
}
