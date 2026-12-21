// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilityOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
// 功能说明 / Description : 将 QualityDebounceObservations, AvailabilityDebounceSnapshots, NotificationQueueCapacity, Points 等关联数据传给 DfuiCommunicationObservabilityContracts，保持同一份上下文。
//                          Groups QualityDebounceObservations, AvailabilityDebounceSnapshots, NotificationQueueCapacity, Points in a single DfuiCommunicationObservabilityOptions context for DfuiCommunicationObservabilityContracts.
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
/// 在 CommunicationObservabilityContracts 中隔离 DfuiCommunicationObservabilityOptions 的通讯健康状态与告警。
/// <para>Isolates communication health and alarms for DfuiCommunicationObservabilityOptions within CommunicationObservabilityContracts.</para>
/// </summary>
public sealed class DfuiCommunicationObservabilityOptions
{
    /// <summary>
    /// 供 DfuiCommunicationObservabilityOptions 处理通讯健康状态与告警时使用的 QualityDebounceObservations，按 int 契约传递。
    /// <para>Carries quality debounce observations as int for communication health and alarms in DfuiCommunicationObservabilityOptions.</para>
    /// </summary>
    public int QualityDebounceObservations { get; set; } = 2;
    /// <summary>
    /// 供 DfuiCommunicationObservabilityOptions 处理通讯健康状态与告警时使用的 AvailabilityDebounceSnapshots，按 int 契约传递。
    /// <para>Carries availability debounce snapshots as int for communication health and alarms in DfuiCommunicationObservabilityOptions.</para>
    /// </summary>
    public int AvailabilityDebounceSnapshots { get; set; } = 2;
    /// <summary>
    /// 用于 DfuiCommunicationObservabilityOptions 的 Notification Queue Capacity 边界判断，应在分配或执行前核对。
    /// <para>Bounds notification queue capacity in DfuiCommunicationObservabilityOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int NotificationQueueCapacity { get; set; } = 64;
    /// <summary>
    /// 按点位标识匹配读写请求的配置集合。
    /// <para>Configured points used to match read and write requests.</para>
    /// </summary>
    public IList<DfuiCommunicationPointObservationBinding> Points { get; } = new List<DfuiCommunicationPointObservationBinding>();
    /// <summary>
    /// 供 DfuiCommunicationObservabilityOptions 处理通讯健康状态与告警时使用的 Devices，按 IList&lt;DfuiCommunicationDeviceObservationBinding&gt; 契约传递。
    /// <para>Carries devices as IList&lt;DfuiCommunicationDeviceObservationBinding&gt; for communication health and alarms in DfuiCommunicationObservabilityOptions.</para>
    /// </summary>
    public IList<DfuiCommunicationDeviceObservationBinding> Devices { get; } = new List<DfuiCommunicationDeviceObservationBinding>();
}
