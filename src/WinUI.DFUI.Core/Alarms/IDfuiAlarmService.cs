// ============================================================================
// 文件名称 / File Name   : IDfuiAlarmService.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiAlarmService.cs 拆分 / Extracted from DfuiAlarmService.cs
// 功能说明 / Description : 处理 AlarmService 中的报警列表和确认状态。
//                          Handles alarm display and acknowledgement in AlarmService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Alarms 内协调调用方和 AlarmService 的数据边界。
//                          Coordinates data exchanged with AlarmService in Alarms.
// 关键约束 / Constraints : 报警切换时按报警标识关联操作，避免将确认发给另一条记录。
//                          Match actions by alarm identity so a selection change cannot redirect an acknowledgement.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;
namespace WinUI.DFUI.Alarms;

/// <summary>
/// 处理 AlarmService 中的报警列表和确认状态。
/// <para>Handles alarm display and acknowledgement in AlarmService.</para>
/// </summary>
public interface IDfuiAlarmService
{
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    int Capacity { get; }
    /// <summary>
    /// 为 IDfuiAlarmService 约定 Set Active 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Source revisions must increase per registered key for the host lifetime. A rejected raise can retry the same revision.</para>
    /// </summary>
    /// <param name="key">传给 SetActive 的 string 输入。 / string input to SetActive.</param>
    /// <param name="active">传给 SetActive 的 bool 输入。 / bool input to SetActive.</param>
    /// <param name="sourceRevision">传给 SetActive 的 long 输入。 / long input to SetActive.</param>
    /// <returns>供调用方继续处理的 DfuiAlarmUpdateStatus 结果。 / DfuiAlarmUpdateStatus result for the caller of set active.</returns>
    DfuiAlarmUpdateStatus SetActive(string key, bool active, long sourceRevision);
    /// <summary>
    /// 为 IDfuiAlarmService 约定 Acknowledge 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Defines the acknowledge operation for alarm display and acknowledgement within IDfuiAlarmService.</para>
    /// </summary>
    /// <param name="occurrenceId">传给 Acknowledge 的 Guid 输入。 / Guid input to Acknowledge.</param>
    /// <param name="actor">传给 Acknowledge 的 string 输入。 / string input to Acknowledge.</param>
    /// <returns>供调用方继续处理的 DfuiAlarmAcknowledgeStatus 结果。 / DfuiAlarmAcknowledgeStatus result for the caller of acknowledge.</returns>
    DfuiAlarmAcknowledgeStatus Acknowledge(Guid occurrenceId, string actor);
    /// <summary>
    /// 为 IDfuiAlarmService 约定 Read 的调用边界，依据报警列表和确认状态的当前状态处理。
    /// <para>Defines the read operation for alarm display and acknowledgement within IDfuiAlarmService.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 DfuiAlarmSnapshot 结果。 / DfuiAlarmSnapshot result for the caller of read.</returns>
    DfuiAlarmSnapshot Read();
}
