// ============================================================================
// 文件名称 / File Name   : DfuiAlarmAcknowledgeStatus.cs
// 项目/模块 / Module      : WinUI.DFUI.Alarms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiAlarmService.cs 拆分 / Extracted from DfuiAlarmService.cs
// 功能说明 / Description : 区分 DfuiAlarmService 中的 Acknowledged, AlreadyAcknowledged, NotFound 等取值，供调用方选择处理分支。
//                          Distinguishes Acknowledged, AlreadyAcknowledged, NotFound in DfuiAlarmService for callers handling each case.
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
/// 限定 AlarmService 可识别的 DfuiAlarmAcknowledgeStatus 分支，调用方须处理不支持的取值。
/// <para>Defines the Dfui Alarm Acknowledge Status cases recognized by AlarmService. Callers must handle unsupported values.</para>
/// </summary>
public enum DfuiAlarmAcknowledgeStatus {
    /// <summary>已收到确认，不能据此推断设备值。 / Acknowledged without establishing device state.</summary>
    Acknowledged,
    /// <summary>已确认过，无须再次确认。 / Acknowledgement already exists.</summary>
    AlreadyAcknowledged,
    /// <summary>未匹配到当前请求的目标。 / No target matched the request.</summary>
    NotFound }
