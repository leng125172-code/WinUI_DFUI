// ============================================================================
// 文件名称 / File Name   : IDfuiCommunicationObservabilityBridge.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationObservabilityContracts.cs 拆分 / Extracted from DfuiCommunicationObservabilityContracts.cs
// 功能说明 / Description : 处理 CommunicationObservabilityContracts 中的通讯健康状态与告警。
//                          Feeds existing DFUI alarm/trend/diagnostic services from vendor-independent communication evidence.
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
/// <para>Feeds existing DFUI alarm/trend/diagnostic services from vendor-independent communication evidence.</para>
/// </summary>
public interface IDfuiCommunicationObservabilityBridge
{
    /// <summary>
    /// 为 IDfuiCommunicationObservabilityBridge 约定 Apply Samples 的调用边界，依据通讯健康状态与告警的当前状态处理。
    /// <para>Defines the apply samples operation for communication health and alarms within IDfuiCommunicationObservabilityBridge.</para>
    /// </summary>
    /// <param name="batch">传给 ApplySamples 的 CommunicationSampleBatch 输入。 / CommunicationSampleBatch input to ApplySamples.</param>
    void ApplySamples(CommunicationSampleBatch batch);
    /// <summary>
    /// 为 IDfuiCommunicationObservabilityBridge 约定 Apply Supervisor Snapshot 的调用边界，依据通讯健康状态与告警的当前状态处理。
    /// <para>Applies one complete supervisor snapshot under a strictly increasing process-local observation revision.</para>
    /// </summary>
    /// <param name="observationRevision">传给 ApplySupervisorSnapshot 的 long 输入。 / long input to ApplySupervisorSnapshot.</param>
    /// <param name="snapshot">传给 ApplySupervisorSnapshot 的 CommunicationSupervisorSnapshot 输入。 / CommunicationSupervisorSnapshot input to ApplySupervisorSnapshot.</param>
    void ApplySupervisorSnapshot(long observationRevision, CommunicationSupervisorSnapshot snapshot);
    /// <summary>
    /// 在调用时取得状态视图，后续状态变化需重新读取。
    /// <para>Captures the state visible at the call. Read again to observe later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiCommunicationObservabilitySnapshot 结果。 / DfuiCommunicationObservabilitySnapshot result for the caller of get snapshot.</returns>
    DfuiCommunicationObservabilitySnapshot GetSnapshot();
}
