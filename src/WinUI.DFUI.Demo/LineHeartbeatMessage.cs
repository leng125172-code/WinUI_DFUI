// ============================================================================
// 文件名称 / File Name   : LineHeartbeatMessage.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 LineTelemetryService.cs 拆分 / Extracted from LineTelemetryService.cs
// 功能说明 / Description : 将 Count 等关联数据传给 LineTelemetryService，保持同一份上下文。
//                          Groups Count in a single LineHeartbeatMessage context for LineTelemetryService.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineTelemetryService。
//                          Map view data and interaction results to LineTelemetryService.
// 关键约束 / Constraints : 缺失读数保留缺口，不能用零替代。
//                          Preserve missing readings as gaps instead of zeroes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Trends;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 LineTelemetryService 的测量数据与时间序列。
/// <para>Coordinates telemetry and sample timing for LineTelemetryService in Demo.</para>
/// </summary>
/// <param name="Count">本次操作涉及的元素数量。 / Number of elements included in the operation.</param>
public sealed record LineHeartbeatMessage(long Count);
