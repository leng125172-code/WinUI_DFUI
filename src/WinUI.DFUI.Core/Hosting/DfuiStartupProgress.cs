// ============================================================================
// 文件名称 / File Name   : DfuiStartupProgress.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiStartupTask.cs 拆分 / Extracted from IDfuiStartupTask.cs
// 功能说明 / Description : 处理 StartupTask 中的启动过程。
//                          One progress update emitted during workbench startup.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 StartupTask 的数据边界。
//                          Coordinates data exchanged with StartupTask in Hosting.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 StartupTask 中的启动过程。
/// <para>One progress update emitted during workbench startup.</para>
/// </summary>
/// <param name="Progress">本次调用的 Progress 输入，按 double 约定处理。 / double input for progress in this operation.</param>
/// <param name="Status">本次调用的 Status 输入，按 string 约定处理。 / string input for status in this operation.</param>
public sealed record DfuiStartupProgress(double Progress, string Status);
