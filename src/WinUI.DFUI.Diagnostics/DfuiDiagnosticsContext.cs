// ============================================================================
// 文件名称 / File Name   : DfuiDiagnosticsContext.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiDiagnosticsBundleService.cs 拆分 / Extracted from IDfuiDiagnosticsBundleService.cs
// 功能说明 / Description : 将 RasterizationScale, IsHighContrast 等关联数据传给 IDfuiDiagnosticsBundleService，保持同一份上下文。
//                          Groups RasterizationScale, IsHighContrast in a single DfuiDiagnosticsContext context for IDfuiDiagnosticsBundleService.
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
/// 在 DiagnosticsBundleService 中隔离 DfuiDiagnosticsContext 的诊断材料与导出。
/// <para>Capture these optional window values on the owning UI thread before export.</para>
/// </summary>
public sealed class DfuiDiagnosticsContext
{
    /// <summary>
    /// 用于在逻辑尺寸与实际像素之间换算的窗口比例。
    /// <para>Window scale for converting logical dimensions to physical pixels.</para>
    /// </summary>
    public double? RasterizationScale { get; init; }
    /// <summary>
    /// 供 DfuiDiagnosticsContext 处理诊断材料与导出时使用的 IsHighContrast，按 bool? 契约传递。
    /// <para>Carries is high contrast as bool? for diagnostic records and export in DfuiDiagnosticsContext.</para>
    /// </summary>
    public bool? IsHighContrast { get; init; }
}
