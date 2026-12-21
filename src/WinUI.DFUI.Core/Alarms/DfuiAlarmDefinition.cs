// ============================================================================
// 文件名称 / File Name   : DfuiAlarmDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiAlarmService.cs 拆分 / Extracted from DfuiAlarmService.cs
// 功能说明 / Description : 为 DfuiAlarmService 提供 ValidateText 操作，调用范围由 DfuiAlarmDefinition 限定。
//                          Provides ValidateText operations for DfuiAlarmService through DfuiAlarmDefinition.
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
/// 在 AlarmService 中隔离 DfuiAlarmDefinition 的报警列表和确认状态。
/// <para>Isolates alarm display and acknowledgement for DfuiAlarmDefinition within AlarmService.</para>
/// </summary>
[Bindable]
public sealed class DfuiAlarmDefinition
{
    /// <summary>
    /// 为 DfuiAlarmDefinition 绑定本次使用的依赖与初始条件（key, title, source, severity）。
    /// <para>Initializes DfuiAlarmDefinition with the supplied key, title, source, severity context.</para>
    /// </summary>
    /// <param name="key">用于初始化 Key 的 string 值。 / string value used to initialize Key.</param>
    /// <param name="title">用于初始化 Title 的 string 值。 / string value used to initialize Title.</param>
    /// <param name="source">用于初始化 Source 的 string 值。 / string value used to initialize Source.</param>
    /// <param name="severity">用于初始化 Severity 的 DfuiAlarmSeverity 值。省略时为 <c>DfuiAlarmSeverity.Error</c>。 / DfuiAlarmSeverity value used to initialize Severity. Defaults to <c>DfuiAlarmSeverity.Error</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>severity is &lt; DfuiAlarmSeverity.Warning or &gt; DfuiAlarmSeverity.Critical</c>。 / Rejected when a guard holds, including <c>severity is &lt; DfuiAlarmSeverity.Warning or &gt; DfuiAlarmSeverity.Critical</c>.</exception>
    public DfuiAlarmDefinition(string key, string title, string source, DfuiAlarmSeverity severity = DfuiAlarmSeverity.Error)
    {
        ValidateText(key, 128, nameof(key)); ValidateText(title, 256, nameof(title)); ValidateText(source, 128, nameof(source));
        if (severity is < DfuiAlarmSeverity.Warning or > DfuiAlarmSeverity.Critical) throw new ArgumentOutOfRangeException(nameof(severity));
        Key = key; Title = title; Source = source; Severity = severity;
    }
    internal static void ValidateText(string value, int maximum, string parameter)
    { ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter); if (value.Length > maximum) throw new ArgumentOutOfRangeException(parameter); }
    /// <summary>
    /// 用于在 DfuiAlarmDefinition 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within DfuiAlarmDefinition independently of display text.</para>
    /// </summary>
    public string Key { get; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; }
    /// <summary>
    /// 供 DfuiAlarmDefinition 处理报警列表和确认状态时使用的 Source，按 string 契约传递。
    /// <para>Carries source as string for alarm display and acknowledgement in DfuiAlarmDefinition.</para>
    /// </summary>
    public string Source { get; }
    /// <summary>
    /// 供 DfuiAlarmDefinition 处理报警列表和确认状态时使用的 Severity，按 DfuiAlarmSeverity 契约传递。
    /// <para>Carries severity as DfuiAlarmSeverity for alarm display and acknowledgement in DfuiAlarmDefinition.</para>
    /// </summary>
    public DfuiAlarmSeverity Severity { get; }
}
