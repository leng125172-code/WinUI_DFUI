// ============================================================================
// 文件名称 / File Name   : DfuiDiagnosticsBundleResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDiagnosticsBundleService.cs 拆分 / Extracted from IDfuiDiagnosticsBundleService.cs
// 功能说明 / Description : 将 FilePath, EntryCount, SizeBytes, Warnings 等关联数据传给 IDfuiDiagnosticsBundleService，保持同一份上下文。
//                          Groups FilePath, EntryCount, SizeBytes, Warnings in a single DfuiDiagnosticsBundleResult context for IDfuiDiagnosticsBundleService.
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
/// 在 DiagnosticsBundleService 中隔离 DfuiDiagnosticsBundleResult 的诊断材料与导出。
/// <para>Isolates diagnostic records and export for DfuiDiagnosticsBundleResult within DiagnosticsBundleService.</para>
/// </summary>
public sealed class DfuiDiagnosticsBundleResult
{
    internal DfuiDiagnosticsBundleResult(string filePath, int entryCount, long sizeBytes, string[] warnings)
    { FilePath = filePath; EntryCount = entryCount; SizeBytes = sizeBytes; Warnings = Array.AsReadOnly(warnings); }
    /// <summary>
    /// 供 DfuiDiagnosticsBundleResult 处理诊断材料与导出时使用的 FilePath，按 string 契约传递。
    /// <para>Carries file path as string for diagnostic records and export in DfuiDiagnosticsBundleResult.</para>
    /// </summary>
    public string FilePath { get; }
    /// <summary>
    /// 供 DfuiDiagnosticsBundleResult 核对 Entry Count 的当前观测值，并发更新后应重新读取。
    /// <para>Observed entry count in DfuiDiagnosticsBundleResult. Read again after concurrent updates.</para>
    /// </summary>
    public int EntryCount { get; }
    /// <summary>
    /// 按字节统计的大小，不能直接当作记录条数。
    /// <para>Size in bytes independent of record count.</para>
    /// </summary>
    public long SizeBytes { get; }
    /// <summary>
    /// 供 DfuiDiagnosticsBundleResult 处理诊断材料与导出时使用的 Warnings，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries warnings as IReadOnlyList&lt;string&gt; for diagnostic records and export in DfuiDiagnosticsBundleResult.</para>
    /// </summary>
    public IReadOnlyList<string> Warnings { get; }
}
