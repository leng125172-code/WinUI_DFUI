// ============================================================================
// 文件名称 / File Name   : DfuiAlarmOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiAlarmService.cs 拆分 / Extracted from DfuiAlarmService.cs
// 功能说明 / Description : 将 Capacity, Definitions 等关联数据传给 DfuiAlarmService，保持同一份上下文。
//                          Groups Capacity, Definitions in a single DfuiAlarmOptions context for DfuiAlarmService.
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
/// 在 AlarmService 中隔离 DfuiAlarmOptions 的报警列表和确认状态。
/// <para>Isolates alarm display and acknowledgement for DfuiAlarmOptions within AlarmService.</para>
/// </summary>
public sealed class DfuiAlarmOptions
{
    /// <summary>
    /// 可同时容纳的最大数量，达到此值时应按容量策略处理。
    /// <para>Upper bound used by the capacity policy.</para>
    /// </summary>
    public int Capacity { get; set; } = 1000;
    /// <summary>
    /// 供 DfuiAlarmOptions 处理报警列表和确认状态时使用的 Definitions，按 IList&lt;DfuiAlarmDefinition&gt; 契约传递。
    /// <para>Carries definitions as IList&lt;DfuiAlarmDefinition&gt; for alarm display and acknowledgement in DfuiAlarmOptions.</para>
    /// </summary>
    public IList<DfuiAlarmDefinition> Definitions { get; } = new List<DfuiAlarmDefinition>();
}
