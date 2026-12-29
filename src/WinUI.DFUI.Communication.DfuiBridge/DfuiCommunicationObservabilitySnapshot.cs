// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationObservabilitySnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
//                          2026-12-29 Codex 说明停机时未派发通知的计数方式 / Document rejected notifications on shutdown
// 功能说明 / Description : 处理 CommunicationObservabilityContracts 中的通讯健康状态与告警。
//                          Handles communication health and alarms in CommunicationObservabilityContracts.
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
/// 处理 CommunicationObservabilityContracts 中的通讯健康状态与告警。
/// <para>Handles communication health and alarms in CommunicationObservabilityContracts.</para>
/// </summary>
/// <param name="SampleBatches">本次统计窗口内收到的整批采样次数。 / Sample deliveries counted by batch within the observation window.</param>
/// <param name="SamplesObserved">进入处理流程的采样值总数，包含随后忽略的样本。 / Samples observed before filtering, including those later ignored.</param>
/// <param name="SamplesIgnored">未参与后续处理的采样值数量。 / Samples excluded from downstream processing.</param>
/// <param name="InvalidSamples">未通过输入检查的样本数，不能当作有效测量值。 / Samples rejected by input checks and excluded from valid readings.</param>
/// <param name="TrendAccepted">趋势存储接纳的样本数量。 / Samples accepted by the trend store.</param>
/// <param name="TrendGaps">趋势数据中检测到的不连续记录数。 / Observed discontinuities in trend history.</param>
/// <param name="TrendStale">晚于有效期或落后于当前进度的趋势记录数。 / Trend observations classified as stale.</param>
/// <param name="TrendRejected">未能写入趋势存储的样本数量。 / Samples rejected by the trend store.</param>
/// <param name="AlarmApplied">已引起报警状态变化的更新数。 / Updates that changed alarm state.</param>
/// <param name="AlarmUnchanged">未改变现有报警状态的更新数。 / Updates leaving the current alarm state unchanged.</param>
/// <param name="AlarmRejected">未通过报警更新检查的次数。 / Alarm updates rejected by validation.</param>
/// <param name="NotificationsAccepted">通知服务接纳的条数，不能据此判断用户已读。 / Notifications accepted for delivery without implying that an operator read them.</param>
/// <param name="NotificationsRejected">队列满、停止派发或显示失败的通知条数。 / Notifications refused on overflow, shutdown or display failure.</param>
/// <param name="SupervisorSnapshots">采集到的宿主状态快照数，按轮次统计。 / Host snapshots observed across sampling rounds.</param>
/// <param name="SupervisorSnapshotsRejected">未通过检查的宿主快照数。 / Host snapshots rejected during validation.</param>
/// <param name="SupervisorState">采样时的宿主运行阶段，不能代替单台设备的在线状态。 / Host phase at sampling time, distinct from device connectivity.</param>
/// <param name="OnlineDevices">采样时处于在线状态的设备数。 / Devices online at the time of sampling.</param>
/// <param name="OfflineDevices">采样时处于离线状态的设备数。 / Devices offline at the time of sampling.</param>
/// <param name="TimedOutDevices">超过当前超时判定阈值的设备数。 / Devices exceeding the configured timeout.</param>
public sealed record DfuiCommunicationObservabilitySnapshot(
    long SampleBatches,
    long SamplesObserved,
    long SamplesIgnored,
    long InvalidSamples,
    long TrendAccepted,
    long TrendGaps,
    long TrendStale,
    long TrendRejected,
    long AlarmApplied,
    long AlarmUnchanged,
    long AlarmRejected,
    long NotificationsAccepted,
    long NotificationsRejected,
    long SupervisorSnapshots,
    long SupervisorSnapshotsRejected,
    CommunicationSupervisorState SupervisorState,
    int OnlineDevices,
    int OfflineDevices,
    int TimedOutDevices);
