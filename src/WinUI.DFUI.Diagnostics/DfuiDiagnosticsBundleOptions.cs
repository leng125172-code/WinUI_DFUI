// ============================================================================
// 文件名称 / File Name   : DfuiDiagnosticsBundleOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDiagnosticsBundleService.cs 拆分 / Extracted from IDfuiDiagnosticsBundleService.cs
// 功能说明 / Description : 将 MaximumLogFiles, MaximumLogFileBytes, MaximumTotalLogBytes, MaximumLogRecords 等关联数据传给 IDfuiDiagnosticsBundleService，保持同一份上下文。
//                          Groups MaximumLogFiles, MaximumLogFileBytes, MaximumTotalLogBytes, MaximumLogRecords in a single DfuiDiagnosticsBundleOptions context for IDfuiDiagnosticsBundleService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 在 Diagnostics 内协调调用方和 DiagnosticsBundleService 的数据边界。
//                          Coordinates data exchanged with DiagnosticsBundleService in Diagnostics.
// 关键约束 / Constraints : 诊断输出仅保留排查所需信息，避免记录凭据。
//                          Limit output to useful diagnostics and exclude credentials.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Diagnostics;

/// <summary>
/// 在 DiagnosticsBundleService 中隔离 DfuiDiagnosticsBundleOptions 的诊断材料与导出。
/// <para>Isolates diagnostic records and export for DfuiDiagnosticsBundleOptions within DiagnosticsBundleService.</para>
/// </summary>
public sealed class DfuiDiagnosticsBundleOptions
{
    /// <summary>
    /// 用于 DfuiDiagnosticsBundleOptions 的 Maximum Log Files 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum log files in DfuiDiagnosticsBundleOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumLogFiles { get; set; } = 7;
    /// <summary>
    /// 用于 DfuiDiagnosticsBundleOptions 的 Maximum Log File Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum log file bytes in DfuiDiagnosticsBundleOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumLogFileBytes { get; set; } = 2 * 1024 * 1024;
    /// <summary>
    /// 用于 DfuiDiagnosticsBundleOptions 的 Maximum Total Log Bytes 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum total log bytes in DfuiDiagnosticsBundleOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumTotalLogBytes { get; set; } = 8 * 1024 * 1024;
    /// <summary>
    /// 用于 DfuiDiagnosticsBundleOptions 的 Maximum Log Records 边界判断，应在分配或执行前核对。
    /// <para>Bounds maximum log records in DfuiDiagnosticsBundleOptions. Check it before allocating or starting work.</para>
    /// </summary>
    public int MaximumLogRecords { get; set; } = 10_000;
    /// <summary>
    /// 供 DfuiDiagnosticsBundleOptions 处理诊断材料与导出时使用的 LogTextRedactor，按 Func&lt;string, string&gt;? 契约传递。
    /// <para>Optional host scrubber for message/exception text. Without one only structured metadata is exported. Must be thread-safe, must not capture UI objects or return secrets.</para>
    /// </summary>
    public Func<string, string>? LogTextRedactor { get; set; }
}
