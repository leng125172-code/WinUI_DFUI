// ============================================================================
// 文件名称 / File Name   : Station.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 LineCatalog.cs 拆分 / Extracted from LineCatalog.cs
// 功能说明 / Description : 将 Code, Name, Detail, State 等关联数据传给 LineCatalog，保持同一份上下文。
//                          Groups Code, Name, Detail, State in a single Station context for LineCatalog.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineCatalog。
//                          Map view data and interaction results to LineCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using System.Globalization;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 将 LineCatalog 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related LineCatalog fields together for a single invocation.</para>
/// </summary>
/// <param name="Code">本次调用的 Code 输入，按 string 约定处理。 / string input for code in this operation.</param>
/// <param name="Name">本次调用的 Name 输入，按 string 约定处理。 / string input for name in this operation.</param>
/// <param name="Detail">本次调用的 Detail 输入，按 string 约定处理。 / string input for detail in this operation.</param>
/// <param name="State">本次调用的 State 输入，按 StationState 约定处理。 / StationState input for state in this operation.</param>
public sealed record Station(string Code, string Name, string Detail, StationState State);
