// ============================================================================
// 文件名称 / File Name   : DemoOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 LineCatalog.cs 拆分 / Extracted from LineCatalog.cs
// 功能说明 / Description : 将 StagePreviewMilliseconds, SimulateFirstLoadFailure 等关联数据传给 LineCatalog，保持同一份上下文。
//                          Groups StagePreviewMilliseconds, SimulateFirstLoadFailure in a single DemoOptions context for LineCatalog.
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
/// 在 LineCatalog 中隔离 DemoOptions 的日志记录与显示。
/// <para>Isolates log capture and display for DemoOptions within LineCatalog.</para>
/// </summary>
public sealed class DemoOptions
{
    /// <summary>
    /// 供 DemoOptions 处理日志记录与显示时使用的 StagePreviewMilliseconds，按 int 契约传递。
    /// <para>Carries stage preview milliseconds as int for log capture and display in DemoOptions.</para>
    /// </summary>
    public int StagePreviewMilliseconds { get; set; }
    /// <summary>
    /// 供 DemoOptions 在处理 Simulate First Load Failure 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for simulate first load failure in DemoOptions. Re-evaluate after a state change.</para>
    /// </summary>
    public bool SimulateFirstLoadFailure { get; set; }
}
