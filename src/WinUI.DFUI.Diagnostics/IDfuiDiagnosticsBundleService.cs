// ============================================================================
// 文件名称 / File Name   : IDfuiDiagnosticsBundleService.cs
// 项目/模块 / Module      : WinUI.DFUI.Diagnostics
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 DiagnosticsBundleService 中的诊断材料与导出。
//                          Handles diagnostic records and export in DiagnosticsBundleService.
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
/// 处理 DiagnosticsBundleService 中的诊断材料与导出。
/// <para>Exports a bounded local support ZIP on a worker thread. Cancellation/failure removes its temporary file and leaves an existing destination unchanged. No database files are copied.</para>
/// </summary>
public interface IDfuiDiagnosticsBundleService
{
    /// <summary>
    /// 在 IDfuiDiagnosticsBundleService 中调度 Export，调用方需要观察异步结果及异常。
    /// <para>Coordinates export in IDfuiDiagnosticsBundleService. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="destinationPath">传给 ExportAsync 的 string 输入。 / string input to ExportAsync.</param>
    /// <param name="context">限定本次处理范围的上下文。省略时为 <c>null</c>。 / Context delimiting this invocation. Defaults to <c>null</c>.</param>
    /// <param name="overwrite">本次调用的 overwrite 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for overwrite in this operation. Defaults to <c>false</c>.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 ExportAsync 的处理结果。 / Await for the result of export.</returns>
    Task<DfuiDiagnosticsBundleResult> ExportAsync(string destinationPath, DfuiDiagnosticsContext? context = null,
        bool overwrite = false, CancellationToken cancellationToken = default);
}
