// ============================================================================
// 文件名称 / File Name   : DfuiAlarmOccurrence.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiAlarmService.cs 拆分 / Extracted from DfuiAlarmService.cs
// 功能说明 / Description : 为 DfuiAlarmService 提供 ToString 操作，调用范围由 DfuiAlarmOccurrence 限定。
//                          Provides ToString operations for DfuiAlarmService through DfuiAlarmOccurrence.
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
/// 在 AlarmService 中隔离 DfuiAlarmOccurrence 的报警列表和确认状态。
/// <para>Isolates alarm display and acknowledgement for DfuiAlarmOccurrence within AlarmService.</para>
/// </summary>
[Bindable]
public sealed class DfuiAlarmOccurrence
{
    internal DfuiAlarmOccurrence(Guid id, long sequence, DfuiAlarmDefinition definition, DateTimeOffset raisedAt, bool active, DateTimeOffset? recoveredAt, DateTimeOffset? acknowledgedAt, string? acknowledgedBy)
    { Id = id; Sequence = sequence; Definition = definition; RaisedAt = raisedAt; IsActive = active; RecoveredAt = recoveredAt; AcknowledgedAt = acknowledgedAt; AcknowledgedBy = acknowledgedBy; }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public Guid Id { get; }
    /// <summary>
    /// 供同一来源的记录排序使用，不能跨独立会话推定先后关系。
    /// <para>Orders records within one source without imposing order across unrelated sessions.</para>
    /// </summary>
    public long Sequence { get; }
    /// <summary>
    /// 供 DfuiAlarmOccurrence 处理报警列表和确认状态时使用的 Definition，按 DfuiAlarmDefinition 契约传递。
    /// <para>Carries definition as DfuiAlarmDefinition for alarm display and acknowledgement in DfuiAlarmOccurrence.</para>
    /// </summary>
    public DfuiAlarmDefinition Definition { get; }
    /// <summary>
    /// 报警首次触发时间，用于计算持续时长。
    /// <para>Time the alarm was raised, used to calculate duration.</para>
    /// </summary>
    public DateTimeOffset RaisedAt { get; }
    /// <summary>
    /// 供 DfuiAlarmOccurrence 在处理 Is Active 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is active in DfuiAlarmOccurrence. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsActive { get; }
    /// <summary>
    /// 报警条件恢复的时间，恢复和操作员确认分别记录。
    /// <para>Time the condition cleared, recorded separately from acknowledgement.</para>
    /// </summary>
    public DateTimeOffset? RecoveredAt { get; }
    /// <summary>
    /// 操作员确认报警的时间，不表示异常已消除。
    /// <para>Operator acknowledgement time, independent of fault recovery.</para>
    /// </summary>
    public DateTimeOffset? AcknowledgedAt { get; }
    /// <summary>
    /// 执行确认操作的人员标识，供报警追溯。
    /// <para>Operator identity recorded for acknowledgement history.</para>
    /// </summary>
    public string? AcknowledgedBy { get; }
    /// <summary>
    /// 供 DfuiAlarmOccurrence 在处理 Is Acknowledged 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is acknowledged in DfuiAlarmOccurrence. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsAcknowledged => AcknowledgedAt.HasValue;
    /// <summary>
    /// 供 DfuiAlarmOccurrence 在处理 Is Closed 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is closed in DfuiAlarmOccurrence. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsClosed => !IsActive && IsAcknowledged;
    /// <summary>
    /// 供 DfuiAlarmOccurrence 呈现 State Text，不作为持久化标识。
    /// <para>Presentation text for DfuiAlarmOccurrence state text. Do not use it as a persisted key.</para>
    /// </summary>
    public string StateText => (IsActive ? "Active" : "Recovered") + " / " + (IsAcknowledged ? "Acknowledged" : "Unacknowledged");
    /// <summary>
    /// 供 DfuiAlarmOccurrence 处理报警列表和确认状态时使用的 Detail，按 string 契约传递。
    /// <para>Carries detail as string for alarm display and acknowledgement in DfuiAlarmOccurrence.</para>
    /// </summary>
    public string Detail => $"{Definition.Key} · {Definition.Title}\nOccurrence: {Id:D} · #{Sequence}\n{Definition.Source} [{Definition.Severity}]\n{StateText}\nRaised: {RaisedAt:O}\nRecovered: {RecoveredAt:O}\nAcknowledged: {AcknowledgedAt:O} {AcknowledgedBy}";
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiAlarmOccurrence 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiAlarmOccurrence for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => $"#{Sequence} [{Definition.Severity}] {Definition.Source}/{Definition.Key}: {Definition.Title} · {StateText}";
}
